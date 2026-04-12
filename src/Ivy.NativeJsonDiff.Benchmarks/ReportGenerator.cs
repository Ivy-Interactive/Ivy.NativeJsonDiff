using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Ivy.NativeJsonDiff.Benchmarks.TestData;

namespace Ivy.NativeJsonDiff.Benchmarks;

public static partial class ReportGenerator
{
    public static void Generate(string artifactsPath, string outputPath = "BENCHMARKS.md")
    {
        var resultsDir = Path.Combine(artifactsPath, "results");
        if (!Directory.Exists(resultsDir))
        {
            Console.WriteLine($"No results directory found at {resultsDir}");
            return;
        }

        var jsonFiles = Directory.GetFiles(resultsDir, "*-report-full.json");
        if (jsonFiles.Length == 0)
        {
            Console.WriteLine("No BenchmarkDotNet JSON report files found.");
            return;
        }

        var sb = new StringBuilder();
        sb.AppendLine("# Benchmark Results");
        sb.AppendLine();
        sb.AppendLine($"*Auto-generated on {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC*");
        sb.AppendLine();

        var allBenchmarks = new List<BenchmarkResult>();

        foreach (var jsonFile in jsonFiles)
        {
            var json = File.ReadAllText(jsonFile);
            using var doc = JsonDocument.Parse(json);

            if (!doc.RootElement.TryGetProperty("Benchmarks", out var benchmarks))
                continue;

            foreach (var bm in benchmarks.EnumerateArray())
            {
                var methodName = bm.TryGetProperty("Method", out var m) ? m.GetString() ?? "" : "";
                var category = "";
                if (bm.TryGetProperty("Parameters", out var p))
                {
                    var paramStr = p.GetString() ?? "";
                    var match = CategoryRegex().Match(paramStr);
                    if (match.Success)
                        category = match.Groups[1].Value;
                }

                var meanNs = 0.0;
                if (bm.TryGetProperty("Statistics", out var stats) &&
                    stats.TryGetProperty("Mean", out var mean))
                    meanNs = mean.GetDouble();

                var allocatedBytes = 0L;
                if (bm.TryGetProperty("Memory", out var mem) &&
                    mem.TryGetProperty("BytesAllocatedPerOperation", out var alloc))
                    allocatedBytes = alloc.GetInt64();

                allBenchmarks.Add(new BenchmarkResult
                {
                    Method = methodName,
                    Category = category,
                    MeanNs = meanNs,
                    AllocatedBytes = allocatedBytes,
                    ClassName = bm.TryGetProperty("Type", out var t) ? t.GetString() ?? "" : ""
                });
            }
        }

        if (allBenchmarks.Count == 0)
        {
            sb.AppendLine("No benchmark data found in JSON reports.");
            File.WriteAllText(outputPath, sb.ToString());
            return;
        }

        // Payload sizes table
        sb.AppendLine("## Payload Sizes");
        sb.AppendLine();
        sb.AppendLine("| Category | Old (bytes) | New (bytes) | Description |");
        sb.AppendLine("|----------|-------------|-------------|-------------|");

        foreach (var category in JsonPayloadGenerator.AllCategories)
        {
            var (oldBytes, newBytes) = JsonPayloadGenerator.Generate(category);
            sb.AppendLine(
                $"| {category} | {FormatBytes(oldBytes.Length)} | {FormatBytes(newBytes.Length)} | {GetCategoryDescription(category)} |");
        }

        sb.AppendLine();

        // Group by class, then render tables
        var groups = allBenchmarks.GroupBy(b => b.ClassName).OrderBy(g => g.Key);

        foreach (var group in groups)
        {
            sb.AppendLine($"## {group.Key}");
            sb.AppendLine();
            sb.AppendLine("| Category | Method | Mean | Allocated |");
            sb.AppendLine("|----------|--------|------|-----------|");

            var baseline = group
                .Where(b => b.Method.Contains("JsonDiffer"))
                .ToDictionary(b => b.Category, b => b);

            foreach (var bm in group.OrderBy(b => b.Category).ThenBy(b => b.MeanNs))
            {
                var ratio = "";
                if (baseline.TryGetValue(bm.Category, out var bline) && bline.MeanNs > 0 &&
                    bm.Method != bline.Method)
                {
                    var speedRatio = bm.MeanNs / bline.MeanNs;
                    ratio = $" ({speedRatio:F1}x)";
                }

                sb.AppendLine(
                    $"| {bm.Category} | {bm.Method}{ratio} | {FormatTime(bm.MeanNs)} | {FormatBytes(bm.AllocatedBytes)} |");
            }

            sb.AppendLine();
        }

        // Highlights
        sb.AppendLine("## Highlights");
        sb.AppendLine();

        var categories = allBenchmarks.Select(b => b.Category).Distinct().OrderBy(c => c);
        foreach (var cat in categories)
        {
            var catBenchmarks = allBenchmarks.Where(b => b.Category == cat).ToList();
            var native = catBenchmarks.FirstOrDefault(b => b.Method.Contains("JsonDiffer"));
            if (native == null) continue;

            var competitors = catBenchmarks.Where(b => b != native).ToList();
            if (competitors.Count == 0) continue;

            var slowest = competitors.MaxBy(b => b.MeanNs);
            if (slowest != null && native.MeanNs > 0)
            {
                var speedup = slowest.MeanNs / native.MeanNs;
                sb.AppendLine($"- **{cat}**: JsonDiffer is up to **{speedup:F1}x faster** than {slowest.Method}");

                if (native.AllocatedBytes > 0 && slowest.AllocatedBytes > 0)
                {
                    var allocSavings = (1.0 - (double)native.AllocatedBytes / slowest.AllocatedBytes) * 100;
                    if (allocSavings > 0)
                        sb.AppendLine($"  - Allocates **{allocSavings:F0}% less memory**");
                }
            }
        }

        sb.AppendLine();

        File.WriteAllText(outputPath, sb.ToString());
        Console.WriteLine($"Report written to {outputPath}");
    }

