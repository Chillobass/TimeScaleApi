using TimescaleApi.Models;

namespace TimescaleApi.Contracts;

public record ResultDto(
    Guid Id,
    string FileName,
    int RowCount,
    DateTimeOffset FirstStartTime,
    double DeltaSeconds,
    double AvgExecutionTime,
    double AvgValue,
    double MedianValue,
    double MaxValue,
    double MinValue,
    DateTimeOffset UploadedAt);

public record ValueDto(
    DateTimeOffset Date,
    double ExecutionTime,
    double Value);

public static class DtoMap
{
    public static ResultDto ToDto(this ResultEntity r) =>
        new(r.Id, r.FileName, r.RowCount, r.FirstStartTime, r.DeltaSeconds, r.AvgExecutionTime,
            r.AvgValue, r.MedianValue, r.MaxValue, r.MinValue, r.UploadedAt);

    public static ValueDto ToDto(this ValueEntity v) =>
        new(v.Date, v.ExecutionTime, v.Value);
}
