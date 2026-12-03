using System.Text.Json;
using System.Text.Json.Serialization;

namespace RecipesUi.Models;

/// <summary>JSON export/import. Files are an envelope: { kind, version, exportedAtUtc, items: [...] }.</summary>
public static class JsonTransfer
{
    public const int MaxFileBytes = 5 * 1024 * 1024;

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    private sealed class Envelope<T>
    {
        public string Kind { get; set; } = "";
        public int Version { get; set; } = 1;
        public DateTime ExportedAtUtc { get; set; }
        public List<T> Items { get; set; } = [];
    }

    public static string Export<T>(string kind, IEnumerable<T> items) =>
        JsonSerializer.Serialize(new Envelope<T> { Kind = kind, ExportedAtUtc = DateTime.UtcNow, Items = items.ToList() }, Options);

    /// <summary>Reads an export file. A bare JSON array is accepted too. Throws <see cref="FormatException"/> with a user-readable message.</summary>
    public static List<T> Import<T>(string kind, string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            JsonElement items;

            if (root.ValueKind == JsonValueKind.Array)
            {
                items = root;
            }
            else if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("items", out items) && items.ValueKind == JsonValueKind.Array)
            {
                if (root.TryGetProperty("kind", out var k) && k.ValueKind == JsonValueKind.String
                    && !string.Equals(k.GetString(), kind, StringComparison.OrdinalIgnoreCase))
                {
                    throw new FormatException($"This file contains \"{k.GetString()}\" data, but this page imports \"{kind}\".");
                }
            }
            else
            {
                throw new FormatException("Unrecognised file. Expected an export from this app (an object with an \"items\" list).");
            }

            return items.Deserialize<List<T>>(Options) ?? [];
        }
        catch (JsonException ex)
        {
            throw new FormatException($"The file is not valid {kind} JSON: {ex.Message}");
        }
    }
}

public sealed record ImportResult(int Added, int Skipped, int Failed, string? FirstError = null)
{
    public string Summary
    {
        get
        {
            var parts = new List<string> { $"Imported {Added}" };
            if (Skipped > 0) parts.Add($"skipped {Skipped} (already exist)");
            if (Failed > 0) parts.Add($"{Failed} failed{(FirstError is null ? "" : $": {FirstError}")}");
            return string.Join(", ", parts) + ".";
        }
    }

    /// <summary>Runs <paramref name="importOne"/> per item; it returns true if added, false if skipped. Errors are counted, not thrown.</summary>
    public static async Task<ImportResult> RunAsync<T>(IEnumerable<T> items, Func<T, Task<bool>> importOne)
    {
        int added = 0, skipped = 0, failed = 0;
        string? firstError = null;
        foreach (var item in items)
        {
            try
            {
                if (await importOne(item)) added++; else skipped++;
            }
            catch (Exception ex)
            {
                failed++;
                firstError ??= ex.Message;
            }
        }
        return new ImportResult(added, skipped, failed, firstError);
    }
}
