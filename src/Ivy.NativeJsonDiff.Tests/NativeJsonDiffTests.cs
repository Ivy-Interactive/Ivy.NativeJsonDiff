using System.Text;
using System.Text.Json.Nodes;
using Xunit;

namespace Ivy.NativeJsonDiff.Tests;

public class NativeJsonDiffTests
{
    [Fact]
    public void ComputePatch_ReturnsCorrectRfc6902Patch()
    {
        var oldJson = Encoding.UTF8.GetBytes("""{"name":"Alice","age":30}""");
        var newJson = Encoding.UTF8.GetBytes("""{"name":"Alice","age":31}""");

        var patch = NativeJsonDiff.ComputePatch(oldJson, newJson);

        Assert.NotNull(patch);
        var patchArray = patch.AsArray();
        Assert.Single(patchArray);

        var op = patchArray[0]!;
        Assert.Equal("replace", op["op"]!.GetValue<string>());
        Assert.Equal("/age", op["path"]!.GetValue<string>());
        Assert.Equal(31, op["value"]!.GetValue<int>());
    }

    [Fact]
    public void ComputePatch_IdenticalDocuments_ReturnsNull()
    {
        var json = Encoding.UTF8.GetBytes("""{"name":"Alice","age":30}""");

        var patch = NativeJsonDiff.ComputePatch(json, json);

        Assert.Null(patch);
    }

    [Fact]
    public void ComputePatch_NullInput_ReturnsNull()
    {
        var json = Encoding.UTF8.GetBytes("""{"name":"Alice"}""");

        Assert.Null(NativeJsonDiff.ComputePatch(null!, json));
        Assert.Null(NativeJsonDiff.ComputePatch(json, null!));
        Assert.Null(NativeJsonDiff.ComputePatch(Array.Empty<byte>(), json));
        Assert.Null(NativeJsonDiff.ComputePatch(json, Array.Empty<byte>()));
    }

    [Fact]
    public void ComputePatch_AddedField_ReturnsAddOp()
    {
        var oldJson = Encoding.UTF8.GetBytes("""{"name":"Alice"}""");
        var newJson = Encoding.UTF8.GetBytes("""{"name":"Alice","age":30}""");

        var patch = NativeJsonDiff.ComputePatch(oldJson, newJson);

        Assert.NotNull(patch);
        var patchArray = patch.AsArray();
        Assert.Single(patchArray);
        Assert.Equal("add", patchArray[0]!["op"]!.GetValue<string>());
        Assert.Equal("/age", patchArray[0]!["path"]!.GetValue<string>());
    }

    [Fact]
    public void ComputePatch_RemovedField_ReturnsRemoveOp()
    {
        var oldJson = Encoding.UTF8.GetBytes("""{"name":"Alice","age":30}""");
        var newJson = Encoding.UTF8.GetBytes("""{"name":"Alice"}""");

        var patch = NativeJsonDiff.ComputePatch(oldJson, newJson);

        Assert.NotNull(patch);
        var patchArray = patch.AsArray();
        Assert.Single(patchArray);
        Assert.Equal("remove", patchArray[0]!["op"]!.GetValue<string>());
        Assert.Equal("/age", patchArray[0]!["path"]!.GetValue<string>());
    }

    [Fact]
    public void ComputePatch_NestedChanges_ReturnsCorrectPaths()
    {
        var oldJson = Encoding.UTF8.GetBytes("""{"user":{"name":"Alice","address":{"city":"NYC"}}}""");
        var newJson = Encoding.UTF8.GetBytes("""{"user":{"name":"Alice","address":{"city":"LA"}}}""");

        var patch = NativeJsonDiff.ComputePatch(oldJson, newJson);

        Assert.NotNull(patch);
        var patchArray = patch.AsArray();
        Assert.Single(patchArray);
        Assert.Equal("replace", patchArray[0]!["op"]!.GetValue<string>());
        Assert.Equal("/user/address/city", patchArray[0]!["path"]!.GetValue<string>());
        Assert.Equal("LA", patchArray[0]!["value"]!.GetValue<string>());
    }

