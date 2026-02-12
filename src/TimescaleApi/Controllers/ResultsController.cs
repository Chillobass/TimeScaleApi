using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimescaleApi.Contracts;
using TimescaleApi.Data;

namespace TimescaleApi.Controllers;

[ApiController]
[Route("api/results")]
public class ResultsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ResultsController(AppDbContext db) => _db = db;

    [HttpGet]
    [ProducesResponseType(typeof(List<ResultDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get([FromQuery] ResultsQuery q, CancellationToken ct)
    {
        var query = _db.Results.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(q.FileName))
        {
            var name = Path.GetFileName(q.FileName);
            query = query.Where(r => r.FileName == name);
        }

        if (q.FirstStartFrom.HasValue) query = query.Where(r => r.FirstStartTime >= q.FirstStartFrom.Value);
        if (q.FirstStartTo.HasValue) query = query.Where(r => r.FirstStartTime <= q.FirstStartTo.Value);

        if (q.AvgValueFrom.HasValue) query = query.Where(r => r.AvgValue >= q.AvgValueFrom.Value);
        if (q.AvgValueTo.HasValue) query = query.Where(r => r.AvgValue <= q.AvgValueTo.Value);

        if (q.AvgExecutionFrom.HasValue) query = query.Where(r => r.AvgExecutionTime >= q.AvgExecutionFrom.Value);
        if (q.AvgExecutionTo.HasValue) query = query.Where(r => r.AvgExecutionTime <= q.AvgExecutionTo.Value);

        var list = await query
            .OrderByDescending(r => r.FirstStartTime)
            .Select(r => r.ToDto())
            .ToListAsync(ct);

        return Ok(list);
    }
}
