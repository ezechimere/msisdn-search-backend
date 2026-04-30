using MsisdnSearchApi.Models;

namespace MsisdnSearchApi.Repositories;

public interface IMsisdnRepository
{
    Task<MsisdnRecord?> GetByMsisdnAsync(string msisdn);
    Task<List<MsisdnRecord>> GetAllAsync(int skip, int take);
    Task<MsisdnRecord> AddAsync(MsisdnRecord record);
    Task<List<MsisdnRecord>> AddRangeAsync(List<MsisdnRecord> records);
    Task<MsisdnRecord?> UpdateAsync(MsisdnRecord record);
    Task<bool> DeleteAsync(long id);
    Task<bool> ExistsAsync(string msisdn);
    Task<long> GetTotalCountAsync();
    Task<List<MsisdnRecord>> SearchByStateAsync(string state);
}
