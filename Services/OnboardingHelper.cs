namespace MyApi.Services;

/// <summary>
/// Pure deterministic helpers for the post-registration onboarding flow:
/// Register -> Choose Category (`اختيار الفئة`) -> Choose Interests (`اختر اهتماماتك` / Skip) -> Complete.
/// </summary>
public static class OnboardingHelper
{
    public const int MinInterestsRequired = 3;

    public static string ResolveNextStep(long? selectedCategoryId, int interestsCount, bool interestsSkipped)
    {
        if (!selectedCategoryId.HasValue) return "choose_category";
        if (interestsSkipped || interestsCount >= MinInterestsRequired) return "complete";
        return "choose_interests";
    }

    public static bool IsCompleted(long? selectedCategoryId, int interestsCount, bool interestsSkipped)
        => ResolveNextStep(selectedCategoryId, interestsCount, interestsSkipped) == "complete";

    public static string FormatArabicBookCountLabel(int count) => count switch
    {
        <= 0 => "قريباً",
        1 => "كتاب واحد",
        2 => "كتابان",
        >= 3 and <= 10 => $"{count} كتب",
        _ => $"{count} كتاب"
    };
}