    [Fact]
    public void ComputePatch_MultipleChanges_ReturnsAllOps()
    {
        var oldJson = Encoding.UTF8.GetBytes("""{"a":1,"b":2,"c":3}""");
        var newJson = Encoding.UTF8.GetBytes("""{"a":10,"b":2,"d":4}""");

        var patch = NativeJsonDiff.ComputePatch(oldJson, newJson);

        Assert.NotNull(patch);
        var patchArray = patch.AsArray();
        Assert.True(patchArray.Count >= 2, "Should have at least 2 operations (replace a, remove c, add d)");
    }

    [Fact]
    public void ApplyPatch_ReplaceValue_ReturnsUpdatedDocument()
    {
        var json = Encoding.UTF8.GetBytes("""{"name":"Alice","age":30}""");
        var patch = Encoding.UTF8.GetBytes("""[{"op":"replace","path":"/age","value":31}]""");

        var result = NativeJsonDiff.ApplyPatch(json, patch);

        Assert.NotNull(result);
        Assert.Equal("Alice", result["name"]!.GetValue<string>());
        Assert.Equal(31, result["age"]!.GetValue<int>());
    }

    [Fact]
    public void ApplyPatch_AddField_ReturnsDocumentWithNewField()
    {
        var json = Encoding.UTF8.GetBytes("""{"name":"Alice"}""");
        var patch = Encoding.UTF8.GetBytes("""[{"op":"add","path":"/email","value":"a@b.com"}]""");

        var result = NativeJsonDiff.ApplyPatch(json, patch);

        Assert.NotNull(result);
        Assert.Equal("Alice", result["name"]!.GetValue<string>());
        Assert.Equal("a@b.com", result["email"]!.GetValue<string>());
    }

    [Fact]
    public void ApplyPatch_RemoveField_ReturnsDocumentWithoutField()
    {
        var json = Encoding.UTF8.GetBytes("""{"name":"Alice","age":30}""");
        var patch = Encoding.UTF8.GetBytes("""[{"op":"remove","path":"/age"}]""");

        var result = NativeJsonDiff.ApplyPatch(json, patch);

        Assert.NotNull(result);
        Assert.Equal("Alice", result["name"]!.GetValue<string>());
        Assert.Null(result["age"]);
    }

    [Fact]
    public void ApplyPatch_EmptyPatch_ReturnsOriginalDocument()
    {
        var json = Encoding.UTF8.GetBytes("""{"name":"Alice","age":30}""");
        var patch = Encoding.UTF8.GetBytes("""[]""");

        var result = NativeJsonDiff.ApplyPatch(json, patch);

        Assert.NotNull(result);
        Assert.Equal("Alice", result["name"]!.GetValue<string>());
        Assert.Equal(30, result["age"]!.GetValue<int>());
    }

    [Fact]
    public void ApplyPatch_NullInput_ReturnsNull()
    {
        var json = Encoding.UTF8.GetBytes("""{"name":"Alice"}""");
        var patch = Encoding.UTF8.GetBytes("""[{"op":"add","path":"/x","value":1}]""");

        Assert.Null(NativeJsonDiff.ApplyPatch(null!, patch));
        Assert.Null(NativeJsonDiff.ApplyPatch(json, null!));
        Assert.Null(NativeJsonDiff.ApplyPatch(Array.Empty<byte>(), patch));
        Assert.Null(NativeJsonDiff.ApplyPatch(json, Array.Empty<byte>()));
    }

    [Fact]
    public void ApplyPatch_RoundTrip_ComputeThenApply()
    {
        var oldJson = Encoding.UTF8.GetBytes("""{"name":"Alice","age":30}""");
        var newJson = Encoding.UTF8.GetBytes("""{"name":"Alice","age":31}""");

        var patch = NativeJsonDiff.ComputePatch(oldJson, newJson);
        Assert.NotNull(patch);

        var patchBytes = Encoding.UTF8.GetBytes(patch.ToJsonString());
        var result = NativeJsonDiff.ApplyPatch(oldJson, patchBytes);

        Assert.NotNull(result);
        Assert.Equal("Alice", result["name"]!.GetValue<string>());
        Assert.Equal(31, result["age"]!.GetValue<int>());
    }
}
