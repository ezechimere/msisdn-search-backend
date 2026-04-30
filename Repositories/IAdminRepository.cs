using MsisdnSearchApi.Models;

namespace MsisdnSearchApi.Repositories;

public interface IAdminRepository
{
    // Admin user operations
    Task<AdminUser?> GetByUsernameAsync(string username);
    Task<AdminUser?> GetByEmailAsync(string email);
    Task<AdminUser?> GetByIdAsync(int id);
    Task<List<AdminUser>> GetAllAdminsAsync();
    Task<AdminUser> CreateAdminAsync(AdminUser admin);
    Task<bool> DeleteAdminAsync(int id);
    Task<bool> UsernameExistsAsync(string username);
    Task<bool> EmailExistsAsync(string email);

    // MSISDN records operations
    Task<(List<MsisdnRecord> Records, int TotalCount)> GetRecordsAsync(int page, int pageSize, string? searchTerm);
    Task<MsisdnRecord?> GetRecordByIdAsync(long id);
    Task<int> BulkInsertRecordsAsync(List<MsisdnRecord> records);
    Task<int> DeleteAllRecordsAsync();
    Task<int> DeleteRecordsByIdsAsync(List<long> ids);
    Task<bool> MsisdnExistsAsync(string msisdn);
    Task<long> GetTotalRecordsCountAsync();
    Task<Dictionary<string, int>> GetRecordsByStateAsync();
}