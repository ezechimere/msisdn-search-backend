using CsvHelper;
using CsvHelper.Configuration;
using DocumentFormat.OpenXml.Packaging;
using OfficeOpenXml;
using System.Globalization;

namespace MsisdnSearchApi.Services
{
    public class FileParserService : IFileParserService
    {
        private readonly ILogger<FileParserService> _logger;

        public FileParserService(ILogger<FileParserService> logger)
        {
            _logger = logger;
        }

        public async Task<List<string>> ParseTxtFileAsync(Stream fileStream)
        {
            try
            {
                using var reader = new StreamReader(fileStream);
                var content = await reader.ReadToEndAsync();

                var msisdns = content
                    .Split(new[] { '\r', '\n', ',', ';', '\t', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(m => m.Trim())
                    .Where(m => !string.IsNullOrWhiteSpace(m))
                    .Distinct()
                    .ToList();

                _logger.LogInformation($"Parsed {msisdns.Count} MSISDNs from TXT file");
                return msisdns;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing TXT file");
                throw new InvalidOperationException("Failed to parse TXT file", ex);
            }
        }

        public async Task<List<string>> ParseCsvFileAsync(Stream fileStream)
        {
            try
            {
                using var reader = new StreamReader(fileStream);
                var config = new CsvConfiguration(CultureInfo.InvariantCulture)
                {
                    HasHeaderRecord = true,
                    MissingFieldFound = null,
                    BadDataFound = null,
                    HeaderValidated = null
                };

                using var csv = new CsvReader(reader, config);

                // Read header
                await csv.ReadAsync();
                csv.ReadHeader();

                var headers = csv.HeaderRecord ?? Array.Empty<string>();

                // Find MSISDN column (case-insensitive)
                var msisdnColumn = headers
                    .Select((h, i) => new { Header = h, Index = i })
                    .FirstOrDefault(x =>
                        x.Header.Equals("MSISDN", StringComparison.OrdinalIgnoreCase) ||
                        x.Header.Equals("Phone", StringComparison.OrdinalIgnoreCase) ||
                        x.Header.Equals("PhoneNumber", StringComparison.OrdinalIgnoreCase) ||
                        x.Header.Equals("Mobile", StringComparison.OrdinalIgnoreCase));

                var columnIndex = msisdnColumn?.Index ?? 0;

                var msisdns = new List<string>();

                while (await csv.ReadAsync())
                {
                    var value = csv.GetField(columnIndex)?.Trim();
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        msisdns.Add(value);
                    }
                }

                var distinctMsisdns = msisdns.Distinct().ToList();
                _logger.LogInformation($"Parsed {distinctMsisdns.Count} MSISDNs from CSV file");
                return distinctMsisdns;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing CSV file");
                throw new InvalidOperationException("Failed to parse CSV file", ex);
            }
        }

        public async Task<List<string>> ParseExcelFileAsync(Stream fileStream)
        {
            try
            {
                using var package = new ExcelPackage(fileStream);

                if (package.Workbook.Worksheets.Count == 0)
                {
                    throw new InvalidOperationException("Excel file contains no worksheets");
                }

                var worksheet = package.Workbook.Worksheets[0];

                if (worksheet.Dimension == null)
                {
                    throw new InvalidOperationException("Excel worksheet is empty");
                }

                var msisdns = new List<string>();

                int msisdnColumn = 1;

                for (int col = 1; col <= worksheet.Dimension.End.Column; col++)
                {
                    var headerValue = worksheet.Cells[1, col].Value?.ToString()?.Trim() ?? "";

                    if (headerValue.Equals("MSISDN", StringComparison.OrdinalIgnoreCase) ||
                        headerValue.Equals("Phone", StringComparison.OrdinalIgnoreCase) ||
                        headerValue.Equals("PhoneNumber", StringComparison.OrdinalIgnoreCase) ||
                        headerValue.Equals("Mobile", StringComparison.OrdinalIgnoreCase))
                    {
                        msisdnColumn = col;
                        break;
                    }
                }

                for (int row = 2; row <= worksheet.Dimension.End.Row; row++)
                {
                    var cellValue = worksheet.Cells[row, msisdnColumn].Value?.ToString()?.Trim();

                    if (!string.IsNullOrWhiteSpace(cellValue))
                    {
                        msisdns.Add(cellValue);
                    }
                }

                var distinctMsisdns = msisdns.Distinct().ToList();
                _logger.LogInformation($"Parsed {distinctMsisdns.Count} MSISDNs from Excel file");

                return await Task.FromResult(distinctMsisdns);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing Excel file");
                throw new InvalidOperationException("Failed to parse Excel file", ex);
            }
        }

        public async Task<List<string>> ParseDocxFileAsync(Stream fileStream)
        {
            try
            {
                using var doc = WordprocessingDocument.Open(fileStream, false);

                if (doc.MainDocumentPart == null)
                {
                    throw new InvalidOperationException("Invalid Word document");
                }

                var body = doc.MainDocumentPart!.Document!.Body;

                if (body == null)
                {
                    _logger.LogWarning("Word document has no body content");
                    return new List<string>();
                }

                // ✅ FIXED: Use null-forgiving operator
                var text = body.InnerText;
                //var text = body!.InnerText;

                var msisdns = text
                    .Split(new[] { '\r', '\n', ',', ';', '\t', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(m => m.Trim())
                    .Where(m => !string.IsNullOrWhiteSpace(m))
                    .Distinct()
                    .ToList();

                _logger.LogInformation($"Parsed {msisdns.Count} MSISDNs from DOCX file");
                return await Task.FromResult(msisdns);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing DOCX file");
                throw new InvalidOperationException("Failed to parse DOCX file", ex);
            }
        }
    }
}