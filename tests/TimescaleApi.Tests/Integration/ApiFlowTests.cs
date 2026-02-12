using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Testcontainers.PostgreSql;
using Xunit;

namespace TimescaleApi.Tests.Integration;

public class ApiFlowTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _db;
    private HttpClient _client = default!;
    private TestAppFactory _factory = default!;

    public ApiFlowTests()
    {
        // Timescale image
        _db = new PostgreSqlBuilder()
            .WithImage("timescale/timescaledb:latest-pg16")
            .WithDatabase("timescale_api_test")
            .WithUsername("postgres")
            .WithPassword("postgres")
            .Build();
    }

    public async Task InitializeAsync()
    {
        await _db.StartAsync();

        _factory = new TestAppFactory(_db.GetConnectionString());
        _client = _factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _db.DisposeAsync();
        _factory.Dispose();
    }

    [Fact]
    public async Task Upload_ValidCsv_WritesResults_And_LatestValues()
    {
        var csv = BuildCsv(new[]
        {
            ("2024-01-01T10:00:00.0000Z", "1.0", "10.0"),
            ("2024-01-01T10:00:02.0000Z", "2.0", "20.0"),
            ("2024-01-01T10:00:05.0000Z", "3.0", "30.0"),
        });

        var res = await Upload("a.csv", csv);
        res.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await res.Content.ReadAsStringAsync();
        body.Should().Contain("\"fileName\":\"a.csv\"");
        body.Should().Contain("\"avgValue\":20");
        body.Should().Contain("\"medianValue\":20");
        body.Should().Contain("\"deltaSeconds\":5");

        var latest = await _client.GetAsync("/api/files/a.csv/values/latest");
        latest.StatusCode.Should().Be(HttpStatusCode.OK);
        var latestBody = await latest.Content.ReadAsStringAsync();
        latestBody.Should().Contain("2024-01-01T10:00:05");
    }

    [Fact]
    public async Task Upload_InvalidCsv_RollsBack()
    {
        // future date should fail
        var future = DateTimeOffset.UtcNow.AddDays(2).ToString("yyyy-MM-ddTHH:mm:ss.ffff'Z'");
        var csv = BuildCsv(new[]
        {
            (future, "1.0", "10.0"),
        });

        var res = await Upload("b.csv", csv);
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var results = await _client.GetAsync("/api/results?fileName=b.csv");
        var resultsBody = await results.Content.ReadAsStringAsync();
        resultsBody.Should().Be("[]");
    }

    [Fact]
    public async Task Upload_SameFileName_Overwrites()
    {
        var csv1 = BuildCsv(new[]
        {
            ("2024-01-01T10:00:00.0000Z", "1.0", "10.0"),
            ("2024-01-01T10:00:01.0000Z", "1.0", "10.0"),
        });

        (await Upload("c.csv", csv1)).StatusCode.Should().Be(HttpStatusCode.OK);

        var csv2 = BuildCsv(new[]
        {
            ("2024-01-01T10:00:00.0000Z", "5.0", "100.0"),
        });

        (await Upload("c.csv", csv2)).StatusCode.Should().Be(HttpStatusCode.OK);

        var latest = await _client.GetAsync("/api/files/c.csv/values/latest");
        var latestBody = await latest.Content.ReadAsStringAsync();

        // should contain only 1 row value 100 (после перезаписи)
        latestBody.Should().Contain("\"value\":100");
    }

    private async Task<HttpResponseMessage> Upload(string fileName, string csv)
    {
        using var content = new MultipartFormDataContent();

        var bytes = Encoding.UTF8.GetBytes(csv);
        var fileContent = new ByteArrayContent(bytes);
        fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("text/csv");

        content.Add(fileContent, "file", fileName);

        return await _client.PostAsync("/api/files/upload", content);
    }

    private static string BuildCsv(IEnumerable<(string Date, string Exec, string Val)> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Date;ExecutionTime;Value");
        foreach (var r in rows)
            sb.AppendLine($"{r.Date};{r.Exec};{r.Val}");
        return sb.ToString();
    }
}
