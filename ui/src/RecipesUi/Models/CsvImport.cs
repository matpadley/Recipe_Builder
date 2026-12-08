using System.Globalization;
using System.Text;

namespace RecipesUi.Models;

/// <summary>One data row of an imported CSV, addressed by (case-insensitive) column name.</summary>
public sealed class CsvRow(int number, Dictionary<string, string> cells)
{
    /// <summary>1-based row number in the file, counting the header as row 1.</summary>
    public int Number { get; } = number;

    public string? Text(params string[] names)
    {
        foreach (var n in names)
        {
            if (cells.TryGetValue(n, out var v) && !string.IsNullOrWhiteSpace(v)) return v.Trim();
        }
        return null;
    }

    public string Required(params string[] names) =>
        Text(names) ?? throw Fail($"missing {names[0]}");

    public decimal Decimal(string name, decimal? fallback = null) =>
        Text(name) is { } s
            ? decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : throw Fail($"{name} \"{s}\" is not a number")
            : fallback ?? throw Fail($"missing {name}");

    public int Int(string name, int? fallback = null) =>
        Text(name) is { } s
            ? int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) ? i : throw Fail($"{name} \"{s}\" is not a whole number")
            : fallback ?? throw Fail($"missing {name}");

    public bool Bool(string name, bool fallback = false) =>
        Text(name)?.ToLowerInvariant() switch
        {
            null => fallback,
            "yes" or "true" or "1" or "y" => true,
            "no" or "false" or "0" or "n" => false,
            var other => throw Fail($"{name} \"{other}\" should be Yes or No"),
        };

    public TEnum Enum<TEnum>(string name) where TEnum : struct, Enum =>
        Text(name) is { } s
            ? System.Enum.TryParse<TEnum>(s, true, out var e) && System.Enum.IsDefined(e) ? e : throw Fail($"{name} \"{s}\" is not one of {string.Join(", ", System.Enum.GetNames<TEnum>())}")
            : throw Fail($"missing {name}");

    public DateOnly Date(string name) =>
        Text(name) is { } s
            ? DateOnly.TryParse(s, CultureInfo.InvariantCulture, out var d) ? d : throw Fail($"{name} \"{s}\" is not a date (use yyyy-MM-dd)")
            : throw Fail($"missing {name}");

    private FormatException Fail(string message) => new($"Row {Number}: {message}.");
}

public static class CsvImport
{
    /// <summary>Parses CSV text with a header row. Blank lines are ignored. Throws <see cref="FormatException"/>.</summary>
    public static List<CsvRow> Parse(string text)
    {
        var records = Records(text.TrimStart('﻿'));
        if (records.Count == 0) throw new FormatException("The CSV file is empty.");

        var headers = records[0].Select(h => h.Trim()).ToList();
        if (headers.Any(h => h.Length == 0) || headers.Distinct(StringComparer.OrdinalIgnoreCase).Count() != headers.Count)
            throw new FormatException("The CSV header row has blank or duplicate column names.");

        var rows = new List<CsvRow>();
        for (var r = 1; r < records.Count; r++)
        {
            var cells = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var c = 0; c < headers.Count; c++)
                cells[headers[c]] = c < records[r].Count ? Unprotect(records[r][c]) : "";
            rows.Add(new CsvRow(r + 1, cells));
        }
        return rows;
    }

    /// <summary>Undoes the leading ' that CsvExport adds to text starting with = + - @.</summary>
    private static string Unprotect(string v) =>
        v.Length > 1 && v[0] == '\'' && v[1] is '=' or '+' or '-' or '@' ? v[1..] : v;

    private static List<List<string>> Records(string text)
    {
        var records = new List<List<string>>();
        var row = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;
        var any = false; // the current line has content

        void EndCell() { row.Add(cell.ToString()); cell.Clear(); }
        void EndRow()
        {
            EndCell();
            if (any) records.Add(row);
            row = [];
            any = false;
        }

        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (quoted)
            {
                if (ch == '"' && i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                else if (ch == '"') quoted = false;
                else cell.Append(ch);
            }
            else if (ch == '"') { quoted = true; any = true; }
            else if (ch == ',') { EndCell(); any = true; }
            else if (ch == '\r') { }
            else if (ch == '\n') EndRow();
            else { cell.Append(ch); any = true; }
        }
        if (quoted) throw new FormatException("The CSV file has an unclosed quote.");
        if (any || cell.Length > 0) EndRow();
        return records;
    }
}
