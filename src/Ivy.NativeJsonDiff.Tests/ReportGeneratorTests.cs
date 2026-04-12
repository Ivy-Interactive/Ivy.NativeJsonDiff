using Ivy.NativeJsonDiff.Benchmarks;
using Xunit;

namespace Ivy.NativeJsonDiff.Tests;

public class ReportGeneratorTests
{
    [Fact]
    public void Generate_WithNoResultsDir_DoesNotThrow()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var outputPath = Path.Combine(tempDir, "report.md");
        Directory.CreateDirectory(tempDir);

        try
        {
            // Should not throw, just print a message
            ReportGenerator.Generate(tempDir, outputPath);
            Assert.False(File.Exists(outputPath));
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void Generate_WithEmptyResultsDir_ProducesMinimalReport()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var resultsDir = Path.Combine(tempDir, "results");
        var outputPath = Path.Combine(tempDir, "report.md");
        Directory.CreateDirectory(resultsDir);

        try
        {
            ReportGenerator.Generate(tempDir, outputPath);
            Assert.False(File.Exists(outputPath));
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void Generate_WithSampleJsonReport_ProducesMarkdown()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var resultsDir = Path.Combine(tempDir, "results");
        var outputPath = Path.Combine(tempDir, "report.md");
        Directory.CreateDirectory(resultsDir);

        var sampleJson = """
        {
          "Title": "Test",
          "Benchmarks": [
            {
              "Method": "NativeJsonDiff",
              "Type": "PreParsedDiffBenchmarks",
              "Parameters": "Category=Small",
              "Statistics": { "Mean": 1000.0 },
              "Memory": { "BytesAllocatedPerOperation": 512 }
            },
            {
              "Method": "JsonDiffPatchNet",
              "Type": "PreParsedDiffBenchmarks",
              "Parameters": "Category=Small",
              "Statistics": { "Mean": 5000.0 },
              "Memory": { "BytesAllocatedPerOperation": 2048 }
            }
          ]
        }
        """;

        File.WriteAllText(Path.Combine(resultsDir, "test-report-full.json"), sampleJson);

        try
        {
            ReportGenerator.Generate(tempDir, outputPath);

            Assert.True(File.Exists(outputPath));
            var content = File.ReadAllText(outputPath);
            Assert.Contains("# Benchmark Results", content);
            Assert.Contains("PreParsedDiffBenchmarks", content);
            Assert.Contains("NativeJsonDiff", content);
            Assert.Contains("JsonDiffPatchNet", content);
            Assert.Contains("Highlights", content);
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }
}
