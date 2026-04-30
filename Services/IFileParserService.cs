namespace MsisdnSearchApi.Services;

public interface IFileParserService
{
    Task<List<string>> ParseTxtFileAsync(Stream stream);
    Task<List<string>> ParseCsvFileAsync(Stream stream);
    Task<List<string>> ParseExcelFileAsync(Stream stream);
    Task<List<string>> ParseDocxFileAsync(Stream stream);
}