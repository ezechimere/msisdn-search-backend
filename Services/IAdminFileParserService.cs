using MsisdnSearchApi.Models;

namespace MsisdnSearchApi.Services;

public interface IAdminFileParserService
{
    Task<List<MsisdnRecord>> ParseTxtFileAsync(Stream stream);
    Task<List<MsisdnRecord>> ParseCsvFileAsync(Stream stream);
    Task<List<MsisdnRecord>> ParseExcelFileAsync(Stream stream);
    Task<List<MsisdnRecord>> ParseDocxFileAsync(Stream stream);
}