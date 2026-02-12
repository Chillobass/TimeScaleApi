namespace TimescaleApi.Services;

public sealed record ParsedRow(DateTimeOffset Date, double ExecutionTime, double Value);

public sealed record FileStats(
    int RowCount,
    DateTimeOffset FirstStart,
    double DeltaSeconds,
    double AvgExecution,
    double AvgValue,
    double MedianValue,
    double MaxValue,
    double MinValue);

public static class StatsCalculator
{
    public static FileStats Calculate(IReadOnlyList<ParsedRow> rows)
    {
        if (rows.Count == 0) throw new ArgumentException("rows is empty");

        var minDate = rows[0].Date;
        var maxDate = rows[0].Date;

        double sumExec = 0;
        double sumVal = 0;

        double minVal = rows[0].Value;
        double maxVal = rows[0].Value;

        var values = new double[rows.Count];

        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];

            if (r.Date < minDate) minDate = r.Date;
            if (r.Date > maxDate) maxDate = r.Date;

            sumExec += r.ExecutionTime;
            sumVal += r.Value;

            if (r.Value < minVal) minVal = r.Value;
            if (r.Value > maxVal) maxVal = r.Value;

            values[i] = r.Value;
        }

        Array.Sort(values);
        double median;
        int n = values.Length;
        if (n % 2 == 1)
        {
            median = values[n / 2];
        }
        else
        {
            median = (values[n / 2 - 1] + values[n / 2]) / 2.0;
        }

        var deltaSeconds = (maxDate - minDate).TotalSeconds;

        return new FileStats(
            RowCount: rows.Count,
            FirstStart: minDate,
            DeltaSeconds: deltaSeconds,
            AvgExecution: sumExec / rows.Count,
            AvgValue: sumVal / rows.Count,
            MedianValue: median,
            MaxValue: maxVal,
            MinValue: minVal
        );
    }
}
