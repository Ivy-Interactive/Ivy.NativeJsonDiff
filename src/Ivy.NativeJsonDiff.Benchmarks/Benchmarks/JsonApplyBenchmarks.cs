using System.Text;
using System.Text.Json.Nodes;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using Ivy.NativeJsonDiff.Benchmarks.TestData;
using JsonDiffPatchDotNet;
using Newtonsoft.Json.Linq;
using System.Text.Json.JsonDiffPatch;
using Json.Patch;
using Ivy.NativeJsonDiff.Benchmarks;

namespace Ivy.NativeJsonDiff.Benchmarks.Benchmarks;

[MemoryDiagnoser]
[ThreadingDiagnoser]
[CategoriesColumn]
[MarkdownExporterAttribute.GitHub]
[Config(typeof(CiBenchmarkConfig))]
public class JsonApplyBenchmarks
{
    [Params("Small", "Medium", "Large", "DeepNested", "ArrayHeavy", "ApiResponse", "ConfigFile", "LargeStateTree", "VeryLargeStateTree", "WidgetTree")]
    public string Category { get; set; } = null!;

    private byte[] _oldBytes = null!;
    private byte[] _nativePatchBytes = null!;

    private JToken _oldJToken = null!;
    private JToken _jdpPatch = null!;

    private JsonNode _oldNodeForStj = null!;
    private JsonNode _stjPatch = null!;

    private JsonNode _oldNodeForPatchNet = null!;
    private JsonPatch _patchNetPatch = null!;

    [GlobalSetup]
    public void Setup()
    {
        var (oldBytes, newBytes) = JsonPayloadGenerator.Generate(Category);
        _oldBytes = oldBytes;

        var oldJson = Encoding.UTF8.GetString(oldBytes);
        var newJson = Encoding.UTF8.GetString(newBytes);

        // Pre-compute native RFC 6902 patch
        var nativePatch = Ivy.NativeJsonDiff.JsonDiffer.ComputePatch(oldBytes, newBytes);
        _nativePatchBytes = nativePatch != null
            ? Encoding.UTF8.GetBytes(nativePatch.ToJsonString())
            : Encoding.UTF8.GetBytes("[]");

        // Pre-compute JsonDiffPatch.Net patch (its own format)
        _oldJToken = JToken.Parse(oldJson);
        var newJToken = JToken.Parse(newJson);
        var jdp = new JsonDiffPatch();
        _jdpPatch = jdp.Diff(_oldJToken, newJToken) ?? JToken.Parse("{}");

        // Pre-compute SystemTextJson.JsonDiffPatch patch (its own format)
        _oldNodeForStj = JsonNode.Parse(oldJson)!;
        var newNode = JsonNode.Parse(newJson)!;
        _stjPatch = _oldNodeForStj.Diff(newNode) ?? JsonNode.Parse("{}")!;

        // Pre-compute JsonPatch.Net RFC 6902 patch
        var patchNetOld = JsonNode.Parse(oldJson)!;
        var patchNetNew = JsonNode.Parse(newJson)!;
        _patchNetPatch = patchNetOld.CreatePatch(patchNetNew)!;

        // Re-parse for clean state
        _oldJToken = JToken.Parse(oldJson);
        _oldNodeForStj = JsonNode.Parse(oldJson)!;
        _oldNodeForPatchNet = JsonNode.Parse(oldJson)!;
    }

    [BenchmarkCategory("Apply"), Benchmark(Baseline = true)]
    public JsonNode? JsonDiffer()
    {
        return Ivy.NativeJsonDiff.JsonDiffer.ApplyPatch(_oldBytes, _nativePatchBytes);
    }

    [BenchmarkCategory("Apply"), Benchmark]
    public JToken? JsonDiffPatchNet()
    {
        var jdp = new JsonDiffPatch();
        return jdp.Patch(_oldJToken.DeepClone(), _jdpPatch);
    }

    [BenchmarkCategory("Apply"), Benchmark]
    public JsonNode? SystemTextJsonDiffPatch()
    {
        return _oldNodeForStj.PatchNew(_stjPatch);
    }

    [BenchmarkCategory("Apply"), Benchmark]
    public PatchResult? JsonPatchNet()
    {
        var target = _oldNodeForPatchNet.DeepClone();
        return _patchNetPatch.Apply(target);
    }
}
