using System.Text;
using System.Text.Json.Nodes;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using Ivy.NativeJsonDiff.Benchmarks.TestData;
using Json.Patch;
using JsonDiffPatchDotNet;
using Newtonsoft.Json.Linq;
using System.Text.Json.JsonDiffPatch;
using Ivy.NativeJsonDiff.Benchmarks;

namespace Ivy.NativeJsonDiff.Benchmarks.Benchmarks;

[MemoryDiagnoser]
[ThreadingDiagnoser]
[CategoriesColumn]
[MarkdownExporterAttribute.GitHub]
[Config(typeof(CiBenchmarkConfig))]
public class EndToEndDiffBenchmarks
{
    [Params("Small", "Medium", "Large", "DeepNested", "ArrayHeavy", "ApiResponse", "ConfigFile", "LargeStateTree", "VeryLargeStateTree", "WidgetTree")]
    public string Category { get; set; } = null!;

    private byte[] _oldBytes = null!;
    private byte[] _newBytes = null!;
    private string _oldJson = null!;
    private string _newJson = null!;

    [GlobalSetup]
    public void Setup()
    {
        (_oldBytes, _newBytes) = JsonPayloadGenerator.Generate(Category);
        _oldJson = Encoding.UTF8.GetString(_oldBytes);
        _newJson = Encoding.UTF8.GetString(_newBytes);
    }

    [BenchmarkCategory("EndToEnd"), Benchmark(Baseline = true)]
    public JsonNode? JsonDiffer_E2E()
    {
        return Ivy.NativeJsonDiff.JsonDiffer.ComputePatch(_oldBytes, _newBytes);
    }

    [BenchmarkCategory("EndToEnd"), Benchmark]
    public JToken? JsonDiffPatchNet_E2E()
    {
        var oldToken = JToken.Parse(_oldJson);
        var newToken = JToken.Parse(_newJson);
        var jdp = new JsonDiffPatch();
        return jdp.Diff(oldToken, newToken);
    }

    [BenchmarkCategory("EndToEnd"), Benchmark]
    public JsonNode? SystemTextJsonDiffPatch_E2E()
    {
        var oldNode = JsonNode.Parse(_oldJson)!;
        var newNode = JsonNode.Parse(_newJson)!;
        return oldNode.Diff(newNode);
    }

    [BenchmarkCategory("EndToEnd"), Benchmark]
    public JsonPatch? JsonPatchNet_E2E()
    {
        var oldNode = JsonNode.Parse(_oldJson)!;
        var newNode = JsonNode.Parse(_newJson)!;
        return oldNode.CreatePatch(newNode);
    }
}
