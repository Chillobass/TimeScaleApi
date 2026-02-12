using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimescaleApi.Contracts;
using TimescaleApi.Data;
using TimescaleApi.Services;

namespace TimescaleApi.Controllers;

[ApiController]
[Route("api/files")]
public class FilesController : ControllerBase
{
    private readonly CsvIngestService _ingest;
    private readonly AppDbContext _db;

    public FilesController(CsvIngestService ingest, AppDbContext db)
    {
        _ingest = ingest;
        _db = db;
    }

    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Upload([FromForm] IFormFile file, CancellationToken ct)
    {
        try
        {
            var result = await _ingest.IngestAsync(file, ct);
            return Ok(result.ToDto());
        }
        catch (ValidationException ex)
        {
            return BadRequest(new ProblemDetails
            {
                Title = ex.Message,
                Status = ex.StatusCode,
                Detail = string.Join("\n", ex.Errors)
            });
        }
    }

    [HttpGet("{fileName}/values/latest")]
    [ProducesResponseType(typeof(List<ValueDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Latest([FromRoute] string fileName, CancellationToken ct)
    {
        var name = Path.GetFileName(fileName);

        var items = await _db.Values.AsNoTracking()
            .Where(v => v.FileName == name)
            .OrderByDescending(v => v.Date)
            .Take(10)
            .Select(v => new ValueDto(v.Date, v.ExecutionTime, v.Value))
            .ToListAsync(ct);

        return Ok(items);
    }
}
