using CtqApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CtqApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CtqController : ControllerBase
{
    private readonly ICtqService _ctqService;
    private readonly IFileService _fileService;

    public CtqController(ICtqService ctqService, IFileService fileService)
    {
        _ctqService = ctqService;
        _fileService = fileService;
    }

    [HttpGet("risks")]
    public async Task<IActionResult> GetAllRisks()
    {
        var risks = await _ctqService.GetAllRisksAsync();
        return Ok(risks);
    }

    [HttpGet("risks/{id}")]
    public async Task<IActionResult> GetRiskById(long id)
    {
        var risk = await _ctqService.GetRiskByIdAsync(id);

        if (risk == null)
        {
            return NotFound();
        }

        return Ok(risk);
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetDashboardSummary()
    {
        var summary = await _ctqService.GetDashboardSummaryAsync();
        return Ok(summary);
    }

    [HttpPost("preview")]
    public async Task<IActionResult> PreviewFile(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { message = "No file uploaded" });
        }

        var allowedExtensions = new[] { ".csv", ".xlsx", ".xls" };
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        if (!allowedExtensions.Contains(extension))
        {
            return BadRequest(new { message = "Invalid file type. Only CSV and Excel files are allowed." });
        }

        using var stream = file.OpenReadStream();
        var result = await _fileService.PreviewFileAsync(stream, file.FileName);

        return Ok(result);
    }

    [HttpPost("upload")]
    public async Task<IActionResult> UploadFile(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { message = "No file uploaded" });
        }

        var allowedExtensions = new[] { ".csv", ".xlsx", ".xls" };
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        if (!allowedExtensions.Contains(extension))
        {
            return BadRequest(new { message = "Invalid file type. Only CSV and Excel files are allowed." });
        }

        var username = User.Identity?.Name ?? "Unknown";

        using var stream = file.OpenReadStream();
        var result = await _fileService.ProcessUploadAsync(stream, file.FileName, username);

        if (result.Status == "Failed")
        {
            return BadRequest(new { message = result.ErrorMessage ?? "Failed to process file" });
        }

        return Ok(new
        {
            message = "File uploaded successfully",
            totalRows = result.TotalRows,
            historyId = result.Id
        });
    }

    [HttpGet("upload-history")]
    public async Task<IActionResult> GetUploadHistory()
    {
        var history = await _ctqService.GetUploadHistoryAsync();
        return Ok(history);
    }

    [HttpGet("upload-history/{id}")]
    public async Task<IActionResult> GetUploadHistoryById(int id)
    {
        var history = await _ctqService.GetUploadHistoryByIdAsync(id);

        if (history == null)
        {
            return NotFound();
        }

        return Ok(history);
    }

    [HttpDelete("upload-history/{id}")]
    public async Task<IActionResult> DeleteUploadHistory(int id)
    {
        var result = await _ctqService.DeleteUploadHistoryAsync(id);

        if (!result)
        {
            return NotFound();
        }

        return NoContent();
    }
}
