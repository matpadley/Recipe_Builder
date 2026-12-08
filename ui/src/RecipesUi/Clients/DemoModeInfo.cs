namespace RecipesUi.Clients;

/// <summary>Names of the services currently running on built-in demo data (no URL configured), plus per-service configuration problems (e.g. missing API key).</summary>
public sealed record DemoModeInfo(IReadOnlyList<string> Services, IReadOnlyDictionary<string, string> Problems);
