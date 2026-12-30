using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;
using MyApi.Services;
using Npgsql;
using NpgsqlTypes;

namespace MyApi.Controllers;

[ApiController]
[Route("api/competitions")]
[Tags("Competitions")]
[Produces("application/json")]
public class CompetitionsController : ControllerBase
{
    private readonly AppDbContext _db;

    public CompetitionsController(AppDbContext db) => _db = db;

    [HttpGet("categories")]
    [ProducesResponseType(typeof(ApiResponse<List<CompetitionCategory>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCategories()
        => Ok(ApiResponse<List<CompetitionCategory>>.Ok(
            await _db.CompetitionCategories.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.Id).ToListAsync()));

    [HttpGet("winners")]
    [ProducesResponseType(typeof(ApiResponse<List<CompetitionWinner>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHallOfFame([FromQuery] long? seasonId = null, [FromQuery] long? categoryId = null)
    {
        var q = _db.CompetitionWinners.AsNoTracking().Include(w => w.WinningBooks).AsQueryable();
        if (seasonId.HasValue) q = q.Where(w => w.SeasonId == seasonId.Value);
        if (categoryId.HasValue) q = q.Where(w => w.CategoryId == categoryId.Value);
        return Ok(ApiResponse<List<CompetitionWinner>>.Ok(
            await q.OrderBy(w => w.RankPosition).ThenByDescending(w => w.AwardedAt).ToListAsync()));
    }

    /// <summary>
    /// Full Winners Hub payload (`الفائزين`): 3 dropdown filter options (`الموسم الرابع`, `طالب`, `عادي`),
    /// caller's hero progress ring (`67/100`), next-tier message, and ranked zero-PII winner/standing cards
    /// with `isCurrentUser` (`أنت`) highlight.
    /// </summary>
    [HttpGet("winners/hub")]
    [ProducesResponseType(typeof(ApiResponse<WinnersHubResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetWinnersHub(
        [FromQuery] long? seasonId = null,
        [FromQuery] long? categoryId = null,
        [FromQuery] string division = "regular",
        [FromQuery] int limit = 50)
    {
        string normalizedDiv;
        try
        {
            normalizedDiv = WinnersHelper.NormalizeDivisionQuery(division);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message));
        }

        var seasons = await _db.CompetitionSeasons.AsNoTracking()
            .OrderByDescending(s => s.Status == "open").ThenByDescending(s => s.StartDate)
            .ToListAsync();
        if (seasons.Count == 0)
            return NotFound(ApiResponse.Fail("No competition season found.", 404));

        var resolvedSeasonId = seasonId ?? seasons[0].Id;
        if (seasons.All(s => s.Id != resolvedSeasonId))
            return NotFound(ApiResponse.Fail("Competition season not found.", 404));

        var categories = await _db.CompetitionCategories.AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.Id)
            .ToListAsync();

        var resolvedCategoryId = categoryId;
        if (resolvedCategoryId.HasValue && categories.All(c => c.Id != resolvedCategoryId.Value))
            return BadRequest(ApiResponse.Fail("Invalid competition category."));

        var viewerId = GetUserId();
        var entries = new List<WinnerEntryDto>();
        var source = "live_standings";

        await _db.Database.OpenConnectionAsync(HttpContext.RequestAborted);
        try
        {
            var conn = _db.Database.GetDbConnection();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT source, rank_position, user_id, username, full_name, avatar_url,
                       governorate_name, division, rank_tier, books_count, prize_amount_egp, winning_book_ids
                FROM nrp_get_winners_leaderboard(@sid, @cid, @div, @lim);
                """;
            cmd.Parameters.Add(new NpgsqlParameter("@sid", NpgsqlDbType.Bigint) { Value = resolvedSeasonId });
            cmd.Parameters.Add(new NpgsqlParameter("@cid", NpgsqlDbType.Bigint) { Value = resolvedCategoryId.HasValue ? resolvedCategoryId.Value : DBNull.Value });
            cmd.Parameters.Add(new NpgsqlParameter("@div", NpgsqlDbType.Varchar) { Value = normalizedDiv });
            cmd.Parameters.Add(new NpgsqlParameter("@lim", NpgsqlDbType.Integer) { Value = Math.Clamp(limit, 1, 100) });

            await using var r = await cmd.ExecuteReaderAsync(HttpContext.RequestAborted);
            while (await r.ReadAsync(HttpContext.RequestAborted))
            {
                source = r.GetString(0);
                var rank = r.GetInt32(1);
                var uid = r.GetInt64(2);
                var username = r.GetString(3);
                var fullName = r.IsDBNull(4) ? null : r.GetString(4);
                var booksCount = r.GetInt32(9);
                var winningIds = r.IsDBNull(11) ? [] : r.GetFieldValue<long[]>(11).ToList();

                entries.Add(new WinnerEntryDto
                {
                    RankPosition = rank,
                    RankLabel = WinnersHelper.FormatRankLabel(rank),
                    UserId = uid,
                    Username = username,
                    DisplayName = !string.IsNullOrWhiteSpace(fullName) ? fullName : username,
                    AvatarUrl = r.IsDBNull(5) ? null : r.GetString(5),
                    GovernorateName = r.IsDBNull(6) ? null : r.GetString(6),
                    Division = r.GetString(7),
                    RankTier = r.GetString(8),
                    BooksCount = booksCount,
                    BooksCountLabel = WinnersHelper.FormatBooksCountLabel(booksCount),
                    PrizeAmountEgp = r.GetInt32(10),
                    IsCurrentUser = viewerId.HasValue && uid == viewerId.Value,
                    WinningBookIds = winningIds
                });
            }
        }
        finally
        {
            await _db.Database.CloseConnectionAsync();
        }

        WinnersMyProgressDto? myProgress = null;
        if (viewerId.HasValue)
        {
            var mySubmitted = await _db.CompetitionSubmissions.AsNoTracking()
                .Where(s => s.UserId == viewerId.Value && s.SeasonId == resolvedSeasonId)
                .Select(s => (int?)s.BooksSubmittedCount)
                .FirstOrDefaultAsync() ?? 0;

            var myFinished = await _db.UserBooks.AsNoTracking()
                .CountAsync(ub => ub.UserId == viewerId.Value && !ub.IsDeleted && ub.ReadStatus == "finished");

            var myRank = entries.FirstOrDefault(e => e.IsCurrentUser)?.RankPosition;
            myProgress = WinnersHelper.ComputeBookTierProgress(Math.Max(mySubmitted, myFinished), 100, myRank);
        }

        return Ok(ApiResponse<WinnersHubResponse>.Ok(new WinnersHubResponse
        {
            Source = source,
            Filters = new WinnersFilterOptionsDto
            {
                Seasons = seasons.Select(s => new WinnersSeasonOptionDto
                {
                    Id = s.Id, Code = s.Code, Name = s.Name,
                    NameAr = s.NameAr ?? s.Name, Status = s.Status
                }).ToList(),
                Categories = categories.Select(c => new WinnersCategoryOptionDto
                {
                    Id = c.Id, Code = c.Code,
                    CardTitleAr = c.CardTitleAr ?? c.NameAr,
                    NameAr = c.NameAr, NameEn = c.NameEn
                }).ToList(),
                Divisions = WinnersHelper.GetDivisionOptions().ToList()
            },
            AppliedFilters = new WinnersAppliedFiltersDto
            {
                SeasonId = resolvedSeasonId,
                CategoryId = resolvedCategoryId,
                Division = normalizedDiv
            },
            MyProgress = myProgress,
            Entries = entries
        }));
    }

    [Authorize]
    [HttpPost("register")]
    [ProducesResponseType(typeof(ApiResponse<RegisterCompetitionResultDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Register([FromBody] RegisterCompetitionRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var season = await _db.CompetitionSeasons.FindAsync(request.SeasonId);
        if (season is null) return NotFound(ApiResponse.Fail("Competition season not found.", 404));
        if (season.Status != "open") return BadRequest(ApiResponse.Fail("Registration is not open for this season."));

        var nowUtc = DateTime.UtcNow;
        if (nowUtc < season.RegistrationOpensAt)
            return BadRequest(ApiResponse.Fail($"Registration has not opened yet (opens {season.RegistrationOpensAt:O})."));
        if (nowUtc > season.RegistrationClosesAt)
            return BadRequest(ApiResponse.Fail($"Registration closed on {season.RegistrationClosesAt:O}."));

        if (await _db.CompetitionRegistrations.AnyAsync(r => r.SeasonId == request.SeasonId && r.UserId == userId.Value))
            return Conflict(ApiResponse.Fail("You are already registered in this season.", 409));

        var category = await _db.CompetitionCategories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.CategoryId && c.IsActive);
        if (category is null)
            return BadRequest(ApiResponse.Fail("Invalid competition category."));

        var participant = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId.Value);
        if (participant?.DateOfBirth is DateOnly dob && (category.MinAge.HasValue || category.MaxAge.HasValue))
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var age = today.Year - dob.Year - (today < dob.AddYears(today.Year - dob.Year) ? 1 : 0);
            if (category.MinAge.HasValue && age < category.MinAge.Value)
                return BadRequest(ApiResponse.Fail($"Category '{category.NameEn}' requires minimum age {category.MinAge.Value} (current age: {age})."));
            if (category.MaxAge.HasValue && age > category.MaxAge.Value)
                return BadRequest(ApiResponse.Fail($"Category '{category.NameEn}' requires maximum age {category.MaxAge.Value} (current age: {age})."));
        }

        if (!await _db.Governorates.AnyAsync(g => g.Id == request.GovernorateId))
            return BadRequest(ApiResponse.Fail("Invalid governorate."));

        var division = (request.Division ?? "regular").Trim().ToLowerInvariant();
        if (!WinnersHelper.ValidDivisions.Contains(division))
            return BadRequest(ApiResponse.Fail("Division must be 'regular', 'azhar', or 'special_needs'."));

        var firstStage = await _db.CompetitionStages
            .Where(s => s.SeasonId == request.SeasonId)
            .OrderBy(s => s.StageOrder)
            .FirstOrDefaultAsync();
        if (firstStage is null) return BadRequest(ApiResponse.Fail("Season has no stages configured."));

        var reg = new CompetitionRegistration
        {
            SeasonId = request.SeasonId,
            UserId = userId.Value,
            CategoryId = request.CategoryId,
            GovernorateId = request.GovernorateId,
            InstitutionId = request.InstitutionId,
            Division = division,
            EligibilityStatus = "pending",
            CurrentStageId = firstStage.Id,
            Status = "active",
            Version = 1,
            RegisteredAt = DateTime.UtcNow
        };
        _db.CompetitionRegistrations.Add(reg);
        await _db.SaveChangesAsync();

        var portfolio = new CompetitionSubmission
        {
            RegistrationId = reg.Id,
            SeasonId = reg.SeasonId,
            UserId = userId.Value,
            CategoryId = reg.CategoryId,
            CurrentStageId = firstStage.Id,
            DossierStatus = "draft",
            Version = 1,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.CompetitionSubmissions.Add(portfolio);
        await _db.SaveChangesAsync();

        return StatusCode(201, ApiResponse<RegisterCompetitionResultDto>.Created(
            new RegisterCompetitionResultDto { Registration = reg, PortfolioId = portfolio.Id },
            "Registered for competition season."));
    }

    [Authorize]
    [HttpGet("my")]
    [ProducesResponseType(typeof(ApiResponse<List<CompetitionRegistration>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyRegistrations()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));
        var rows = await _db.CompetitionRegistrations.AsNoTracking()
            .Where(r => r.UserId == userId.Value).OrderByDescending(r => r.RegisteredAt).ToListAsync();
        return Ok(ApiResponse<List<CompetitionRegistration>>.Ok(rows));
    }

    [Authorize]
    [HttpGet("portfolio")]
    [ProducesResponseType(typeof(ApiResponse<CompetitionSubmission>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPortfolio([FromQuery] long? seasonId = null, [FromQuery] long? portfolioId = null)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var portfolio = await ResolvePortfolioAsync(userId.Value, seasonId, portfolioId, includeItems: true, tracking: false);
        if (portfolio is null) return NotFound(ApiResponse.Fail("No competition portfolio found. Register for a season first.", 404));
        return Ok(ApiResponse<CompetitionSubmission>.Ok(portfolio));
    }

    [Authorize]
    [HttpGet("portfolio/summary")]
    [ProducesResponseType(typeof(ApiResponse<PortfolioSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPortfolioSummary([FromQuery] long? seasonId = null, [FromQuery] long? portfolioId = null)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var portfolio = await ResolvePortfolioAsync(userId.Value, seasonId, portfolioId, includeItems: false, tracking: false);
        if (portfolio is null) return NotFound(ApiResponse.Fail("No competition portfolio found.", 404));

        var (season, stage, quota, category) = await LoadRuleContextAsync(portfolio);
        var reqBooks = quota?.RequiredBooksCount ?? 0;
        var reqPages = quota?.RequiredPagesCount;
        var isLoggingOpen = portfolio.DossierStatus == "draft"
            && (season is null || season.LoggingDeadlineAt >= DateTime.UtcNow)
            && (stage is null || !stage.IsLocked);
        var completion = reqBooks > 0
            ? Math.Round(Math.Min(100.0, (double)portfolio.BooksSubmittedCount / reqBooks * 100.0), 1)
            : 0.0;
        var isQuotaMet = portfolio.BooksSubmittedCount >= reqBooks
            && (!reqPages.HasValue || portfolio.PagesSubmittedCount >= reqPages.Value);

        return Ok(ApiResponse<PortfolioSummaryResponse>.Ok(new PortfolioSummaryResponse
        {
            PortfolioId = portfolio.Id,
            SeasonId = portfolio.SeasonId,
            CategoryId = portfolio.CategoryId,
            CategoryCode = category?.Code ?? string.Empty,
            CategoryNameAr = category?.NameAr ?? string.Empty,
            CategoryNameEn = category?.NameEn ?? string.Empty,
            DossierStatus = portfolio.DossierStatus,
            BooksSubmittedCount = portfolio.BooksSubmittedCount,
            PagesSubmittedCount = portfolio.PagesSubmittedCount,
            RequiredBooksCount = reqBooks,
            MaxBooksCount = quota?.MaxBooksCount,
            RequiredPagesCount = reqPages,
            MinSummaryWordCount = quota?.MinSummaryWordCount ?? 0,
            CompletionPercent = completion,
            IsQuotaMet = isQuotaMet,
            LoggingDeadlineAt = season?.LoggingDeadlineAt ?? DateTime.UtcNow,
            IsLoggingOpen = isLoggingOpen
        }));
    }

    [Authorize]
    [HttpGet("portfolio/items")]
    [ProducesResponseType(typeof(ApiResponse<PaginatedResponse<PortfolioItemDetailResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPortfolioItems(
        [FromQuery] long? seasonId = null,
        [FromQuery] long? portfolioId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] long? categoryId = null,
        [FromQuery] string? verificationStatus = null,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        [FromQuery] string? sortBy = null,
        [FromQuery] bool descending = true)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var portfolio = await ResolvePortfolioAsync(userId.Value, seasonId, portfolioId, includeItems: false, tracking: false);
        if (portfolio is null) return NotFound(ApiResponse.Fail("No competition portfolio found.", 404));

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = from i in _db.CompetitionSubmissionItems.AsNoTracking()
                    join b in _db.Books.AsNoTracking() on i.BookId equals b.Id
                    where i.PortfolioId == portfolio.Id
                    select new { Item = i, Book = b };

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(x =>
                EF.Functions.ILike(x.Book.Title, pattern) ||
                (x.Book.Author != null && EF.Functions.ILike(x.Book.Author.Name, pattern)) ||
                (x.Book.Publisher != null && EF.Functions.ILike(x.Book.Publisher, pattern)));
        }

        if (categoryId.HasValue)
            query = query.Where(x => x.Book.BookCategories.Any(bc => bc.CategoryId == categoryId.Value));

        if (!string.IsNullOrWhiteSpace(verificationStatus))
            query = query.Where(x => x.Item.VerificationStatus == verificationStatus.Trim().ToLowerInvariant());

        if (fromDate.HasValue)
            query = query.Where(x => x.Item.AddedAt >= fromDate.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));

        if (toDate.HasValue)
            query = query.Where(x => x.Item.AddedAt <= toDate.Value.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc));

        query = (sortBy?.Trim().ToLowerInvariant()) switch
        {
            "oldest" => query.OrderBy(x => x.Item.AddedAt),
            "title" => descending ? query.OrderByDescending(x => x.Book.Title) : query.OrderBy(x => x.Book.Title),
            "pagecount" => descending ? query.OrderByDescending(x => x.Book.PageCount) : query.OrderBy(x => x.Book.PageCount),
            "newest" => query.OrderByDescending(x => x.Item.AddedAt),
            _ => descending ? query.OrderByDescending(x => x.Item.AddedAt) : query.OrderBy(x => x.Item.AddedAt)
        };

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        var rows = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new PortfolioItemDetailResponse
            {
                Id = x.Item.Id,
                PortfolioId = x.Item.PortfolioId,
                BookId = x.Item.BookId,
                BookSubmissionId = x.Item.BookSubmissionId,
                Title = x.Book.Title,
                Author = x.Book.Author != null ? x.Book.Author.Name : string.Empty,
                Publisher = x.Book.Publisher,
                PageCount = x.Book.PageCount,
                CoverImageUrl = x.Book.CoverAsset != null ? x.Book.CoverAsset.Url : null,
                CategoryId = x.Book.BookCategories.OrderBy(bc => bc.SortOrder).Select(bc => (long?)bc.CategoryId).FirstOrDefault(),
                CategoryName = x.Book.BookCategories.OrderBy(bc => bc.SortOrder).Select(bc => bc.Category.Name).FirstOrDefault(),
                CategoryNameAr = x.Book.BookCategories.OrderBy(bc => bc.SortOrder).Select(bc => bc.Category.NameAr).FirstOrDefault(),
                SummaryText = x.Item.SummaryText,
                WordCount = x.Item.WordCount,
                VerificationStatus = x.Item.VerificationStatus,
                AddedAt = x.Item.AddedAt
            }).ToListAsync();

        return Ok(ApiResponse<PaginatedResponse<PortfolioItemDetailResponse>>.Ok(new PaginatedResponse<PortfolioItemDetailResponse>
        {
            Items = rows,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            HasPreviousPage = page > 1,
            HasNextPage = page < totalPages
        }));
    }

    [Authorize]
    [HttpPost("portfolio/items")]
    [ProducesResponseType(typeof(ApiResponse<CompetitionSubmissionItem>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AddPortfolioItem([FromBody] AddPortfolioItemRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var portfolio = await ResolvePortfolioAsync(userId.Value, request.SeasonId, request.PortfolioId, includeItems: false, tracking: false);
        if (portfolio is null) return NotFound(ApiResponse.Fail("No active competition portfolio found.", 404));

        var (season, stage, quota, _) = await LoadRuleContextAsync(portfolio);
        var closedErr = ValidatePortfolioOpen(portfolio, season, stage);
        if (closedErr is not null) return BadRequest(ApiResponse.Fail(closedErr));

        var book = await _db.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == request.BookId && !b.IsDeleted);
        if (book is null) return NotFound(ApiResponse.Fail("Book not found.", 404));
        if (book.ApprovalStatus != "approved")
        {
            var hasApprovedSub = request.BookSubmissionId.HasValue && await _db.BookSubmissions.AnyAsync(s =>
                s.Id == request.BookSubmissionId.Value &&
                s.UserId == userId.Value &&
                s.BookId == book.Id &&
                s.SubmissionStatus == "approved");
            if (!hasApprovedSub)
                return BadRequest(ApiResponse.Fail($"Book '{book.Title}' is '{book.ApprovalStatus}' and must be approved before adding to your official portfolio."));
        }

        var wordCount = CountWords(request.SummaryText);
        if (quota is not null && quota.MinSummaryWordCount > 0 && wordCount < quota.MinSummaryWordCount)
            return BadRequest(ApiResponse.Fail($"Summary has {wordCount} words, but your competition category requires at least {quota.MinSummaryWordCount} words."));

        var existingCount = await _db.CompetitionSubmissionItems.CountAsync(i => i.PortfolioId == portfolio.Id);
        if (quota?.MaxBooksCount is int maxBooks && existingCount >= maxBooks)
            return BadRequest(ApiResponse.Fail($"Maximum allowed books ({maxBooks}) reached for your competition category."));

        if (await _db.CompetitionSubmissionItems.AnyAsync(i => i.PortfolioId == portfolio.Id && i.BookId == request.BookId))
            return BadRequest(ApiResponse.Fail("This book is already in your portfolio."));

        // Ensure composite FK (user_id, book_id) -> user_books exists
        if (!await _db.UserBooks.AnyAsync(ub => ub.UserId == userId.Value && ub.BookId == request.BookId))
        {
            _db.UserBooks.Add(new UserBook
            {
                UserId = userId.Value,
                BookId = request.BookId,
                ReadStatus = "finished",
                StartDate = DateTime.UtcNow,
                EndDate = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
        }

        // PostgreSQL trigger `trg_competition_submission_items_counts` atomically maintains
        // books_submitted_count and pages_submitted_count (no EF navigation fixup N+1 bug).
        var item = new CompetitionSubmissionItem
        {
            PortfolioId = portfolio.Id,
            UserId = userId.Value,
            BookId = request.BookId,
            BookSubmissionId = request.BookSubmissionId,
            SummaryText = request.SummaryText.Trim(),
            WordCount = wordCount,
            VerificationStatus = "pending",
            Version = 1,
            AddedAt = DateTime.UtcNow
        };
        _db.CompetitionSubmissionItems.Add(item);
        await _db.SaveChangesAsync();

        return StatusCode(201, ApiResponse<CompetitionSubmissionItem>.Created(item, "Book added to competition portfolio."));
    }

    [Authorize]
    [HttpPost("portfolio/items/bulk")]
    [ProducesResponseType(typeof(ApiResponse<BulkOperationResultResponse<CompetitionSubmissionItem>>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> BulkAddPortfolioItems([FromBody] BulkAddPortfolioItemsRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var portfolio = await ResolvePortfolioAsync(userId.Value, request.SeasonId, request.PortfolioId, includeItems: false, tracking: false);
        if (portfolio is null) return NotFound(ApiResponse.Fail("No active competition portfolio found.", 404));

        var (season, stage, quota, _) = await LoadRuleContextAsync(portfolio);
        var closedErr = ValidatePortfolioOpen(portfolio, season, stage);
        if (closedErr is not null) return BadRequest(ApiResponse.Fail(closedErr));

        var bookIds = request.Items.Select(i => i.BookId).Distinct().ToList();
        var books = await _db.Books.AsNoTracking()
            .Where(b => bookIds.Contains(b.Id) && !b.IsDeleted)
            .ToDictionaryAsync(b => b.Id);

        var existingItemBookIds = (await _db.CompetitionSubmissionItems.AsNoTracking()
                .Where(i => i.PortfolioId == portfolio.Id)
                .Select(i => i.BookId)
                .ToListAsync()).ToHashSet();

        var existingUserBookIds = (await _db.UserBooks.AsNoTracking()
                .Where(ub => ub.UserId == userId.Value && bookIds.Contains(ub.BookId))
                .Select(ub => ub.BookId)
                .ToListAsync()).ToHashSet();

        var result = new BulkOperationResultResponse<CompetitionSubmissionItem> { RequestedCount = request.Items.Count };
        var seenInBatch = new HashSet<long>();
        var itemsToAdd = new List<CompetitionSubmissionItem>();
        var userBooksToAdd = new List<UserBook>();

        await using var tx = await _db.Database.BeginTransactionAsync();

        for (var i = 0; i < request.Items.Count; i++)
        {
            var reqItem = request.Items[i];
            var words = CountWords(reqItem.SummaryText);
            string? error = null;

            if (!books.TryGetValue(reqItem.BookId, out var book))
                error = $"Book {reqItem.BookId} not found.";
            else if (book.ApprovalStatus != "approved")
                error = $"Book '{book.Title}' is '{book.ApprovalStatus}' and not approved.";
            else if (existingItemBookIds.Contains(reqItem.BookId))
                error = $"Book {reqItem.BookId} is already in your portfolio.";
            else if (!seenInBatch.Add(reqItem.BookId))
                error = $"Duplicate bookId {reqItem.BookId} inside batch.";
            else if (quota is not null && quota.MinSummaryWordCount > 0 && words < quota.MinSummaryWordCount)
                error = $"Summary has {words} words; minimum required is {quota.MinSummaryWordCount}.";
            else if (quota?.MaxBooksCount is int maxBooks && existingItemBookIds.Count + itemsToAdd.Count >= maxBooks)
                error = $"Maximum allowed books ({maxBooks}) reached for your competition category.";

            if (error is not null)
            {
                result.Errors.Add(new BulkItemError { Index = i, Reference = reqItem.BookId.ToString(), Error = error });
                continue;
            }

            if (existingUserBookIds.Add(reqItem.BookId))
            {
                userBooksToAdd.Add(new UserBook
                {
                    UserId = userId.Value,
                    BookId = reqItem.BookId,
                    ReadStatus = "finished",
                    StartDate = DateTime.UtcNow,
                    EndDate = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                });
            }

            itemsToAdd.Add(new CompetitionSubmissionItem
            {
                PortfolioId = portfolio.Id,
                UserId = userId.Value,
                BookId = reqItem.BookId,
                BookSubmissionId = reqItem.BookSubmissionId,
                SummaryText = reqItem.SummaryText.Trim(),
                WordCount = words,
                VerificationStatus = "pending",
                Version = 1,
                AddedAt = DateTime.UtcNow
            });
        }

        if (request.AllOrNothing && result.Errors.Count > 0)
        {
            await tx.RollbackAsync();
            result.FailedCount = result.Errors.Count;
            return BadRequest(ApiResponse<BulkOperationResultResponse<CompetitionSubmissionItem>>.Fail(
                "Bulk add failed validation; no books were added.", 400,
                result.Errors.Select(e => $"[{e.Index}] bookId={e.Reference}: {e.Error}").ToList()));
        }

        if (userBooksToAdd.Count > 0)
        {
            _db.UserBooks.AddRange(userBooksToAdd);
            await _db.SaveChangesAsync();
        }
        if (itemsToAdd.Count > 0)
        {
            _db.CompetitionSubmissionItems.AddRange(itemsToAdd);
            await _db.SaveChangesAsync();
        }
        await tx.CommitAsync();

        result.Created = itemsToAdd;
        result.CreatedCount = itemsToAdd.Count;
        result.FailedCount = result.Errors.Count;
        return StatusCode(201, ApiResponse<BulkOperationResultResponse<CompetitionSubmissionItem>>.Created(
            result, $"Added {result.CreatedCount} of {result.RequestedCount} books to competition portfolio."));
    }

    [Authorize]
    [HttpPut("portfolio/items/{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<CompetitionSubmissionItem>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdatePortfolioItem(long id, [FromBody] UpdatePortfolioItemRequest request)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var item = await _db.CompetitionSubmissionItems.FirstOrDefaultAsync(i => i.Id == id && i.UserId == userId.Value);
        if (item is null) return NotFound(ApiResponse.Fail("Portfolio item not found.", 404));

        var portfolio = await _db.CompetitionSubmissions.AsNoTracking().FirstOrDefaultAsync(p => p.Id == item.PortfolioId);
        if (portfolio is null) return NotFound(ApiResponse.Fail("Portfolio not found.", 404));

        var (season, stage, quota, _) = await LoadRuleContextAsync(portfolio);
        var closedErr = ValidatePortfolioOpen(portfolio, season, stage);
        if (closedErr is not null) return BadRequest(ApiResponse.Fail(closedErr));

        var words = CountWords(request.SummaryText);
        if (quota is not null && quota.MinSummaryWordCount > 0 && words < quota.MinSummaryWordCount)
            return BadRequest(ApiResponse.Fail($"Summary has {words} words, but your competition category requires at least {quota.MinSummaryWordCount} words."));

        item.SummaryText = request.SummaryText.Trim();
        item.WordCount = words;
        item.Version++;
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<CompetitionSubmissionItem>.Ok(item, "Portfolio item updated."));
    }

    [Authorize]
    [HttpDelete("portfolio/items/{id:long}")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeletePortfolioItem(long id)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var item = await _db.CompetitionSubmissionItems.FirstOrDefaultAsync(i => i.Id == id && i.UserId == userId.Value);
        if (item is null) return NotFound(ApiResponse.Fail("Portfolio item not found.", 404));

        var portfolio = await _db.CompetitionSubmissions.AsNoTracking().FirstOrDefaultAsync(p => p.Id == item.PortfolioId);
        if (portfolio is null) return NotFound(ApiResponse.Fail("Portfolio not found.", 404));

        var (season, stage, _, _) = await LoadRuleContextAsync(portfolio);
        var closedErr = ValidatePortfolioOpen(portfolio, season, stage);
        if (closedErr is not null) return BadRequest(ApiResponse.Fail(closedErr));

        // PostgreSQL trigger recalculates books_submitted_count and pages_submitted_count
        _db.CompetitionSubmissionItems.Remove(item);
        await _db.SaveChangesAsync();

        return Ok(ApiResponse.Ok("Book removed from competition portfolio."));
    }

    [Authorize]
    [HttpPost("portfolio/submit")]
    [ProducesResponseType(typeof(ApiResponse<CompetitionSubmission>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SubmitPortfolio([FromQuery] long? seasonId = null, [FromQuery] long? portfolioId = null)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized(ApiResponse.Fail("Invalid token.", 401));

        var portfolio = await ResolvePortfolioAsync(userId.Value, seasonId, portfolioId, includeItems: true, tracking: true);
        if (portfolio is null) return NotFound(ApiResponse.Fail("No portfolio found.", 404));

        var (season, stage, quota, _) = await LoadRuleContextAsync(portfolio);
        var closedErr = ValidatePortfolioOpen(portfolio, season, stage);
        if (closedErr is not null) return BadRequest(ApiResponse.Fail(closedErr));

        if (portfolio.Items.Count == 0)
            return BadRequest(ApiResponse.Fail("Add at least one book before submitting your portfolio."));

        if (quota is not null)
        {
            if (portfolio.Items.Count < quota.RequiredBooksCount)
                return BadRequest(ApiResponse.Fail(
                    $"Your category requires at least {quota.RequiredBooksCount} books before submission (currently {portfolio.Items.Count})."));

            if (quota.RequiredPagesCount.HasValue)
            {
                var bookIds = portfolio.Items.Select(i => i.BookId).ToList();
                var totalPages = await _db.Books.AsNoTracking()
                    .Where(b => bookIds.Contains(b.Id))
                    .SumAsync(b => b.PageCount ?? 0);
                if (totalPages < quota.RequiredPagesCount.Value)
                    return BadRequest(ApiResponse.Fail(
                        $"Your category requires at least {quota.RequiredPagesCount.Value} total pages before submission (currently {totalPages})."));
            }

            if (quota.MinSummaryWordCount > 0)
            {
                var shortItems = portfolio.Items.Count(i => i.WordCount < quota.MinSummaryWordCount);
                if (shortItems > 0)
                    return BadRequest(ApiResponse.Fail(
                        $"{shortItems} book summary/summaries are below the minimum {quota.MinSummaryWordCount} word count."));
            }
        }

        portfolio.DossierStatus = "submitted";
        portfolio.SubmittedAt = DateTime.UtcNow;
        portfolio.Version++;
        portfolio.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<CompetitionSubmission>.Ok(portfolio, "Competition portfolio submitted for review."));
    }

    // ── Helpers ──

    private async Task<CompetitionSubmission?> ResolvePortfolioAsync(
        long userId, long? seasonId, long? portfolioId, bool includeItems, bool tracking)
    {
        var q = _db.CompetitionSubmissions.Where(p => p.UserId == userId);
        if (!tracking) q = q.AsNoTracking();
        if (includeItems) q = q.Include(p => p.Items);
        if (portfolioId.HasValue) return await q.FirstOrDefaultAsync(p => p.Id == portfolioId.Value);
        if (seasonId.HasValue) q = q.Where(p => p.SeasonId == seasonId.Value);
        return await q.OrderByDescending(p => p.CreatedAt).FirstOrDefaultAsync();
    }

    private async Task<(CompetitionSeason? Season, CompetitionStage? Stage, CompetitionQuota? Quota, CompetitionCategory? Category)>
        LoadRuleContextAsync(CompetitionSubmission portfolio)
    {
        var season = await _db.CompetitionSeasons.AsNoTracking().FirstOrDefaultAsync(s => s.Id == portfolio.SeasonId);
        var stage = await _db.CompetitionStages.AsNoTracking().FirstOrDefaultAsync(st => st.Id == portfolio.CurrentStageId);
        var quota = await _db.CompetitionQuotas.AsNoTracking()
            .FirstOrDefaultAsync(q => q.SeasonId == portfolio.SeasonId && q.CategoryId == portfolio.CategoryId);
        var category = await _db.CompetitionCategories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == portfolio.CategoryId);
        return (season, stage, quota, category);
    }

    private static string? ValidatePortfolioOpen(CompetitionSubmission portfolio, CompetitionSeason? season, CompetitionStage? stage)
    {
        if (portfolio.DossierStatus is "submitted" or "under_review" or "approved" or "locked")
            return $"Portfolio is '{portfolio.DossierStatus}' and cannot be modified.";
        if (season is not null && season.LoggingDeadlineAt < DateTime.UtcNow)
            return "The book logging deadline for this competition season has passed.";
        if (stage is not null && stage.IsLocked)
            return $"Stage '{stage.Name}' is currently locked.";
        return null;
    }

    private static int CountWords(string text)
        => string.IsNullOrWhiteSpace(text)
            ? 0
            : text.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

    private long? GetUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return claim is not null && long.TryParse(claim, out var id) ? id : null;
    }
}
