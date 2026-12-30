using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using MyApi.Data;
using MyApi.Middleware;
using MyApi.Services;
using MyApi.Swagger;
using Serilog;

// ───────────── SERILOG BOOTSTRAP ─────────────
// Structured logging — much better than Console.WriteLine / print()
// Logs to console AND files with automatic rotation
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File("logs/log-.txt",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 30,
        fileSizeLimitBytes: 10_485_760) // 10 MB per file
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Replace default logging with Serilog
    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .WriteTo.Console()
        .WriteTo.File("logs/log-.txt",
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: 30,
            fileSizeLimitBytes: 10_485_760));

    // ───────────── DATABASE (PostgreSQL + FORCE RLS session interceptor) ─────────────
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(connectionString))
        throw new InvalidOperationException(
            "ConnectionStrings:DefaultConnection is not configured. Use `dotnet user-secrets` in dev or environment variables in production.");

    var jwtKey = builder.Configuration["Jwt:Key"];
    if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
        throw new InvalidOperationException(
            "Jwt:Key must be configured with at least 32 characters via `dotnet user-secrets` or environment variables.");

    var signingKeys = new List<SecurityKey>
    {
        new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };
    var previousJwtKey = builder.Configuration["Jwt:PreviousKey"];
    if (!string.IsNullOrWhiteSpace(previousJwtKey) && previousJwtKey.Length >= 32)
        signingKeys.Add(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(previousJwtKey)));

    builder.Services.AddHttpContextAccessor();
    builder.Services.Configure<RouteOptions>(o => o.LowercaseUrls = true);
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = 1;
        var configuredProxies = builder.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>();
        if (configuredProxies is { Length: > 0 })
        {
            foreach (var proxy in configuredProxies)
            {
                if (IPAddress.TryParse(proxy, out var ip))
                    options.KnownProxies.Add(ip);
            }
        }
    });
    builder.Services.AddSingleton<RlsDbConnectionInterceptor>();
    builder.Services.AddDbContext<AppDbContext>((sp, options) =>
        options.UseNpgsql(connectionString, npgsql => npgsql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery))
               .AddInterceptors(sp.GetRequiredService<RlsDbConnectionInterceptor>()));

    // ───────────── JWT AUTHENTICATION ─────────────
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = builder.Configuration["Jwt:Issuer"],
                ValidAudience = builder.Configuration["Jwt:Audience"],
                IssuerSigningKeys = signingKeys,
                // Reduce clock skew from default 5 min to 30 seconds
                ClockSkew = TimeSpan.FromSeconds(30)
            };

            // Return proper JSON error for unauthorized requests (not just 401)
            options.Events = new JwtBearerEvents
            {
                OnChallenge = async context =>
                {
                    context.HandleResponse();
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    context.Response.ContentType = "application/json";

                    var message = context.AuthenticateFailure is SecurityTokenExpiredException
                        ? "Access token has expired. Call /api/auth/refresh-token or login again, then update the Authorize token."
                        : "You are not authenticated. Please login first.";

                    var response = new
                    {
                        success = false,
                        message,
                        statusCode = 401
                    };

                    await context.Response.WriteAsync(
                        JsonSerializer.Serialize(response, new JsonSerializerOptions
                        {
                            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                        }));
                },
                OnForbidden = async context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    context.Response.ContentType = "application/json";

                    var response = new
                    {
                        success = false,
                        message = "You do not have permission to access this resource.",
                        statusCode = 403
                    };

                    await context.Response.WriteAsync(
                        JsonSerializer.Serialize(response, new JsonSerializerOptions
                        {
                            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                        }));
                }
            };
        });

    builder.Services.AddAuthorizationBuilder()
        .AddPolicy("RequireAdmin", p => p.RequireClaim("user_type", "admin"))
        .AddPolicy("RequireCoordinatorOrAdmin", p => p.RequireClaim("user_type", "admin", "coordinator"))
        .AddPolicy("RequireEvaluatorOrAdmin", p => p.RequireClaim("user_type", "admin", "evaluator"));

    // Built-in in-process OutputCache for strictly public, non-user-specific reference endpoints
    builder.Services.AddOutputCache(options =>
    {
        options.AddPolicy("PublicReference60s", p => p.Expire(TimeSpan.FromSeconds(60)));
    });

    // ───────────── RATE LIMITING ─────────────
    // Prevents brute force attacks and API abuse
    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

        // Return proper JSON for rate-limited requests (fail fast with Retry-After)
        options.OnRejected = async (context, cancellationToken) =>
        {
            context.HttpContext.Response.ContentType = "application/json";
            if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                context.HttpContext.Response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
            else
                context.HttpContext.Response.Headers.RetryAfter = "60";

            var response = new
            {
                success = false,
                message = "Too many requests. Please try again later.",
                statusCode = 429
            };
            await context.HttpContext.Response.WriteAsync(
                JsonSerializer.Serialize(response, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                }),
                cancellationToken);
        };

        // General API rate limit: 100 requests per minute per IP (QueueLimit=0 -> fail fast 429)
        options.AddPolicy("general", httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 100,
                    Window = TimeSpan.FromMinutes(1),
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit = 0
                }));

        // Strict rate limit for auth endpoints: 10 requests per minute per IP
        options.AddPolicy("auth", httpContext =>
            RateLimitPartition.GetSlidingWindowLimiter(
                partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(1),
                    SegmentsPerWindow = 2,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit = 2
                }));
    });

    // ───────────── REGISTER SERVICES ─────────────
    builder.Services.AddHttpClient("ai_provider", c => c.Timeout = TimeSpan.FromSeconds(30));
    builder.Services.AddSingleton<IEncryptionService, AesGcmEncryptionService>();
    builder.Services.AddSingleton<IFileStorageService, LocalFileStorageService>();
    builder.Services.AddSingleton<IReportRenderer, ReportRenderer>();
    builder.Services.AddSingleton<IOtpDeliveryService>(sp =>
    {
        var cfg = sp.GetRequiredService<IConfiguration>();
        if (!string.IsNullOrWhiteSpace(cfg["Smtp:Host"]) && !string.IsNullOrWhiteSpace(cfg["Smtp:From"]))
            return new SmtpOtpDeliveryService(cfg, sp.GetRequiredService<ILogger<SmtpOtpDeliveryService>>());
        return new LoggingOtpDeliveryService(sp.GetRequiredService<ILogger<LoggingOtpDeliveryService>>(), sp.GetRequiredService<IHostEnvironment>());
    });
    builder.Services.AddHostedService<MatviewRefreshHostedService>();
    builder.Services.AddSingleton<IAiInterviewProvider>(sp =>
    {
        var cfg = sp.GetRequiredService<IConfiguration>();
        if (!string.IsNullOrWhiteSpace(cfg["Ai:Endpoint"]) && !string.IsNullOrWhiteSpace(cfg["Ai:ApiKey"]))
        {
            var http = sp.GetRequiredService<IHttpClientFactory>().CreateClient("ai_provider");
            return new OpenAiCompatibleAiProvider(http, cfg, sp.GetRequiredService<ILogger<OpenAiCompatibleAiProvider>>());
        }
        return new StructuredLocalAiProvider();
    });
    builder.Services.AddScoped<IAuditService, AuditService>();
    builder.Services.AddScoped<ITokenService, TokenService>();
    builder.Services.AddScoped<IAuthService, AuthService>();
    builder.Services.AddScoped<IBookService, BookService>();
    builder.Services.AddScoped<ICategoryService, CategoryService>();
    builder.Services.AddScoped<ISettingsService, SettingsService>();
    builder.Services.AddScoped<IBookCommentService, BookCommentService>();
    builder.Services.AddScoped<IBookSubmissionService, BookSubmissionService>();
    builder.Services.AddScoped<IComplaintService, ComplaintService>();

    // Register all FluentValidation validators from this assembly
    builder.Services.AddValidatorsFromAssemblyContaining<Program>();

    // ───────────── REQUEST BODY SIZE LIMIT ─────────────
    // Prevent large payload DoS attacks (1 MB max per request)
    builder.WebHost.ConfigureKestrel(options =>
    {
        options.AddServerHeader = false;
        options.Limits.MaxRequestBodySize = 1_048_576; // 1 MB
    });

    // ───────────── CONTROLLERS & SWAGGER ─────────────
    builder.Services.AddControllers(options =>
        {
            options.Filters.Add<ValidationActionFilter>();
        })
        .AddJsonOptions(options =>
        {
            // Consistent JSON formatting across all responses
            options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            options.JsonSerializerOptions.DefaultIgnoreCondition =
                System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
        });

    // Suppress default ModelState validation — FluentValidation handles it
    builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(options =>
        options.SuppressModelStateInvalidFilter = true);

    builder.Services.AddOpenApi();

    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "NRP MyApi — All Endpoints",
            Version = "v1",
            Description = "Complete National Reading Project v5.0 REST API (104 tables, 11 views). " +
                          "Use the definition dropdown at the top right to filter by Public/Participant, Coordinator & Judging, or Admin & Ops."
        });

        options.SwaggerDoc("v1-public", new OpenApiInfo
        {
            Title = "NRP MyApi — Participant & Public API",
            Version = "v1",
            Description = "Endpoints for anonymous browsing and authenticated participants (Mobile & Web client)."
        });

        options.SwaggerDoc("v1-staff", new OpenApiInfo
        {
            Title = "NRP MyApi — Coordinator & Judging",
            Version = "v1",
            Description = "Endpoints requiring Coordinator, Evaluator, or Admin privileges."
        });

        options.SwaggerDoc("v1-admin", new OpenApiInfo
        {
            Title = "NRP MyApi — Admin & Ops",
            Version = "v1",
            Description = "Admin-only configuration, audit logs, monitoring, and materialized view refresh endpoints."
        });

        options.DocInclusionPredicate(SwaggerDocSelector.Includes);
        options.OperationFilter<SwaggerMetadataOperationFilter>();
        options.DocumentFilter<SwaggerTagsDocumentFilter>();

        var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
        if (File.Exists(xmlPath))
            options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);

        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "Bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Paste your JWT access token here (without 'Bearer ' prefix)"
        });
    });

    // ───────────── CORS ─────────────
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("Development", policy =>
        {
            policy.AllowAnyOrigin()
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        });

        // Tighter production CORS — update AllowedOrigins in appsettings.Production.json
        options.AddPolicy("Production", policy =>
        {
            var allowedOrigins = builder.Configuration
                .GetSection("Cors:AllowedOrigins")
                .Get<string[]>() ?? ["http://localhost"];

            policy.WithOrigins(allowedOrigins)
                  .AllowAnyMethod()
                  .AllowAnyHeader()
                  .AllowCredentials();
        });
    });

    // ───────────── HEALTH CHECKS ─────────────
    builder.Services.AddHealthChecks()
        .AddDbContextCheck<AppDbContext>();

    var app = builder.Build();

    // ───────────── VERIFY DATABASE CONNECTIVITY ─────────────
    // Schema DDL is owned by `database/v5/*.sql` and future EF Core migrations (no EnsureCreated).
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var canConnect = await db.Database.CanConnectAsync();
        if (!canConnect)
            throw new InvalidOperationException("Unable to connect to PostgreSQL database `nrp_dev`.");
        Log.Information("Connected to PostgreSQL database successfully.");
    }

    // ───────────── MIDDLEWARE PIPELINE ─────────────
    // Order matters! Each middleware runs in this exact order.

    // 0) Trusted reverse proxy headers (prevents X-Forwarded-For spoofing while keeping per-IP rate limiting accurate)
    app.UseForwardedHeaders();

    // 1) Security headers on EVERY response
    app.UseMiddleware<SecurityHeadersMiddleware>();

    // 2) Global exception handler — catches all unhandled errors
    app.UseMiddleware<ExceptionHandlingMiddleware>();

    // 3) Serilog request logging — log every HTTP request
    app.UseSerilogRequestLogging(options =>
    {
        options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
        {
            diagnosticContext.Set("RemoteIp", httpContext.Connection.RemoteIpAddress);
        };
    });

    // 4) Swagger UI (dev only)
    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "All Endpoints (v1)");
            options.SwaggerEndpoint("/swagger/v1-public/swagger.json", "Participant & Public API");
            options.SwaggerEndpoint("/swagger/v1-staff/swagger.json", "Coordinator & Judging");
            options.SwaggerEndpoint("/swagger/v1-admin/swagger.json", "Admin & Ops");
            options.RoutePrefix = string.Empty;
            options.DocumentTitle = "NRP MyApi — Swagger UI";
            options.DocExpansion(Swashbuckle.AspNetCore.SwaggerUI.DocExpansion.List);
            options.DefaultModelsExpandDepth(0);
            options.EnableFilter();
            options.EnableDeepLinking();
            options.DisplayRequestDuration();
            options.EnablePersistAuthorization();
        });
    }

    // 5) CORS — use different policies per environment
    var corsPolicy = app.Environment.IsDevelopment() ? "Development" : "Production";
    app.UseCors(corsPolicy);

    // 6) Rate limiting + OutputCache (public endpoints only)
    app.UseRateLimiter();
    app.UseOutputCache();

    // 7) Authentication & Authorization
    app.UseAuthentication();
    app.UseAuthorization();

    // 8) Map controllers and health check endpoint
    app.MapControllers()
       .RequireRateLimiting("general"); // Apply general rate limit to all endpoints

    app.MapHealthChecks("/health");

    Log.Information("MyApi started successfully on {Environment}", app.Environment.EnvironmentName);
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
