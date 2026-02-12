namespace TimescaleApi.Models;

public class ResultEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string FileName { get; set; } = default!;

    public int RowCount { get; set; }

    public DateTimeOffset FirstStartTime { get; set; }

    public double DeltaSeconds { get; set; }

    public double AvgExecutionTime { get; set; }

    public double AvgValue { get; set; }

    public double MedianValue { get; set; }

    public double MaxValue { get; set; }

    public double MinValue { get; set; }

    public DateTimeOffset UploadedAt { get; set; }
}
