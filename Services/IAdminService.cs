using MsisdnSearchApi.DTOs;
using MsisdnSearchApi.Models;

namespace MsisdnSearchApi.Services;

public interface IAdminService
{
    // Authentication
    Task<AdminLoginResponseDto?> LoginAsync(AdminLoginRequestDto request);
    Task<string> GenerateJwtToken(AdminUser admin);

    // Admin user management
    Task<AdminUserDto> CreateAdminAsync(CreateAdminRequestDto request);
    Task<List<AdminUserDto>> GetAllAdminsAsync();
    Task<bool> DeleteAdminAsync(int id);

    // MSISDN records management
    Task<PaginatedResponseDto<MsisdnRecordDto>> GetRecordsAsync(int page, int pageSize, string? searchTerm);
    Task<BulkUploadResponseDto> BulkUploadAsync(IFormFile file, string uploadMode);
    Task<DeleteResponseDto> DeleteAllRecordsAsync();
    Task<DeleteResponseDto> DeleteRecordsAsync(List<long> recordIds);
    Task<AdminStatisticsDto> GetStatisticsAsync();
}