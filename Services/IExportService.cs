using MsisdnSearchApi.DTOs;

namespace MsisdnSearchApi.Services;

public interface IExportService
{
    Task<byte[]> ExportToCsv(List<SearchResponseDto> results);
    Task<byte[]> ExportToExcel(List<SearchResponseDto> results);
}