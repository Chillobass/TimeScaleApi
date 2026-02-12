using System;
using FluentAssertions;
using TimescaleApi.Services;
using Xunit;

namespace TimescaleApi.Tests.Unit;

public class StatsCalculatorTests
{
    [Fact]
    public void Median_Odd()
    {
        var rows = new[]
        {
            new ParsedRow(DateTimeOffset.UtcNow, 1, 10),
            new ParsedRow(DateTimeOffset.UtcNow, 1, 30),
            new ParsedRow(DateTimeOffset.UtcNow, 1, 20),
        };

        var s = StatsCalculator.Calculate(rows);

        s.MedianValue.Should().Be(20);
        s.MinValue.Should().Be(10);
        s.MaxValue.Should().Be(30);
        s.AvgValue.Should().BeApproximately(20, 1e-9);
    }

    [Fact]
    public void Median_Even()
    {
        var rows = new[]
        {
            new ParsedRow(DateTimeOffset.UtcNow, 1, 10),
            new ParsedRow(DateTimeOffset.UtcNow, 1, 20),
            new ParsedRow(DateTimeOffset.UtcNow, 1, 30),
            new ParsedRow(DateTimeOffset.UtcNow, 1, 40),
        };

        var s = StatsCalculator.Calculate(rows);

        s.MedianValue.Should().Be(25);
    }
}
