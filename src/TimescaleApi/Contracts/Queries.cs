namespace TimescaleApi.Contracts;

public class ResultsQuery
{
    public string? FileName { get; set; }

    public DateTimeOffset? FirstStartFrom { get; set; }
    public DateTimeOffset? FirstStartTo { get; set; }

    public double? AvgValueFrom { get; set; }
    public double? AvgValueTo { get; set; }

    public double? AvgExecutionFrom { get; set; }
    public double? AvgExecutionTo { get; set; }
}
