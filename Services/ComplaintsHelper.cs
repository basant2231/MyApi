using MyApi.Models;
using MyApi.Models.DTOs;

namespace MyApi.Services;

/// <summary>
/// Deterministic helpers for NRP Complaints &amp; Grievances: Egypt business-day SLA
/// (Fri/Sat weekend), localized Arabic labels, filter normalization, and 4-step
/// mobile status timeline.
/// </summary>
public static class ComplaintsHelper
{
    public const string DefaultSlaTextAr = "سيتم الرد على شكواك خلال 3-5 أيام عمل";
    public const string DefaultUnassignedEmptyMessageAr = "لا توجد ردود حتى الآن. الشكوى غير معينة لأي مسؤول.";
    public const string DefaultAssignedEmptyMessageAr = "لا توجد ردود حتى الآن.";
    public const string DefaultEscalationMessageAr = "تم تصعيد الشكوى إلى أولوية عاجلة للمتابعة الفورية.";

    public static DateTime AddEgyptBusinessDays(DateTime startUtc, int businessDays)
    {
        if (businessDays <= 0) return startUtc;
        var current = startUtc;
        var added = 0;
        while (added < businessDays)
        {
            current = current.AddDays(1);
            if (current.DayOfWeek is not (DayOfWeek.Friday or DayOfWeek.Saturday))
                added++;
        }
        return current;
    }

    public static string NormalizeFilter(string? filter)
    {
        if (string.IsNullOrWhiteSpace(filter)) return "all";
        var normalized = filter.Trim().ToLowerInvariant();
        return normalized is "all" or "open" or "closed"
            ? normalized
            : throw new ArgumentException("Filter must be 'all', 'open', or 'closed'.", nameof(filter));
    }

    public static bool IsClosedStatus(string? status)
        => status is "resolved" or "closed";

    public static string GetStatusLabelAr(string? status) => status?.Trim().ToLowerInvariant() switch
    {
        "open" => "مفتوحة",
        "under_review" => "قيد المراجعة",
        "in_progress" => "جاري المعالجة",
        "resolved" => "تم الحل",
        "closed" => "مغلقة",
        _ => status ?? string.Empty
    };

    public static string GetPriorityLabelAr(string? priority) => priority?.Trim().ToLowerInvariant() switch
    {
        "normal" => "عادي",
        "important" => "مهم",
        "urgent" => "عاجل",
        _ => priority ?? string.Empty
    };

    public static string GetComplaintTypeLabelAr(string? complaintType) => complaintType?.Trim().ToLowerInvariant() switch
    {
        "technical" or "tech" => "مشكلة تقنية",
        "book" or "books" => "مشكلة في الكتب",
        "account" => "مشكلة في الحساب",
        "appeal" or "grievance" => "تظلم",
        "inquiry" or "question" => "استفسار",
        "certificate" => "مشكلة في الشهادة",
        "competition" => "مشكلة في المسابقة",
        "other" => "أخرى",
        _ => complaintType ?? string.Empty
    };

    public static string? ExtractFileName(Asset? asset)
    {
        if (asset is null) return null;
        if (!string.IsNullOrWhiteSpace(asset.AltText)) return asset.AltText.Trim();
        var url = asset.Url ?? string.Empty;
        var refIdx = url.IndexOf("?ref=", StringComparison.OrdinalIgnoreCase);
        if (refIdx >= 0) return url[(refIdx + 5)..];
        var clean = url.Split('?', '#')[0];
        var lastSlash = clean.LastIndexOf('/');
        return lastSlash >= 0 && lastSlash < clean.Length - 1 ? clean[(lastSlash + 1)..] : clean;
    }

    public static List<ComplaintTimelineStepDto> BuildTimeline(
        Complaint complaint,
        IReadOnlyList<ComplaintUpdate> orderedUpdates)
    {
        var firstStaffUpdate = orderedUpdates.FirstOrDefault(u => u.AuthorUserId.HasValue && u.AuthorUserId.Value != complaint.UserId);
        var hasSupportReceipt = complaint.Status != "open"
            || complaint.AssignedCoordinatorId.HasValue
            || firstStaffUpdate is not null;

        var receivedAt = firstStaffUpdate?.CreatedAt
            ?? orderedUpdates.FirstOrDefault(u => u.StatusSnapshot != "open")?.CreatedAt
            ?? (complaint.AssignedCoordinatorId.HasValue ? complaint.UpdatedAt : null);

        var isClosed = IsClosedStatus(complaint.Status);
        var isUnderReviewOrProgress = complaint.Status is "under_review" or "in_progress";
        var reviewStartedAt = orderedUpdates.FirstOrDefault(u => u.StatusSnapshot is "under_review" or "in_progress")?.CreatedAt
            ?? (isUnderReviewOrProgress ? complaint.UpdatedAt : null);

        var reviewDesc = complaint.Status == "in_progress"
            ? "جاري معالجة الشكوى من قبل الفريق المختص"
            : "جاري فحص المشكلة من قبل المنسق التقني";

        return
        [
            new ComplaintTimelineStepDto
            {
                StepKey = "submitted",
                TitleAr = "تم إرسال الشكوى",
                DescriptionAr = "تم تسجيل الشكوى بنجاح",
                IsCompleted = true,
                IsCurrent = false,
                CompletedAt = complaint.CreatedAt
            },
            new ComplaintTimelineStepDto
            {
                StepKey = "received",
                TitleAr = "تم الاستلام من قبل الدعم",
                DescriptionAr = hasSupportReceipt ? "استلم فريق الدعم الشكوى" : "في انتظار استلام فريق الدعم",
                IsCompleted = hasSupportReceipt,
                IsCurrent = !hasSupportReceipt && !isClosed,
                CompletedAt = hasSupportReceipt ? receivedAt : null
            },
            new ComplaintTimelineStepDto
            {
                StepKey = "under_review",
                TitleAr = complaint.Status == "in_progress" ? "جاري المعالجة" : "قيد المراجعة",
                DescriptionAr = reviewDesc,
                IsCompleted = isClosed,
                IsCurrent = isUnderReviewOrProgress || (complaint.Status == "open" && hasSupportReceipt),
                CompletedAt = isClosed ? (complaint.ResolvedAt ?? reviewStartedAt) : reviewStartedAt
            },
            new ComplaintTimelineStepDto
            {
                StepKey = "resolved",
                TitleAr = complaint.Status == "closed" ? "تم إغلاق الشكوى" : "تم الحل",
                DescriptionAr = isClosed
                    ? (string.IsNullOrWhiteSpace(complaint.OfficialResolutionDecision)
                        ? "تم الانتهاء من معالجة الشكوى"
                        : complaint.OfficialResolutionDecision!)
                    : "سيتم إشعارك فور صدور القرار",
                IsCompleted = isClosed,
                IsCurrent = false,
                CompletedAt = isClosed ? (complaint.ResolvedAt ?? complaint.UpdatedAt) : null
            }
        ];
    }

    public static string? BuildEmptyFollowUpMessage(bool hasStaffReplies, bool isUnassigned)
    {
        if (hasStaffReplies) return null;
        return isUnassigned ? DefaultUnassignedEmptyMessageAr : DefaultAssignedEmptyMessageAr;
    }
}
