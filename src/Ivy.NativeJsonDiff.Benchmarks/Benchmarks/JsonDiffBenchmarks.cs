using System.Text;
using System.Text.Json.Nodes;
using BenchmarkDotNet.Attributes;
using Ivy.NativeJsonDiff.Benchmarks.TestData;
using JsonDiffPatchDotNet;
using Newtonsoft.Json.Linq;
using System.Text.Json.JsonDiffPatch;

namespace Ivy.NativeJsonDiff.Benchmarks.Benchmarks;

[MemoryDiagnoser]
[MarkdownExporterAttribute.GitHub]
public class JsonDiffBenchmarks
{
    [Params("Small", "Medium", "Large", "DeepNested", "ArrayHeavy")]
    public string Category { get; set; } = null!;

    private byte[] _oldBytes = null!;
    private byte[] _newBytes = null!;
    private JToken _oldJToken = null!;
    private JToken _newJToken = null!;
    private JsonNode _oldNode = null!;
    private JsonNode _newNode = null!;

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
    }

    [Benchmark(Baseline = true)]
    public JsonNode? NativeJsonDiff()
    {
        return Ivy.NativeJsonDiff.NativeJsonDiff.ComputePatch(_oldBytes, _newBytes);
    }

    [Benchmark]
    public JToken? JsonDiffPatchNet()
    {
        var jdp = new JsonDiffPatch();
        return jdp.Diff(_oldJToken, _newJToken);
    }

    [Benchmark]
    public JsonNode? SystemTextJsonDiffPatch()
    {
        return _oldNode.Diff(_newNode);
    }
}
