using Nest;
using MsisdnSearchApi.Models;

namespace MsisdnSearchApi.Services;

public class ElasticsearchService : IElasticsearchService
{
    private readonly IElasticClient _client;
    private readonly string _indexName;

    public ElasticsearchService(IConfiguration configuration)
    {
        var uri = configuration["Elasticsearch:Uri"] ?? "http://localhost:9200";
        _indexName = configuration["Elasticsearch:IndexName"] ?? "msisdn_records";

        var settings = new ConnectionSettings(new Uri(uri))
            .DefaultIndex(_indexName)
            .DefaultMappingFor<MsisdnRecord>(m => m
                .IndexName(_indexName)
                .IdProperty(p => p.Id)
            );

        _client = new ElasticClient(settings);
    }

    public async Task<bool> CreateIndexAsync()
    {
        var existsResponse = await _client.Indices.ExistsAsync(_indexName);
        if (existsResponse.Exists)
            return true;

        var createResponse = await _client.Indices.CreateAsync(_indexName, c => c
            .Map<MsisdnRecord>(m => m
                .AutoMap()
                .Properties(p => p
                    .Keyword(k => k.Name(n => n.Msisdn))
                    .Keyword(k => k.Name(n => n.State))
                    .Date(d => d.Name(n => n.CreatedAt))
                    .Date(d => d.Name(n => n.UpdatedAt))
                )
            )
        );

        return createResponse.IsValid;
    }

    public async Task<bool> IndexRecordAsync(MsisdnRecord record)
    {
        var response = await _client.IndexDocumentAsync(record);
        return response.IsValid;
    }

    public async Task<bool> IndexRecordsAsync(List<MsisdnRecord> records)
    {
        var bulkResponse = await _client.BulkAsync(b => b
            .Index(_indexName)
            .IndexMany(records)
        );

        return bulkResponse.IsValid;
    }

    public async Task<MsisdnRecord?> SearchByMsisdnAsync(string msisdn)
    {
        var searchResponse = await _client.SearchAsync<MsisdnRecord>(s => s
            .Query(q => q
                .Term(t => t
                    .Field(f => f.Msisdn)
                    .Value(msisdn)
                )
            )
            .Size(1)
        );

        return searchResponse.Documents.FirstOrDefault();
    }

    public async Task<bool> DeleteRecordAsync(long id)
    {
        var response = await _client.DeleteAsync<MsisdnRecord>(id);
        return response.IsValid;
    }

    public async Task<bool> UpdateRecordAsync(MsisdnRecord record)
    {
        var response = await _client.UpdateAsync<MsisdnRecord>(record.Id, u => u
            .Doc(record)
        );
        return response.IsValid;
    }

    public async Task<bool> DeleteIndexAsync()
    {
        var response = await _client.Indices.DeleteAsync(_indexName);
        return response.IsValid;
    }

    public async Task<long> GetDocumentCountAsync()
    {
        var countResponse = await _client.CountAsync<MsisdnRecord>();
        return countResponse.Count;
    }
}
