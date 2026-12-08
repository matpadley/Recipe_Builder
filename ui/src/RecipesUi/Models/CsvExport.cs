using System.Globalization;
using System.Text;

namespace RecipesUi.Models;

/// <summary>Builds RFC 4180 CSV text for the "Export" buttons.</summary>
public static class CsvExport
{
    public static string Build(IEnumerable<string> headers, IEnumerable<IEnumerable<object?>> rows)
    {
        var sb = new StringBuilder();
        sb.Append(string.Join(',', headers.Select(Escape))).Append("\r\n");
        foreach (var row in rows)
        {
            sb.Append(string.Join(',', row.Select(Escape))).Append("\r\n");
        }
        return sb.ToString();
    }

    private static string Escape(object? value)
    {
        var text = value switch
        {
            null => "",
            bool b => b ? "Yes" : "No",
            DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            DateTime dt => dt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? ""
        };

        // Guard against spreadsheet formula injection from user-entered text.
        if (value is string && text.Length > 0 && text[0] is '=' or '+' or '-' or '@')
        {
            text = "'" + text;
        }

        return text.IndexOfAny([',', '"', '\r', '\n']) >= 0
            ? "\"" + text.Replace("\"", "\"\"") + "\""
            : text;
    }
}
