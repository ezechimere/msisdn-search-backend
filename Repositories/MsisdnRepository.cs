using Microsoft.EntityFrameworkCore;
using MsisdnSearchApi.Data;
using MsisdnSearchApi.Models;

namespace MsisdnSearchApi.Repositories;

public class MsisdnRepository : IMsisdnRepository
{
    private readonly ApplicationDbContext _context;

    public MsisdnRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<MsisdnRecord?> GetByMsisdnAsync(string msisdn)
    {
        return await _context.MsisdnRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Msisdn == msisdn);
    }

    public async Task<List<MsisdnRecord>> GetAllAsync(int skip, int take)
    {
        return await _context.MsisdnRecords
            .AsNoTracking()
            .OrderBy(m => m.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync();
    }

    public async Task<MsisdnRecord> AddAsync(MsisdnRecord record)
    {
        _context.MsisdnRecords.Add(record);
        await _context.SaveChangesAsync();
        return record;
    }

    public async Task<List<MsisdnRecord>> AddRangeAsync(List<MsisdnRecord> records)
    {
        _context.MsisdnRecords.AddRange(records);
        await _context.SaveChangesAsync();
        return records;
    }

    public async Task<MsisdnRecord?> UpdateAsync(MsisdnRecord record)
    {
        var existing = await _context.MsisdnRecords
            .FindAsync(record.Id);

        if (existing == null)
            return null;

        existing.State = record.State;
        existing.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task<bool> DeleteAsync(long id)
    {
        var record = await _context.MsisdnRecords.FindAsync(id);
        if (record == null)
            return false;

        _context.MsisdnRecords.Remove(record);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ExistsAsync(string msisdn)
    {
        return await _context.MsisdnRecords
            .AnyAsync(m => m.Msisdn == msisdn);
    }

    public async Task<long> GetTotalCountAsync()
    {
        return await _context.MsisdnRecords.LongCountAsync();
    }

    public async Task<List<MsisdnRecord>> SearchByStateAsync(string state)
    {
        return await _context.MsisdnRecords
            .AsNoTracking()
            .Where(m => m.State.ToLower() == state.ToLower())
            .ToListAsync();
    }
}
