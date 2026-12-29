using Microsoft.EntityFrameworkCore;
using MyApi.Data;
using MyApi.Models;
using MyApi.Models.DTOs;

namespace MyApi.Services;

public interface ISettingsService
{
    Task<UserSettingsResponse> GetAsync(long userId);
    Task<UserSettingsResponse> UpdateAsync(long userId, UpdateUserSettingsRequest request);
}

public class SettingsService : ISettingsService
{
    private readonly AppDbContext _db;

    public SettingsService(AppDbContext db) => _db = db;

    public async Task<UserSettingsResponse> GetAsync(long userId)
    {
        var settings = await GetOrCreateAsync(userId);
        return Map(settings);
    }

    public async Task<UserSettingsResponse> UpdateAsync(long userId, UpdateUserSettingsRequest request)
    {
        var s = await GetOrCreateAsync(userId);

        if (request.Language is not null) s.Language = request.Language;
        if (request.PushNotificationsEnabled.HasValue) s.PushNotificationsEnabled = request.PushNotificationsEnabled.Value;
        if (request.StageQualificationAlerts.HasValue) s.StageQualificationAlerts = request.StageQualificationAlerts.Value;
        if (request.CoordinatorMessageAlerts.HasValue) s.CoordinatorMessageAlerts = request.CoordinatorMessageAlerts.Value;
        if (request.StreakAlerts.HasValue) s.StreakAlerts = request.StreakAlerts.Value;
        if (request.LibraryUpdateAlerts.HasValue) s.LibraryUpdateAlerts = request.LibraryUpdateAlerts.Value;
        if (request.CommunityAlerts.HasValue) s.CommunityAlerts = request.CommunityAlerts.Value;
        if (request.BroadcastAlerts.HasValue) s.BroadcastAlerts = request.BroadcastAlerts.Value;
        if (request.ProfileVisibility is not null) s.ProfileVisibility = request.ProfileVisibility;
        if (request.ShowReadingActivity.HasValue) s.ShowReadingActivity = request.ShowReadingActivity.Value;
        if (request.ShowInLeaderboards.HasValue) s.ShowInLeaderboards = request.ShowInLeaderboards.Value;
        if (request.FontScale.HasValue) s.FontScale = request.FontScale.Value;
        if (request.ReduceMotion.HasValue) s.ReduceMotion = request.ReduceMotion.Value;
        if (request.HighContrastText.HasValue) s.HighContrastText = request.HighContrastText.Value;
        if (request.ScreenReaderHints.HasValue) s.ScreenReaderHints = request.ScreenReaderHints.Value;
        s.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Map(s);
    }

    private async Task<UserSettings> GetOrCreateAsync(long userId)
    {
        var existing = await _db.UserSettings.FirstOrDefaultAsync(x => x.UserId == userId);
        if (existing is not null) return existing;

        var created = new UserSettings
        {
            UserId = userId,
            Language = "ar",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.UserSettings.Add(created);
        await _db.SaveChangesAsync();
        return created;
    }

    private static UserSettingsResponse Map(UserSettings s) => new()
    {
        Language = s.Language,
        PushNotificationsEnabled = s.PushNotificationsEnabled,
        StageQualificationAlerts = s.StageQualificationAlerts,
        CoordinatorMessageAlerts = s.CoordinatorMessageAlerts,
        StreakAlerts = s.StreakAlerts,
        LibraryUpdateAlerts = s.LibraryUpdateAlerts,
        CommunityAlerts = s.CommunityAlerts,
        BroadcastAlerts = s.BroadcastAlerts,
        ProfileVisibility = s.ProfileVisibility,
        ShowReadingActivity = s.ShowReadingActivity,
        ShowInLeaderboards = s.ShowInLeaderboards,
        FontScale = s.FontScale,
        ReduceMotion = s.ReduceMotion,
        HighContrastText = s.HighContrastText,
        ScreenReaderHints = s.ScreenReaderHints,
        UpdatedAt = s.UpdatedAt
    };
}
