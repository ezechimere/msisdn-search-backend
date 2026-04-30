using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MsisdnSearchApi.DTOs;
using MsisdnSearchApi.Services;

namespace MsisdnSearchApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;
    private readonly ILogger<AdminController> _logger;

    public AdminController(IAdminService adminService, ILogger<AdminController> logger)
    {
        _adminService = adminService;
        _logger = logger;
    }

    #region Authentication

    /// <summary>
    /// Admin login
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AdminLoginResponseDto), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> Login([FromBody] AdminLoginRequestDto request)
    {
        try
        {
            var result = await _adminService.LoginAsync(request);

            if (result == null)
            {
                return Unauthorized(new { message = "Invalid username or password" });
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during admin login");
            return StatusCode(500, new { message = "An error occurred during login" });
        }
    }

    #endregion

    #region Admin User Management

    /// <summary>
    /// Create new admin user
    /// </summary>
    [HttpPost("users")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(AdminUserDto), 201)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> CreateAdmin([FromBody] CreateAdminRequestDto request)
    {
        try
        {
            var admin = await _adminService.CreateAdminAsync(request);
            return CreatedAtAction(nameof(GetAllAdmins), new { id = admin.Id }, admin);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating admin user");
            return StatusCode(500, new { message = "An error occurred while creating admin" });
        }
    }

    /// <summary>
    /// Get all admin users
    /// </summary>
    [HttpGet("users")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(List<AdminUserDto>), 200)]
    public async Task<IActionResult> GetAllAdmins()
    {
        try
        {
            var admins = await _adminService.GetAllAdminsAsync();
            return Ok(admins);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving admin users");
            return StatusCode(500, new { message = "An error occurred" });
        }
    }

    /// <summary>
    /// Delete admin user
    /// </summary>
    [HttpDelete("users/{id}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> DeleteAdmin(int id)
    {
        try
        {
            var result = await _adminService.DeleteAdminAsync(id);

            if (!result)
            {
                return NotFound(new { message = "Admin user not found" });
            }

            return Ok(new { message = "Admin user deleted successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting admin user");
            return StatusCode(500, new { message = "An error occurred" });
        }
    }

    #endregion

    #region MSISDN Records Management

    /// <summary>
    /// Get MSISDN records with pagination and search
    /// </summary>
    [HttpGet("records")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(PaginatedResponseDto<MsisdnRecordDto>), 200)]
    public async Task<IActionResult> GetRecords(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] string? search = null)
    {
        try
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 50;

            var result = await _adminService.GetRecordsAsync(page, pageSize, search);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving records");
            return StatusCode(500, new { message = "An error occurred" });
        }
    }

    /// <summary>
    /// Bulk upload MSISDN records from CSV/Excel file
    /// </summary>
    [HttpPost("records/bulk-upload")]
    [Authorize(Roles = "Admin")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(BulkUploadResponseDto), 200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> BulkUpload(IFormFile file, string uploadMode = "append")
    {
        try
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { message = "No file uploaded" });
            }

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var allowedExtensions = new[] { ".txt", ".csv", ".xlsx" };

            if (!allowedExtensions.Contains(extension))
            {
                return BadRequest(new { message = $"File type {extension} not supported. Allowed: .txt, .csv, .xlsx" });
            }

            if (uploadMode.ToLower() != "append" && uploadMode.ToLower() != "replace")
            {
                return BadRequest(new { message = "Upload mode must be 'append' or 'replace'" });
            }

            var result = await _adminService.BulkUploadAsync(file, uploadMode);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in bulk upload");
            return StatusCode(500, new { message = "An error occurred during upload" });
        }
    }

    /// <summary>
    /// Delete all MSISDN records
    /// </summary>
    [HttpDelete("records/all")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(DeleteResponseDto), 200)]
    public async Task<IActionResult> DeleteAllRecords()
    {
        try
        {
            var result = await _adminService.DeleteAllRecordsAsync();
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting all records");
            return StatusCode(500, new { message = "An error occurred" });
        }
    }

    /// <summary>
    /// Delete specific MSISDN records by IDs
    /// </summary>
    [HttpDelete("records")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(DeleteResponseDto), 200)]
    public async Task<IActionResult> DeleteRecords([FromBody] DeleteRecordsRequestDto request)
    {
        try
        {
            if (request.RecordIds == null || !request.RecordIds.Any())
            {
                return BadRequest(new { message = "No record IDs provided" });
            }

            var result = await _adminService.DeleteRecordsAsync(request.RecordIds);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting records");
            return StatusCode(500, new { message = "An error occurred" });
        }
    }

    /// <summary>
    /// Get statistics and dashboard data
    /// </summary>
    [HttpGet("statistics")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(AdminStatisticsDto), 200)]
    public async Task<IActionResult> GetStatistics()
    {
        try
        {
            var stats = await _adminService.GetStatisticsAsync();
            return Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving statistics");
            return StatusCode(500, new { message = "An error occurred" });
        }
    }

    /*
    /// <summary>
    /// Generate password hash (REMOVE THIS AFTER CREATING ADMIN)
    /// </summary>
    [HttpPost("generate-hash")]
    [AllowAnonymous]
    public IActionResult GenerateHash([FromBody] string password)
    {
        var hash = BCrypt.Net.BCrypt.HashPassword(password);
        return Ok(new { password, hash });
    }
    */

    #endregion
}