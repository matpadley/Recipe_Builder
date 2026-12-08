using System.Net.Http.Json;

namespace RecipesUi.Clients;

public sealed record ShellNavOptions(Uri? BaseUrl);

public sealed record ShellApp(string Key, string Title, string Icon, string Href);

/// <summary>Reads the shell's app list so this UI can show the shared top bar. Failure just means no bar links.</summary>
public sealed class ShellNavClient(HttpClient http, ShellNavOptions options)
{
    private static IReadOnlyList<ShellApp> _cache = [];
    private static DateTime _fetchedAt = DateTime.MinValue;

    public async Task<IReadOnlyList<ShellApp>> GetAppsAsync()
    {
        if (options.BaseUrl is null) return [];
        if (DateTime.UtcNow - _fetchedAt < TimeSpan.FromSeconds(60)) return _cache;
        try
        {
            _cache = await http.GetFromJsonAsync<List<ShellApp>>(new Uri(options.BaseUrl, "apps.json")) ?? [];
            _fetchedAt = DateTime.UtcNow;
        }
        catch (Exception)
        {
            // Keep whatever we had; try again on the next request.
        }
        return _cache;
    }
}
