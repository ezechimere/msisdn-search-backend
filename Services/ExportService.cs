using CsvHelper;
using CsvHelper.Configuration;
using MsisdnSearchApi.DTOs;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.Globalization;
using System.Text;

namespace MsisdnSearchApi.Services
{
    public class ExportService : IExportService
    {
        public ExportService()
        {
        }

        public async Task<byte[]> ExportToCsv(List<SearchResponseDto> results)
        {
            try
            {
                using var memoryStream = new MemoryStream();
                using var writer = new StreamWriter(memoryStream, Encoding.UTF8);

                var config = new CsvConfiguration(CultureInfo.InvariantCulture)
                {
                    HasHeaderRecord = true,
                };

                using var csv = new CsvWriter(writer, config);

                // Write headers
                csv.WriteField("MSISDN");
                csv.WriteField("State");
                csv.WriteField("Status");
                csv.WriteField("Timestamp");
                await csv.NextRecordAsync();

                // Write data
                foreach (var result in results)
                {
                    csv.WriteField(result.Msisdn);
                    csv.WriteField(result.Found ? result.State : "-");
                    csv.WriteField(result.Found ? "Found" : "Not Found");

                    // ✅ FIXED: Use string interpolation
                    csv.WriteField($"{result.Timestamp:yyyy-MM-dd HH:mm:ss}");

                    await csv.NextRecordAsync();
                }

                await writer.FlushAsync();
                return memoryStream.ToArray();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to export to CSV", ex);
            }
        }

        public async Task<byte[]> ExportToExcel(List<SearchResponseDto> results)
        {
            try
            {
                using var package = new ExcelPackage();
                var worksheet = package.Workbook.Worksheets.Add("Search Results");

                // Headers (Row 1)
                worksheet.Cells[1, 1].Value = "MSISDN";
                worksheet.Cells[1, 2].Value = "State";
                worksheet.Cells[1, 3].Value = "Status";
                worksheet.Cells[1, 4].Value = "Timestamp";

                // Header formatting
                using (var range = worksheet.Cells[1, 1, 1, 4])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(0, 112, 192));
                    range.Style.Font.Color.SetColor(System.Drawing.Color.White);
                    range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    range.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                }

                // Data rows (starting from row 2)
                for (int i = 0; i < results.Count; i++)
                {
                    var row = i + 2;
                    var result = results[i];

                    worksheet.Cells[row, 1].Value = result.Msisdn;
                    worksheet.Cells[row, 2].Value = result.Found ? result.State : "-";
                    worksheet.Cells[row, 3].Value = result.Found ? "Found" : "Not Found";

                    // ✅ FIXED: Assign DateTime directly
                    worksheet.Cells[row, 4].Value = result.Timestamp;
                    worksheet.Cells[row, 4].Style.Numberformat.Format = "yyyy-mm-dd hh:mm:ss";

                    // Color-code status column
                    var statusCell = worksheet.Cells[row, 3];
                    statusCell.Style.Fill.PatternType = ExcelFillStyle.Solid;

                    if (result.Found)
                    {
                        statusCell.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGreen);
                        statusCell.Style.Font.Color.SetColor(System.Drawing.Color.DarkGreen);
                    }
                    else
                    {
                        statusCell.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightCoral);
                        statusCell.Style.Font.Color.SetColor(System.Drawing.Color.DarkRed);
                    }

                    statusCell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                }

                // Auto-fit columns
                worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();

                // Add borders to all cells
                var dataRange = worksheet.Cells[1, 1, results.Count + 1, 4];
                dataRange.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                dataRange.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                dataRange.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                dataRange.Style.Border.Right.Style = ExcelBorderStyle.Thin;

                // Summary section (3 rows below data)
                int summaryRow = results.Count + 4;

                worksheet.Cells[summaryRow, 1].Value = "Summary";
                worksheet.Cells[summaryRow, 1].Style.Font.Bold = true;
                worksheet.Cells[summaryRow, 1].Style.Font.Size = 12;

                worksheet.Cells[summaryRow + 1, 1].Value = "Total Searched:";
                worksheet.Cells[summaryRow + 1, 2].Value = results.Count;
                worksheet.Cells[summaryRow + 1, 2].Style.Font.Bold = true;

                worksheet.Cells[summaryRow + 2, 1].Value = "Found:";
                worksheet.Cells[summaryRow + 2, 2].Value = results.Count(r => r.Found);
                worksheet.Cells[summaryRow + 2, 2].Style.Font.Bold = true;
                worksheet.Cells[summaryRow + 2, 2].Style.Font.Color.SetColor(System.Drawing.Color.Green);

                worksheet.Cells[summaryRow + 3, 1].Value = "Not Found:";
                worksheet.Cells[summaryRow + 3, 2].Value = results.Count(r => !r.Found);
                worksheet.Cells[summaryRow + 3, 2].Style.Font.Bold = true;
                worksheet.Cells[summaryRow + 3, 2].Style.Font.Color.SetColor(System.Drawing.Color.Red);

                return await Task.FromResult(package.GetAsByteArray());
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to export to Excel", ex);
            }
        }
    }
}