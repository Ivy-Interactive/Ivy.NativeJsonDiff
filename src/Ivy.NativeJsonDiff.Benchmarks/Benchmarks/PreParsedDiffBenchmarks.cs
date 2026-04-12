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
public class PreParsedDiffBenchmarks
{
    [Params("Small", "Medium", "Large", "DeepNested", "ArrayHeavy", "ApiResponse", "ConfigFile", "LargeStateTree", "VeryLargeStateTree", "WidgetTree")]
    public string Category { get; set; } = null!;

    private byte[] _oldBytes = null!;
    private byte[] _newBytes = null!;
    private JToken _oldJToken = null!;
    private JToken _newJToken = null!;
    private JsonNode _oldNode = null!;
    private JsonNode _newNode = null!;
    private JsonNode _oldNodeForPatchNet = null!;
    private JsonNode _newNodeForPatchNet = null!;

    [GlobalSetup]
    public void Setup()
    {
        (_oldBytes, _newBytes) = JsonPayloadGenerator.Generate(Category);

        var oldJson = Encoding.UTF8.GetString(_oldBytes);
        var newJson = Encoding.UTF8.GetString(_newBytes);

        _oldJToken = JToken.Parse(oldJson);
        _newJToken = JToken.Parse(newJson);

        _oldNode = JsonNode.Parse(oldJson)!;
        _newNode = JsonNode.Parse(newJson)!;

        _oldNodeForPatchNet = JsonNode.Parse(oldJson)!;
        _newNodeForPatchNet = JsonNode.Parse(newJson)!;
    }

    [BenchmarkCategory("PreParsed"), Benchmark(Baseline = true)]
    public JsonNode? JsonDiffer()
    {
        return Ivy.NativeJsonDiff.JsonDiffer.ComputePatch(_oldBytes, _newBytes);
    }

    [BenchmarkCategory("PreParsed"), Benchmark]
    public JToken? JsonDiffPatchNet()
    {
        var jdp = new JsonDiffPatch();
        return jdp.Diff(_oldJToken, _newJToken);
    }

    [BenchmarkCategory("PreParsed"), Benchmark]
    public JsonNode? SystemTextJsonDiffPatch()
    {
        return _oldNode.Diff(_newNode);
    }

    [BenchmarkCategory("PreParsed"), Benchmark]
    public JsonPatch? JsonPatchNet()
    {
        return _oldNodeForPatchNet.CreatePatch(_newNodeForPatchNet);
    }
}
