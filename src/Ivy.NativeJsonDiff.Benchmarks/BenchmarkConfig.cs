using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Exporters;
using BenchmarkDotNet.Exporters.Json;
using BenchmarkDotNet.Jobs;

namespace Ivy.NativeJsonDiff.Benchmarks;

public class BenchmarkConfig : ManualConfig
{
    public BenchmarkConfig()
    {
        AddExporter(MarkdownExporter.GitHub);
        AddExporter(JsonExporter.Full);
    }
}

public class CiBenchmarkConfig : ManualConfig
{
    public CiBenchmarkConfig()
    {
        AddJob(Job.ShortRun);
        AddExporter(MarkdownExporter.GitHub);
        AddExporter(JsonExporter.Full);
        HideColumns(Column.Error, Column.StdDev, Column.Median);
    }
}
