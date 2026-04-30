using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Wordprocessing;
using MsisdnSearchApi.Helpers;
using MsisdnSearchApi.Models;

namespace MsisdnSearchApi.Services;

public class AdminFileParserService : IAdminFileParserService
{
    private readonly ILogger<AdminFileParserService> _logger;

    public AdminFileParserService(ILogger<AdminFileParserService> logger)
    {
        _logger = logger;
    }

    public async Task<List<MsisdnRecord>> ParseTxtFileAsync(Stream stream)
    {
        var records = new List<MsisdnRecord>();

        using var reader = new StreamReader(stream);
        while (!reader.EndOfStream)
        {
            var line = await reader.ReadLineAsync();
            if (string.IsNullOrWhiteSpace(line)) continue;

            if (line.Contains(','))
            {
                var parts = line.Split(',');
                var msisdn = parts[0].Trim();
                var state = parts.Length > 1 ? parts[1].Trim() : "Unknown";

                if (MsisdnParser.IsValidMsisdn(msisdn))
                {
                    records.Add(new MsisdnRecord
                    {
                        Msisdn = msisdn,
                        State = string.IsNullOrWhiteSpace(state) ? "Unknown" : state,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });
                }
            }
            else
            {
                var msisdn = line.Trim();
                if (MsisdnParser.IsValidMsisdn(msisdn))
                {
                    records.Add(new MsisdnRecord
                    {
                        Msisdn = msisdn,
                        State = "Unknown",
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });
                }
            }
        }

        return records;
    }

    public async Task<List<MsisdnRecord>> ParseCsvFileAsync(Stream stream)
    {
        var records = new List<MsisdnRecord>();
        using var reader = new StreamReader(stream);

        var firstLine = await reader.ReadLineAsync();
        if (string.IsNullOrWhiteSpace(firstLine))
            return records;

        var isHeader = firstLine.ToLower().Contains("msisdn") || firstLine.ToLower().Contains("state");

        if (!isHeader)
        {
            ProcessCsvLine(firstLine, records);
        }

        while (!reader.EndOfStream)
        {
            var line = await reader.ReadLineAsync();
            if (string.IsNullOrWhiteSpace(line)) continue;

            ProcessCsvLine(line, records);
        }

        return records;
    }

    public async Task<List<MsisdnRecord>> ParseExcelFileAsync(Stream stream)
    {
        var records = new List<MsisdnRecord>();

        try
        {
            using var document = SpreadsheetDocument.Open(stream, false);
            var workbookPart = document.WorkbookPart;
            if (workbookPart == null)
                return records;

            var worksheetPart = workbookPart.WorksheetParts.FirstOrDefault();
            if (worksheetPart == null)
                return records;

            var sheetData = worksheetPart.Worksheet.Elements<SheetData>().FirstOrDefault();
            if (sheetData == null)
                return records;

            var rows = sheetData.Elements<Row>().ToList();
            if (!rows.Any())
                return records;

            var firstRow = rows.First();
            var firstRowCells = firstRow.Elements<Cell>().ToList();
            var firstCellValue = GetCellValue(workbookPart, firstRowCells.FirstOrDefault());

            var isHeader = firstCellValue?.ToLower().Contains("msisdn") == true ||
                          firstCellValue?.ToLower().Contains("state") == true;

            var startIndex = isHeader ? 1 : 0;

            for (int i = startIndex; i < rows.Count; i++)
            {
                var row = rows[i];
                var cells = row.Elements<Cell>().ToList();

                if (!cells.Any()) continue;

                var msisdn = GetCellValue(workbookPart, cells[0])?.Trim();
                var state = cells.Count > 1 ? GetCellValue(workbookPart, cells[1])?.Trim() : "Unknown";

                if (!string.IsNullOrWhiteSpace(msisdn) && MsisdnParser.IsValidMsisdn(msisdn))
                {
                    records.Add(new MsisdnRecord
                    {
                        Msisdn = msisdn,
                        State = string.IsNullOrWhiteSpace(state) ? "Unknown" : state,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing Excel file");
            throw;
        }

        return records;
    }

    public async Task<List<MsisdnRecord>> ParseDocxFileAsync(Stream stream)
    {
        var records = new List<MsisdnRecord>();

        try
        {
            using var document = WordprocessingDocument.Open(stream, false);
            var body = document.MainDocumentPart?.Document?.Body;
            if (body == null)
                return records;

            var text = body.InnerText;
            var lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                if (line.Contains(','))
                {
                    var parts = line.Split(',');
                    var msisdn = parts[0].Trim();
                    var state = parts.Length > 1 ? parts[1].Trim() : "Unknown";

                    if (MsisdnParser.IsValidMsisdn(msisdn))
                    {
                        records.Add(new MsisdnRecord
                        {
                            Msisdn = msisdn,
                            State = string.IsNullOrWhiteSpace(state) ? "Unknown" : state,
                            CreatedAt = DateTime.UtcNow,
                            UpdatedAt = DateTime.UtcNow
                        });
                    }
                }
                else
                {
                    var msisdn = line.Trim();
                    if (MsisdnParser.IsValidMsisdn(msisdn))
                    {
                        records.Add(new MsisdnRecord
                        {
                            Msisdn = msisdn,
                            State = "Unknown",
                            CreatedAt = DateTime.UtcNow,
                            UpdatedAt = DateTime.UtcNow
                        });
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing DOCX file");
            throw;
        }

        return records;
    }

    private void ProcessCsvLine(string line, List<MsisdnRecord> records)
    {
        var parts = line.Split(',');
        if (parts.Length == 0) return;

        var msisdn = parts[0].Trim();
        var state = parts.Length > 1 ? parts[1].Trim() : "Unknown";

        if (MsisdnParser.IsValidMsisdn(msisdn))
        {
            records.Add(new MsisdnRecord
            {
                Msisdn = msisdn,
                State = string.IsNullOrWhiteSpace(state) ? "Unknown" : state,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
        }
    }

    private string? GetCellValue(WorkbookPart workbookPart, Cell? cell)
    {
        if (cell == null) return null;

        var value = cell.CellValue?.Text;
        if (string.IsNullOrWhiteSpace(value)) return null;

        if (cell.DataType?.Value == CellValues.SharedString)
        {
            var stringTable = workbookPart.SharedStringTablePart?.SharedStringTable;
            if (stringTable != null)
            {
                return stringTable.ElementAt(int.Parse(value)).InnerText;
            }
        }

        return value;
    }
}