namespace MsisdnSearchApi.DTOs;

public class SearchResponseDto
{
    public string Msisdn { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public bool Found { get; set; }
    public DateTime? Timestamp { get; set; }
}

public class BulkUploadResultDto
{
    public int TotalRecords { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public List<string> Errors { get; set; } = new();
    public TimeSpan ProcessingTime { get; set; }
}

public class LoginRequestDto
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class LoginResponseDto
{
    public string Token { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}

public class MsisdnUploadDto
{
    public string Msisdn { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
}