    private static string FormatTime(double ns) =>
        ns switch
        {
            >= 1_000_000_000 => $"{ns / 1_000_000_000:F2} s",
            >= 1_000_000 => $"{ns / 1_000_000:F2} ms",
            >= 1_000 => $"{ns / 1_000:F2} us",
            _ => $"{ns:F2} ns"
        };

    private static string FormatBytes(long bytes) =>
        bytes switch
        {
            >= 1_048_576 => $"{bytes / 1_048_576.0:F2} MB",
            >= 1_024 => $"{bytes / 1_024.0:F2} KB",
            _ => $"{bytes} B"
        };

    private static string GetCategoryDescription(string category) => category switch
    {
        "Small" => "10 flat key-value pairs (~200B, FFI overhead dominates)",
        "Medium" => "100 flat key-value pairs (~2KB, FFI overhead visible)",
        "Large" => "1000 padded key-value pairs",
        "DeepNested" => "10-level deep nested objects",
        "ArrayHeavy" => "150-item array with additions/removals",
        "ApiResponse" => "Realistic API response with nested orders",
        "ConfigFile" => "Nested application configuration",
        "LargeStateTree" => "Redux-style state: users, products, carts",
        "VeryLargeStateTree" => "50 departments x 20 employees with profiles",
        "WidgetTree" => "Ivy-style widget tree: 200 forms x 10 inputs with props",
        _ => ""
    };

    [GeneratedRegex(@"Category=(\w+)")]
    private static partial Regex CategoryRegex();

    private record BenchmarkResult
    {
        public string Method { get; init; } = "";
        public string Category { get; init; } = "";
        public double MeanNs { get; init; }
        public long AllocatedBytes { get; init; }
        public string ClassName { get; init; } = "";
    }
}
