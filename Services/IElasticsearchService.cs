using MsisdnSearchApi.Models;

namespace MsisdnSearchApi.Services;

public interface IElasticsearchService
{
    Task<bool> IndexRecordAsync(MsisdnRecord record);
    Task<bool> IndexRecordsAsync(List<MsisdnRecord> records);
    Task<MsisdnRecord?> SearchByMsisdnAsync(string msisdn);
    Task<bool> DeleteRecordAsync(long id);
    Task<bool> UpdateRecordAsync(MsisdnRecord record);
    Task<bool> CreateIndexAsync();
    Task<bool> DeleteIndexAsync();
    Task<long> GetDocumentCountAsync();
}
