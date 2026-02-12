using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using NpgsqlTypes;
using TimescaleApi.Data;
using TimescaleApi.Models;

namespace TimescaleApi.Services;

public sealed class CsvIngestService
{
    private static readonly DateTimeOffset MinAllowedDate = new(new DateTime(2000, 1, 1), TimeSpan.Zero);

    // будут оба варианта: HH:mm:ss и HH-mm-ss (как в описании)
    private static readonly string[] DateFormats = new[]
    {
        "yyyy-MM-dd'T'HH':'mm':'ss'Z'",
        "yyyy-MM-dd'T'HH':'mm':'ss'.'FFFFFFF'Z'",
        "yyyy-MM-dd'T'HH'-'mm'-'ss'Z'",
        "yyyy-MM-dd'T'HH'-'mm'-'ss'.'FFFFFFF'Z'"
    };

    private readonly AppDbContext _db;

    public CsvIngestService(AppDbContext db) => _db = db;

    public async Task<ResultEntity> IngestAsync(IFormFile file, CancellationToken ct)
    {
        if (file == null || file.Length == 0)
            throw ValidationException.Single("File is empty.");

        var fileName = Path.GetFileName(file.FileName);
        if (string.IsNullOrWhiteSpace(fileName))
            throw ValidationException.Single("FileName is empty.");

        // 1) Парсинг и валидация ДО БД
        var rows = await ParseAndValidateAsync(file, ct);

        if (rows.Count < 1 || rows.Count > 10000)
            throw ValidationException.Single("Row count must be between 1 and 10000.");

        var stats = StatsCalculator.Calculate(rows);

        // 2) Транзакционная перезапись
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        // Delete old data for this file
        await _db.Values.Where(v => v.FileName == fileName).ExecuteDeleteAsync(ct);
        await _db.Results.Where(r => r.FileName == fileName).ExecuteDeleteAsync(ct);

        // Bulk insert Values via COPY (fast)
        var conn = (NpgsqlConnection)_db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open)
            await conn.OpenAsync(ct);

        var npgTx = (NpgsqlTransaction)tx.GetDbTransaction();

        await using (var importer = conn.BeginBinaryImport(
            @"COPY ""Values"" (""FileName"", ""Date"", ""ExecutionTime"", ""Value"") FROM STDIN (FORMAT BINARY)"))
        {
            // IMPORTANT: importer работает в рамках текущего соединения/транзакции
            // Npgsql автоматически привязывает COPY к текущей транзакции соединения.
            foreach (var r in rows)
            {
                importer.StartRow();
                importer.Write(fileName, NpgsqlDbType.Text);
                importer.Write(r.Date, NpgsqlDbType.TimestampTz);
                importer.Write(r.ExecutionTime, NpgsqlDbType.Double);
                importer.Write(r.Value, NpgsqlDbType.Double);
            }

            await importer.CompleteAsync(ct);
        }

        var result = new ResultEntity
        {
            FileName = fileName,
            RowCount = stats.RowCount,
            FirstStartTime = stats.FirstStart,
            DeltaSeconds = stats.DeltaSeconds,
            AvgExecutionTime = stats.AvgExecution,
            AvgValue = stats.AvgValue,
            MedianValue = stats.MedianValue,
            MaxValue = stats.MaxValue,
            MinValue = stats.MinValue,
            UploadedAt = DateTimeOffset.UtcNow
        };

        _db.Results.Add(result);
        await _db.SaveChangesAsync(ct);

        await tx.CommitAsync(ct);
        return result;
    }

    private static async Task<List<ParsedRow>> ParseAndValidateAsync(IFormFile file, CancellationToken ct)
    {
        var errors = new List<string>(capacity: 8);
        var rows = new List<ParsedRow>(capacity: 1024);

        using var stream = file.OpenReadStream();
        using var reader = new StreamReader(stream);

        var header = await reader.ReadLineAsync(ct);
        if (header == null)
            throw ValidationException.Single("CSV is empty.");

        // мягкая проверка заголовка: либо exact, либо хотя бы 3 колонки
        if (!string.Equals(header.Trim(), "Date;ExecutionTime;Value", StringComparison.OrdinalIgnoreCase))
        {
            var cols = header.Split(';');
            if (cols.Length != 3)
                throw new ValidationException("Invalid header.", new[] { $"Header must contain 3 columns: Date;ExecutionTime;Value. Actual: '{header}'" });
        }

        var now = DateTimeOffset.UtcNow;
        var lineNo = 1;

        while (true)
        {
            var line = await reader.ReadLineAsync(ct);
            if (line == null) break;

            lineNo++;

            if (string.IsNullOrWhiteSpace(line))
            {
                errors.Add($"Line {lineNo}: empty line is not allowed.");
                break;
            }

            var parts = line.Split(';', StringSplitOptions.None);
            if (parts.Length != 3)
            {
                errors.Add($"Line {lineNo}: expected 3 columns separated by ';'.");
                break;
            }

            var sDate = parts[0].Trim();
            var sExec = parts[1].Trim();
            var sVal = parts[2].Trim();

            if (sDate.Length == 0 || sExec.Length == 0 || sVal.Length == 0)
            {
                errors.Add($"Line {lineNo}: missing value is not allowed.");
                break;
            }

            if (!TryParseDateUtc(sDate, out var date))
            {
                errors.Add($"Line {lineNo}: invalid Date '{sDate}'.");
                break;
            }

            if (date < MinAllowedDate || date > now)
            {
                errors.Add($"Line {lineNo}: Date must be between 2000-01-01 and now (UTC).");
                break;
            }

            if (!TryParseDouble(sExec, out var execTime))
            {
                errors.Add($"Line {lineNo}: invalid ExecutionTime '{sExec}'.");
                break;
            }

            if (execTime < 0)
            {
                errors.Add($"Line {lineNo}: ExecutionTime must be >= 0.");
                break;
            }

            if (!TryParseDouble(sVal, out var value))
            {
                errors.Add($"Line {lineNo}: invalid Value '{sVal}'.");
                break;
            }

            if (value < 0)
            {
                errors.Add($"Line {lineNo}: Value must be >= 0.");
                break;
            }

            rows.Add(new ParsedRow(date, execTime, value));

            if (rows.Count > 10000)
            {
                errors.Add("Row count must be between 1 and 10000.");
                break;
            }
        }

        if (errors.Count > 0)
            throw new ValidationException("CSV validation failed.", errors);

        return rows;
    }

    private static bool TryParseDateUtc(string input, out DateTimeOffset dto)
    {
        // Try exact formats with Z
        if (DateTimeOffset.TryParseExact(
                input,
                DateFormats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out dto))
            return true;

        // Fallback to generic parsing (handles +00:00 etc.)
        if (DateTimeOffset.TryParse(
                input,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out dto))
            return true;

        dto = default;
        return false;
    }

    private static bool TryParseDouble(string input, out double value)
    {
        // Invariant (dot)
        if (double.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            return true;

        // ru-RU (comma)
        var ru = CultureInfo.GetCultureInfo("ru-RU");
        if (double.TryParse(input, NumberStyles.Float, ru, out value))
            return true;

        value = default;
        return false;
    }
}
