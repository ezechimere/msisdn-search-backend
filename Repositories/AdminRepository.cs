using Microsoft.EntityFrameworkCore;
using MsisdnSearchApi.Data;
using MsisdnSearchApi.Models;

namespace MsisdnSearchApi.Repositories;

public class AdminRepository : IAdminRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AdminRepository> _logger;

    public AdminRepository(ApplicationDbContext context, ILogger<AdminRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    #region Admin User Operations

    public async Task<AdminUser?> GetByUsernameAsync(string username)
    {
        return await _context.AdminUsers
            .FirstOrDefaultAsync(a => a.Username == username && a.IsActive);
    }

    public async Task<AdminUser?> GetByEmailAsync(string email)
    {
        return await _context.AdminUsers
            .FirstOrDefaultAsync(a => a.Email == email && a.IsActive);
    }

    public async Task<AdminUser?> GetByIdAsync(int id)
    {
        return await _context.AdminUsers
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<List<AdminUser>> GetAllAdminsAsync()
    {
        return await _context.AdminUsers
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    public async Task<AdminUser> CreateAdminAsync(AdminUser admin)
    {
        _context.AdminUsers.Add(admin);
        await _context.SaveChangesAsync();
        return admin;
    }

    public async Task<bool> DeleteAdminAsync(int id)
    {
        var admin = await _context.AdminUsers.FindAsync(id);
        if (admin == null)
            return false;

        _context.AdminUsers.Remove(admin);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UsernameExistsAsync(string username)
    {
        return await _context.AdminUsers
            .AnyAsync(a => a.Username == username);
    }

    public async Task<bool> EmailExistsAsync(string email)
    {
        return await _context.AdminUsers
            .AnyAsync(a => a.Email == email);
    }

    #endregion

    #region MSISDN Records Operations

    public async Task<(List<MsisdnRecord> Records, int TotalCount)> GetRecordsAsync(
        int page,
        int pageSize,
        string? searchTerm)
    {
        var query = _context.MsisdnRecords.AsQueryable();

        // Apply search filter if provided
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(m =>
                m.Msisdn.Contains(searchTerm) ||
                m.State.Contains(searchTerm));
        }

        var totalCount = await query.CountAsync();

        var records = await query
            .OrderByDescending(m => m.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (records, totalCount);
    }

    public async Task<MsisdnRecord?> GetRecordByIdAsync(long id)
    {
        return await _context.MsisdnRecords.FindAsync(id);
    }

    public async Task<int> BulkInsertRecordsAsync(List<MsisdnRecord> records)
    {
        try
        {
            // Get existing MSISDNs to avoid duplicates
            var msisdns = records.Select(r => r.Msisdn).ToList();
            var existingMsisdns = await _context.MsisdnRecords
                .Where(m => msisdns.Contains(m.Msisdn))
                .Select(m => m.Msisdn)
                .ToHashSetAsync();

            // Filter out duplicates
            var newRecords = records
                .Where(r => !existingMsisdns.Contains(r.Msisdn))
                .ToList();

            if (newRecords.Any())
            {
                await _context.MsisdnRecords.AddRangeAsync(newRecords);
                await _context.SaveChangesAsync();
            }

            return newRecords.Count;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in bulk insert");
            throw;
        }
    }

    public async Task<int> DeleteAllRecordsAsync()
    {
        var count = await _context.MsisdnRecords.CountAsync();

        // Use raw SQL for better performance on large datasets
        await _context.Database.ExecuteSqlRawAsync("TRUNCATE TABLE msisdn_records RESTART IDENTITY CASCADE");

        return count;
    }

    public async Task<int> DeleteRecordsByIdsAsync(List<long> ids)
    {
        var records = await _context.MsisdnRecords
            .Where(m => ids.Contains(m.Id))
            .ToListAsync();

        _context.MsisdnRecords.RemoveRange(records);
        await _context.SaveChangesAsync();

        return records.Count;
    }

    public async Task<bool> MsisdnExistsAsync(string msisdn)
    {
        return await _context.MsisdnRecords
            .AnyAsync(m => m.Msisdn == msisdn);
    }

    public async Task<long> GetTotalRecordsCountAsync()
    {
        return await _context.MsisdnRecords.CountAsync();
    }

    public async Task<Dictionary<string, int>> GetRecordsByStateAsync()
    {
        return await _context.MsisdnRecords
            .GroupBy(m => m.State)
            .Select(g => new { State = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.State, x => x.Count);
    }

    #endregion
}