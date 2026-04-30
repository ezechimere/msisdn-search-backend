using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using MsisdnSearchApi.DTOs;
using MsisdnSearchApi.Models;
using MsisdnSearchApi.Repositories;

namespace MsisdnSearchApi.Services;

public class AdminService : IAdminService
{
    private readonly IAdminRepository _adminRepository;
    private readonly IAdminFileParserService _fileParserService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AdminService> _logger;

    public AdminService(
        IAdminRepository adminRepository,
        IAdminFileParserService fileParserService,
        IConfiguration configuration,
        ILogger<AdminService> logger)
    {
        _adminRepository = adminRepository;
        _fileParserService = fileParserService;
        _configuration = configuration;
        _logger = logger;
    }

    #region Authentication

    public async Task<AdminLoginResponseDto?> LoginAsync(AdminLoginRequestDto request)
    {
        var admin = await _adminRepository.GetByUsernameAsync(request.Username);

        if (admin == null)
        {
            _logger.LogWarning("Login attempt with invalid username: {Username}", request.Username);
            return null;
        }

        if (!BCrypt.Net.BCrypt.Verify(request.Password, admin.PasswordHash))
        {
            _logger.LogWarning("Login attempt with invalid password for user: {Username}", request.Username);
            return null;
        }

        var token = await GenerateJwtToken(admin);

        return new AdminLoginResponseDto
        {
            Token = token,
            Username = admin.Username,
            Email = admin.Email,
            Role = admin.Role
        };
    }

    public async Task<string> GenerateJwtToken(AdminUser admin)
    {
        var jwtKey = _configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT Key not configured");
        var jwtIssuer = _configuration["Jwt:Issuer"] ?? "MsisdnSearchApi";
        var jwtAudience = _configuration["Jwt:Audience"] ?? "MsisdnSearchApi";

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, admin.Username),
            new Claim(JwtRegisteredClaimNames.Email, admin.Email),
            new Claim(ClaimTypes.Role, admin.Role),
            new Claim("userId", admin.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: jwtIssuer,
            audience: jwtAudience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: credentials
        );

        return await Task.FromResult(new JwtSecurityTokenHandler().WriteToken(token));
    }

    #endregion

    #region Admin User Management

    public async Task<AdminUserDto> CreateAdminAsync(CreateAdminRequestDto request)
    {
        if (await _adminRepository.UsernameExistsAsync(request.Username))
        {
            throw new InvalidOperationException("Username already exists");
        }

        if (await _adminRepository.EmailExistsAsync(request.Email))
        {
            throw new InvalidOperationException("Email already exists");
        }

        var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

        var admin = new AdminUser
        {
            Username = request.Username,
            Email = request.Email,
            PasswordHash = passwordHash,
            Role = request.Role,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var createdAdmin = await _adminRepository.CreateAdminAsync(admin);

        return new AdminUserDto
        {
            Id = createdAdmin.Id,
            Username = createdAdmin.Username,
            Email = createdAdmin.Email,
            Role = createdAdmin.Role,
            IsActive = createdAdmin.IsActive,
            CreatedAt = createdAdmin.CreatedAt
        };
    }

    public async Task<List<AdminUserDto>> GetAllAdminsAsync()
    {
        var admins = await _adminRepository.GetAllAdminsAsync();

        return admins.Select(a => new AdminUserDto
        {
            Id = a.Id,
            Username = a.Username,
            Email = a.Email,
            Role = a.Role,
            IsActive = a.IsActive,
            CreatedAt = a.CreatedAt
        }).ToList();
    }

    public async Task<bool> DeleteAdminAsync(int id)
    {
        return await _adminRepository.DeleteAdminAsync(id);
    }

    #endregion

    #region MSISDN Records Management

    public async Task<PaginatedResponseDto<MsisdnRecordDto>> GetRecordsAsync(
        int page,
        int pageSize,
        string? searchTerm)
    {
        var (records, totalCount) = await _adminRepository.GetRecordsAsync(page, pageSize, searchTerm);

        var items = records.Select(r => new MsisdnRecordDto
        {
            Id = r.Id,
            Msisdn = r.Msisdn,
            State = r.State,
            CreatedAt = r.CreatedAt,
            UpdatedAt = r.UpdatedAt
        }).ToList();

        return new PaginatedResponseDto<MsisdnRecordDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
            TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
        };
    }

    public async Task<BulkUploadResponseDto> BulkUploadAsync(IFormFile file, string uploadMode)
    {
        var stopwatch = Stopwatch.StartNew();
        var errors = new List<string>();
        var successCount = 0;
        var failedCount = 0;
        var duplicateCount = 0;

        try
        {
            if (uploadMode.ToLower() == "replace")
            {
                await _adminRepository.DeleteAllRecordsAsync();
                _logger.LogInformation("Deleted all existing records for replace mode");
            }

            List<MsisdnRecord> parsedRecords;
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            using (var stream = file.OpenReadStream())
            {
                parsedRecords = extension switch
                {
                    ".txt" => await _fileParserService.ParseTxtFileAsync(stream),
                    ".csv" => await _fileParserService.ParseCsvFileAsync(stream),
                    ".xlsx" => await _fileParserService.ParseExcelFileAsync(stream),
                    ".docx" => await _fileParserService.ParseDocxFileAsync(stream),
                    _ => throw new InvalidOperationException($"Unsupported file type: {extension}")
                };
            }

            if (!parsedRecords.Any())
            {
                throw new InvalidOperationException("No valid MSISDNs found in file");
            }

            var records = new List<MsisdnRecord>();
            var seenMsisdns = new HashSet<string>();

            foreach (var record in parsedRecords)
            {
                if (seenMsisdns.Contains(record.Msisdn))
                {
                    duplicateCount++;
                    continue;
                }

                if (uploadMode.ToLower() == "append" && await _adminRepository.MsisdnExistsAsync(record.Msisdn))
                {
                    duplicateCount++;
                    continue;
                }

                records.Add(record);
                seenMsisdns.Add(record.Msisdn);
            }

            if (records.Any())
            {
                successCount = await _adminRepository.BulkInsertRecordsAsync(records);
            }

            stopwatch.Stop();

            return new BulkUploadResponseDto
            {
                TotalRecords = parsedRecords.Count,
                SuccessCount = successCount,
                FailedCount = failedCount,
                DuplicateCount = duplicateCount,
                Errors = errors,
                ProcessingTime = stopwatch.Elapsed
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in bulk upload");
            throw;
        }
    }

    public async Task<DeleteResponseDto> DeleteAllRecordsAsync()
    {
        var count = await _adminRepository.DeleteAllRecordsAsync();

        return new DeleteResponseDto
        {
            DeletedCount = count,
            Message = $"Successfully deleted {count} records"
        };
    }

    public async Task<DeleteResponseDto> DeleteRecordsAsync(List<long> recordIds)
    {
        var count = await _adminRepository.DeleteRecordsByIdsAsync(recordIds);

        return new DeleteResponseDto
        {
            DeletedCount = count,
            Message = $"Successfully deleted {count} records"
        };
    }

    public async Task<AdminStatisticsDto> GetStatisticsAsync()
    {
        var totalRecords = await _adminRepository.GetTotalRecordsCountAsync();
        var recordsByState = await _adminRepository.GetRecordsByStateAsync();

        return new AdminStatisticsDto
        {
            TotalRecords = totalRecords,
            TotalStates = recordsByState.Count,
            RecordsByState = recordsByState,
            LastUpdated = DateTime.UtcNow
        };
    }

    #endregion
}