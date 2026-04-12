using System.Text.Json;
using Ivy.NativeJsonDiff.Benchmarks.TestData;
using Xunit;

namespace Ivy.NativeJsonDiff.Tests;

public class JsonPayloadGeneratorTests
{
    [Theory]
    [InlineData("Small")]
    [InlineData("Medium")]
    [InlineData("Large")]
    [InlineData("DeepNested")]
    [InlineData("ArrayHeavy")]
    [InlineData("ApiResponse")]
    [InlineData("ConfigFile")]
    [InlineData("LargeStateTree")]
    [InlineData("VeryLargeStateTree")]
    public void Generate_ProducesValidJson(string category)
    {
        var (oldBytes, newBytes) = JsonPayloadGenerator.Generate(category);

        Assert.NotNull(oldBytes);
        Assert.NotNull(newBytes);
        Assert.NotEmpty(oldBytes);
        Assert.NotEmpty(newBytes);

        // Both must parse as valid JSON
        var oldDoc = JsonDocument.Parse(oldBytes);
        var newDoc = JsonDocument.Parse(newBytes);
        Assert.NotNull(oldDoc);
        Assert.NotNull(newDoc);
    }

    [Fact]
    public void Generate_ApiResponse_HasExpectedSize()
    {
        var (oldBytes, newBytes) = JsonPayloadGenerator.Generate("ApiResponse");
        // ~5KB expected
        Assert.InRange(oldBytes.Length, 1_000, 20_000);
        Assert.InRange(newBytes.Length, 1_000, 20_000);
    }

    [Fact]
    public void Generate_ConfigFile_HasExpectedSize()
    {
        var (oldBytes, newBytes) = JsonPayloadGenerator.Generate("ConfigFile");
        // ~2KB expected
        Assert.InRange(oldBytes.Length, 500, 10_000);
        Assert.InRange(newBytes.Length, 500, 10_000);
    }

    [Fact]
    public void Generate_LargeStateTree_HasExpectedSize()
    {
        var (oldBytes, newBytes) = JsonPayloadGenerator.Generate("LargeStateTree");
        // ~50KB expected
        Assert.InRange(oldBytes.Length, 20_000, 200_000);
        Assert.InRange(newBytes.Length, 20_000, 200_000);
    }

    [Fact]
    public void Generate_VeryLargeStateTree_HasExpectedSize()
    {
        var (oldBytes, newBytes) = JsonPayloadGenerator.Generate("VeryLargeStateTree");
        // ~2MB expected
        Assert.InRange(oldBytes.Length, 1_000_000, 5_000_000);
        Assert.InRange(newBytes.Length, 1_000_000, 5_000_000);
    }

    [Fact]
    public void Generate_OldAndNew_AreDifferent()
    {
        foreach (var category in JsonPayloadGenerator.AllCategories)
        {
            var (oldBytes, newBytes) = JsonPayloadGenerator.Generate(category);
            Assert.False(oldBytes.SequenceEqual(newBytes),
                $"Category '{category}' should produce different old and new payloads");
        }
    }

    [Fact]
    public void AllCategories_ContainsExpectedEntries()
    {
        Assert.Contains("Small", JsonPayloadGenerator.AllCategories);
        Assert.Contains("ApiResponse", JsonPayloadGenerator.AllCategories);
        Assert.Contains("ConfigFile", JsonPayloadGenerator.AllCategories);
        Assert.Contains("LargeStateTree", JsonPayloadGenerator.AllCategories);
        Assert.Contains("VeryLargeStateTree", JsonPayloadGenerator.AllCategories);
        Assert.Equal(9, JsonPayloadGenerator.AllCategories.Length);
    }

    [Fact]
    public void Generate_UnknownCategory_Throws()
    {
        Assert.Throws<ArgumentException>(() => JsonPayloadGenerator.Generate("Unknown"));
    }
}
