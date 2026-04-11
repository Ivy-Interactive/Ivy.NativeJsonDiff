using System.Text;
using System.Text.Json;

namespace Ivy.NativeJsonDiff.Benchmarks.TestData;

public static class JsonPayloadGenerator
{
    public static (byte[] Old, byte[] New) Generate(string category) => category switch
    {
        "Small" => GenerateSmall(),
        "Medium" => GenerateMedium(),
        "Large" => GenerateLarge(),
        "DeepNested" => GenerateDeepNested(),
        "ArrayHeavy" => GenerateArrayHeavy(),
        _ => throw new ArgumentException($"Unknown category: {category}")
    };

    private static (byte[] Old, byte[] New) GenerateSmall()
    {
        var old = new Dictionary<string, object>();
        var @new = new Dictionary<string, object>();
        for (int i = 0; i < 10; i++)
        {
            old[$"field{i}"] = $"value{i}";
            @new[$"field{i}"] = i == 5 ? "changed" : $"value{i}";
        }

        return (Serialize(old), Serialize(@new));
    }

    private static (byte[] Old, byte[] New) GenerateMedium()
    {
        var old = new Dictionary<string, object>();
        var @new = new Dictionary<string, object>();
        for (int i = 0; i < 100; i++)
        {
            old[$"field{i}"] = $"value{i}";
            @new[$"field{i}"] = i % 10 == 0 ? "changed" : $"value{i}";
        }

        return (Serialize(old), Serialize(@new));
    }

    private static (byte[] Old, byte[] New) GenerateLarge()
    {
        var old = new Dictionary<string, object>();
        var @new = new Dictionary<string, object>();
        for (int i = 0; i < 1000; i++)
        {
            old[$"field{i}"] = $"value{i}_padding_{new string('x', 30)}";
            @new[$"field{i}"] = i % 10 == 0
                ? $"changed_{i}"
                : $"value{i}_padding_{new string('x', 30)}";
        }

        return (Serialize(old), Serialize(@new));
    }

    private static (byte[] Old, byte[] New) GenerateDeepNested()
    {
        static Dictionary<string, object> BuildNested(int depth, int value)
        {
            if (depth == 0)
                return new Dictionary<string, object> { ["leaf"] = value };

            return new Dictionary<string, object>
            {
                [$"level{depth}"] = BuildNested(depth - 1, value),
                [$"sibling{depth}"] = $"data{depth}"
            };
        }

        var old = BuildNested(10, 1);
        var @new = BuildNested(10, 2);

        return (Serialize(old), Serialize(@new));
    }

    private static (byte[] Old, byte[] New) GenerateArrayHeavy()
    {
        var oldItems = new List<object>();
        var newItems = new List<object>();
        for (int i = 0; i < 150; i++)
        {
            var item = new Dictionary<string, object>
            {
                ["id"] = i,
                ["name"] = $"item{i}",
                ["value"] = i * 10
            };
            oldItems.Add(item);

            if (i % 15 != 0) // Remove every 15th item
            {
                var newItem = new Dictionary<string, object>
                {
                    ["id"] = i,
                    ["name"] = i % 7 == 0 ? $"modified{i}" : $"item{i}",
                    ["value"] = i * 10
                };
                newItems.Add(newItem);
            }
        }

        // Add some new items
        for (int i = 150; i < 160; i++)
        {
            newItems.Add(new Dictionary<string, object>
            {
                ["id"] = i,
                ["name"] = $"new_item{i}",
                ["value"] = i * 10
            });
        }

        var old = new Dictionary<string, object> { ["items"] = oldItems };
        var @new = new Dictionary<string, object> { ["items"] = newItems };

        return (Serialize(old), Serialize(@new));
    }

    private static byte[] Serialize(object obj) =>
        Encoding.UTF8.GetBytes(JsonSerializer.Serialize(obj));
}
