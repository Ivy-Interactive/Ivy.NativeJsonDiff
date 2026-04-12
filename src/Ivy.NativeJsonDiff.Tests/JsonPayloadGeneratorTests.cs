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
        Assert.InRange(oldBytes.Length, 1_500_000, 3_000_000);
        Assert.InRange(newBytes.Length, 1_500_000, 3_000_000);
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

    [Fact]
    public void VeryLargeStateTree_UsesArithmeticFormulasMatchingRust()
    {
        var (oldBytes, _) = JsonPayloadGenerator.Generate("VeryLargeStateTree");
        var doc = JsonDocument.Parse(oldBytes);
        var departments = doc.RootElement.GetProperty("organization").GetProperty("departments");

        // Dept 0, Emp 0: salary = 75000 + ((0*37+0*13) % 50000) = 75000
        var dept0 = departments[0];
        var emp0 = dept0.GetProperty("employees")[0];
        Assert.Equal(75000, emp0.GetProperty("salary").GetInt32());

        // Dept 0, Emp 0, Skill 0: level = (0*3+0)%10+1 = 1, yearsExperience = (0*7+0)%20+1 = 1
        var skill0 = emp0.GetProperty("profile").GetProperty("skills")[0];
        Assert.Equal(1, skill0.GetProperty("level").GetInt32());
        Assert.Equal(1, skill0.GetProperty("yearsExperience").GetInt32());

        // Dept 5, Emp 3, Skill 2: level = (2*3+3)%10+1 = 10, yearsExperience = (2*7+5)%20+1 = 20
        var dept5 = departments[5];
        var emp3 = dept5.GetProperty("employees")[3];
        var skill2 = emp3.GetProperty("profile").GetProperty("skills")[2];
        Assert.Equal(10, skill2.GetProperty("level").GetInt32());
        Assert.Equal(20, skill2.GetProperty("yearsExperience").GetInt32());

        // Dept 5, Emp 3: salary = 75000 + ((5*37+3*13) % 50000) = 75000 + (224 % 50000) = 75224
        Assert.Equal(75224, emp3.GetProperty("salary").GetInt32());

        // Dept 0, Emp 0: performanceScore = ((0*17+0*23) % 500) / 100.0 = 0.0
        Assert.Equal(0.0, emp0.GetProperty("profile").GetProperty("metadata").GetProperty("performanceScore").GetDouble());
    }
}
