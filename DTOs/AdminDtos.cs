using System.ComponentModel.DataAnnotations;

namespace MsisdnSearchApi.DTOs;

// Admin Login Request
public class AdminLoginRequestDto
{
    [Required]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

// Admin Login Response
public class AdminLoginResponseDto
{
    public string Token { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}

// Admin User Response
public class AdminUserDto
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

// Create Admin Request
public class CreateAdminRequestDto
{
    [Required]
    [MinLength(3)]
    [MaxLength(50)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MinLength(6)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = "Admin";
}

// MSISDN Record DTO for Admin
public class MsisdnRecordDto
{
    public long Id { get; set; }
    public string Msisdn { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

// Paginated Response
public class PaginatedResponseDto<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}

// Bulk Upload Request
public class BulkUploadRequestDto
{
    public IFormFile File { get; set; } = null!;

    [Required]
    public string UploadMode { get; set; } = "append"; // "append" or "replace"
}

// Bulk Upload Response
public class BulkUploadResponseDto
{
    public int TotalRecords { get; set; }
    public int SuccessCount { get; set; }
    public int FailedCount { get; set; }
    public int DuplicateCount { get; set; }
    public List<string> Errors { get; set; } = new();
    public TimeSpan ProcessingTime { get; set; }
}

// Delete Records Request
public class DeleteRecordsRequestDto
{
    public List<long> RecordIds { get; set; } = new();
}

// Delete Response
public class DeleteResponseDto
{
    public int DeletedCount { get; set; }
    public string Message { get; set; } = string.Empty;
}

// Statistics DTO
public class AdminStatisticsDto
{
    public long TotalRecords { get; set; }
    public int TotalStates { get; set; }
    public Dictionary<string, int> RecordsByState { get; set; } = new();
    public DateTime LastUpdated { get; set; }
}