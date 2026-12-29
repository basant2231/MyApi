namespace MyApi.Models.DTOs;

public class ActiveSessionResponse
{
    public long Id { get; set; }
    public string? CreatedByIp { get; set; }
    public string? UserAgent { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
}

public class SetNrpCodeRequest
{
    public string NationalNrpCode { get; set; } = string.Empty;
}

public class MaskedNrpCodeResponse
{
    public bool IsSet { get; set; }
    public string? MaskedCode { get; set; }
}

public class CounterDiscrepancyRow
{
    public string CounterName { get; set; } = string.Empty;
    public long DriftedRows { get; set; }
}

public class MfaLoginVerifyRequest
{
    public long ChallengeId { get; set; }
    public string ChallengeToken { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
}

public class AcceptTermsRequest
{
    public string TermsVersion { get; set; } = string.Empty;
}

public class RevokedSessionsResponse
{
    public int RevokedSessions { get; set; }
}

public class ForgotPasswordAcceptedResponse
{
    public string Message { get; set; } = string.Empty;
    public string? DevOtp { get; set; }
}
