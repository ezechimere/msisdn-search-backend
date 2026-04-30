using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MsisdnSearchApi.DTOs;
using MsisdnSearchApi.Repositories;
using MsisdnSearchApi.Services;
using MsisdnSearchApi.Helpers;
using System.Diagnostics;

namespace MsisdnSearchApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[EnableRateLimiting("fixed")]
public class SearchController : ControllerBase
{
    private readonly IMsisdnRepository _repository;
    private readonly IElasticsearchService _elasticsearchService;
    private readonly ICacheService _cacheService;
    private readonly IFileParserService _fileParserService;
    private readonly IExportService _exportService;
    private readonly ILogger<SearchController> _logger;

    public SearchController(
        IMsisdnRepository repository,
        IElasticsearchService elasticsearchService,
        ICacheService cacheService,
        IFileParserService fileParserService,
        IExportService exportService,
        ILogger<SearchController> logger)
    {
        _repository = repository;
        _elasticsearchService = elasticsearchService;
        _cacheService = cacheService;
        _fileParserService = fileParserService;
        _exportService = exportService;
        _logger = logger;
    }

    /// <summary>
    /// Search for a single MSISDN
    /// </summary>
    [HttpGet("{msisdn}")]
    [ProducesResponseType(typeof(SearchResponseDto), 200)]
    //[ProducesResponseType(404)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<SearchResponseDto>> SearchSingle(string msisdn)
    {
        if (!MsisdnParser.IsValidMsisdn(msisdn))
        {
            return BadRequest(new { error = "Invalid MSISDN format. Must be 11 digits starting with 0." });
        }

        try
        {
            var cacheKey = $"msisdn:{msisdn}";
            var cachedResult = await _cacheService.GetAsync<SearchResponseDto>(cacheKey);

            if (cachedResult != null)
            {
                _logger.LogInformation("Cache hit for MSISDN: {Msisdn}", msisdn);
                return Ok(cachedResult);
            }

            var esResult = await _elasticsearchService.SearchByMsisdnAsync(msisdn);

            if (esResult != null)
            {
                var response = new SearchResponseDto
                {
                    Msisdn = esResult.Msisdn,
                    State = esResult.State,
                    Found = true,
                    Timestamp = DateTime.UtcNow
                };

                await _cacheService.SetAsync(cacheKey, response, TimeSpan.FromMinutes(5));
                return Ok(response);
            }

            var dbResult = await _repository.GetByMsisdnAsync(msisdn);

            if (dbResult != null)
            {
                var response = new SearchResponseDto
                {
                    Msisdn = dbResult.Msisdn,
                    State = dbResult.State,
                    Found = true,
                    Timestamp = DateTime.UtcNow
                };

                await _elasticsearchService.IndexRecordAsync(dbResult);
                await _cacheService.SetAsync(cacheKey, response, TimeSpan.FromMinutes(5));

                return Ok(response);
            }

            return Ok(new SearchResponseDto
            {
                Msisdn = msisdn,
                State = string.Empty,
                Found = false,
                Timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching for MSISDN: {Msisdn}", msisdn);
            return StatusCode(500, new { error = "Internal server error occurred." });
        }
    }

    /// <summary>
    /// Search for multiple MSISDNs (comma, space, or line-separated)
    /// </summary>
    [HttpPost("bulk")]
    [ProducesResponseType(typeof(BulkSearchResultDto), 200)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<BulkSearchResultDto>> SearchBulk([FromBody] BulkSearchRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.MsisdnText))
        {
            return BadRequest(new { error = "MSISDN text is required" });
        }

        var stopwatch = Stopwatch.StartNew();

        try
        {
            // Parse MSISDNs from text
            var msisdns = MsisdnParser.ParseMsisdnText(request.MsisdnText);

            // Validate all MSISDNs
            var (validMsisdns, invalidMsisdns) = MsisdnParser.ValidateMsisdns(msisdns);

            var results = new List<SearchResponseDto>();

            // Search for each valid MSISDN
            foreach (var msisdn in validMsisdns)
            {
                try
                {
                    // Check cache
                    var cacheKey = $"msisdn:{msisdn}";
                    var cached = await _cacheService.GetAsync<SearchResponseDto>(cacheKey);

                    if (cached != null)
                    {
                        results.Add(cached);
                        continue;
                    }

                    // Check Elasticsearch
                    var esResult = await _elasticsearchService.SearchByMsisdnAsync(msisdn);

                    if (esResult != null)
                    {
                        var response = new SearchResponseDto
                        {
                            Msisdn = esResult.Msisdn,
                            State = esResult.State,
                            Found = true,
                            Timestamp = DateTime.UtcNow
                        };

                        await _cacheService.SetAsync(cacheKey, response, TimeSpan.FromMinutes(5));
                        results.Add(response);
                        continue;
                    }

                    // Check database
                    var dbResult = await _repository.GetByMsisdnAsync(msisdn);

                    if (dbResult != null)
                    {
                        var response = new SearchResponseDto
                        {
                            Msisdn = dbResult.Msisdn,
                            State = dbResult.State,
                            Found = true,
                            Timestamp = DateTime.UtcNow
                        };

                        await _elasticsearchService.IndexRecordAsync(dbResult);
                        await _cacheService.SetAsync(cacheKey, response, TimeSpan.FromMinutes(5));
                        results.Add(response);
                    }
                    else
                    {
                        results.Add(new SearchResponseDto
                        {
                            Msisdn = msisdn,
                            State = string.Empty,
                            Found = false,
                            Timestamp = DateTime.UtcNow
                        });
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error searching MSISDN: {Msisdn}", msisdn);
                    results.Add(new SearchResponseDto
                    {
                        Msisdn = msisdn,
                        State = "Error",
                        Found = false,
                        Timestamp = DateTime.UtcNow
                    });
                }
            }

            stopwatch.Stop();

            return Ok(new BulkSearchResultDto
            {
                TotalSearched = validMsisdns.Count,
                FoundCount = results.Count(r => r.Found),
                NotFoundCount = results.Count(r => !r.Found),
                InvalidCount = invalidMsisdns.Count,
                Results = results,
                InvalidMsisdns = invalidMsisdns,
                ProcessingTime = stopwatch.Elapsed
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in bulk search");
            return StatusCode(500, new { error = "Internal server error occurred." });
        }
    }

    /// <summary>
    /// Search MSISDNs from uploaded file (.txt, .csv, .xlsx, .docx)
    /// </summary>
    [HttpPost("bulk-file")]
    [ProducesResponseType(typeof(BulkSearchResultDto), 200)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<BulkSearchResultDto>> SearchBulkFile(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { error = "No file uploaded" });
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var allowedExtensions = new[] { ".txt", ".csv", ".xlsx", ".docx" };

        if (!allowedExtensions.Contains(extension))
        {
            return BadRequest(new { error = $"File type {extension} not supported. Allowed: .txt, .csv, .xlsx, .docx" });
        }

        var stopwatch = Stopwatch.StartNew();

        try
        {
            List<string> msisdns;

            using (var stream = file.OpenReadStream())
            {
                msisdns = extension switch
                {
                    ".txt" => await _fileParserService.ParseTxtFileAsync(stream),
                    ".csv" => await _fileParserService.ParseCsvFileAsync(stream),
                    ".xlsx" => await _fileParserService.ParseExcelFileAsync(stream),
                    ".docx" => await _fileParserService.ParseDocxFileAsync(stream),
                    _ => new List<string>()
                };
            }

            if (!msisdns.Any())
            {
                return BadRequest(new { error = "No MSISDNs found in file" });
            }

            // Validate all MSISDNs
            var (validMsisdns, invalidMsisdns) = MsisdnParser.ValidateMsisdns(msisdns);

            var results = new List<SearchResponseDto>();

            // Search for each valid MSISDN
            foreach (var msisdn in validMsisdns)
            {
                try
                {
                    var cacheKey = $"msisdn:{msisdn}";
                    var cached = await _cacheService.GetAsync<SearchResponseDto>(cacheKey);

                    if (cached != null)
                    {
                        results.Add(cached);
                        continue;
                    }

                    var esResult = await _elasticsearchService.SearchByMsisdnAsync(msisdn);

                    if (esResult != null)
                    {
                        var response = new SearchResponseDto
                        {
                            Msisdn = esResult.Msisdn,
                            State = esResult.State,
                            Found = true,
                            Timestamp = DateTime.UtcNow
                        };

                        await _cacheService.SetAsync(cacheKey, response, TimeSpan.FromMinutes(5));
                        results.Add(response);
                        continue;
                    }

                    var dbResult = await _repository.GetByMsisdnAsync(msisdn);

                    if (dbResult != null)
                    {
                        var response = new SearchResponseDto
                        {
                            Msisdn = dbResult.Msisdn,
                            State = dbResult.State,
                            Found = true,
                            Timestamp = DateTime.UtcNow
                        };

                        await _elasticsearchService.IndexRecordAsync(dbResult);
                        await _cacheService.SetAsync(cacheKey, response, TimeSpan.FromMinutes(5));
                        results.Add(response);
                    }
                    else
                    {
                        results.Add(new SearchResponseDto
                        {
                            Msisdn = msisdn,
                            State = string.Empty,
                            Found = false,
                            Timestamp = DateTime.UtcNow
                        });
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error searching MSISDN: {Msisdn}", msisdn);
                    results.Add(new SearchResponseDto
                    {
                        Msisdn = msisdn,
                        State = "Error",
                        Found = false,
                        Timestamp = DateTime.UtcNow
                    });
                }
            }

            stopwatch.Stop();

            _logger.LogInformation("Bulk file search completed. File: {FileName}, Total: {Total}, Found: {Found}",
                file.FileName, validMsisdns.Count, results.Count(r => r.Found));

            return Ok(new BulkSearchResultDto
            {
                TotalSearched = validMsisdns.Count,
                FoundCount = results.Count(r => r.Found),
                NotFoundCount = results.Count(r => !r.Found),
                InvalidCount = invalidMsisdns.Count,
                Results = results,
                InvalidMsisdns = invalidMsisdns,
                ProcessingTime = stopwatch.Elapsed
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in bulk file search");
            return StatusCode(500, new { error = "Internal server error occurred." });
        }
    }

    /// <summary>
    /// Export search results to CSV
    /// </summary>
    [HttpPost("export/csv")]
    [ProducesResponseType(typeof(FileContentResult), 200)]
    public async Task<IActionResult> ExportCsv([FromBody] List<SearchResponseDto> results)
    {
        if (results == null || !results.Any())
        {
            return BadRequest(new { error = "No results to export" });
        }

        try
        {
            var fileBytes = await _exportService.ExportToCsv(results);
            var fileName = $"msisdn_search_results_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv";

            return File(fileBytes, "text/csv", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting to CSV");
            return StatusCode(500, new { error = "Error exporting results" });
        }
    }

    /// <summary>
    /// Export search results to Excel
    /// </summary>
    [HttpPost("export/excel")]
    [ProducesResponseType(typeof(FileContentResult), 200)]
    public async Task<IActionResult> ExportExcel([FromBody] List<SearchResponseDto> results)
    {
        if (results == null || !results.Any())
        {
            return BadRequest(new { error = "No results to export" });
        }

        try
        {
            var fileBytes = await _exportService.ExportToExcel(results);
            var fileName = $"msisdn_search_results_{DateTime.UtcNow:yyyyMMdd_HHmmss}.xlsx";

            return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting to Excel");
            return StatusCode(500, new { error = "Error exporting results" });
        }
    }
}