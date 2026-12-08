using RecipesUi.Clients;
using RecipesUi.Components;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

// Docker secrets: a file named e.g. Services__Recipes__ApiKey becomes Services:Recipes:ApiKey.
builder.Configuration.AddKeyPerFile("/run/secrets/", optional: true);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddMudServices();

// The UI only talks to the Recipes API (Services:Recipes:BaseUrl + ApiKey). The Claude key and the database
// connection string belong to the recipes service, never to this UI.
// With no BaseUrl the UI falls back to in-memory demo data. A misconfigured service never stops startup;
// the UI shows the problem on its pages instead.
var demo = new List<string>();
var problems = new Dictionary<string, string>();

void AddRecipes()
{
    const string name = "Recipes";
    void Fallback()
    {
        builder.Services.AddSingleton<IPantryClient, FakePantryClient>();
        builder.Services.AddSingleton<IRecipeClient, FakeRecipeClient>();
    }

    var baseUrl = builder.Configuration[$"Services:{name}:BaseUrl"];
    if (string.IsNullOrWhiteSpace(baseUrl)) { demo.Add(name); Fallback(); return; }

    var apiKey = builder.Configuration[$"Services:{name}:ApiKey"];
    if (string.IsNullOrWhiteSpace(apiKey))
    {
        problems[name] = $"The API key for the {name} service is missing. Set Services:{name}:ApiKey (env var Services__{name}__ApiKey, or a Docker secret of that name) and restart the app.";
        Fallback();
        return;
    }

    if (!Uri.TryCreate(baseUrl.TrimEnd('/') + "/", UriKind.Absolute, out var baseUri))
    {
        problems[name] = $"Services:{name}:BaseUrl (\"{baseUrl}\") is not a valid URL. Fix it and restart the app.";
        Fallback();
        return;
    }

    void Configure(HttpClient http, int timeoutSeconds)
    {
        http.BaseAddress = baseUri;
        http.DefaultRequestHeaders.Add("X-Api-Key", apiKey);
        http.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
    }

    builder.Services.AddHttpClient<IPantryClient, HttpPantryClient>(http => Configure(http, 15));
    // Recipe generation calls Claude server-side and can take a while.
    builder.Services.AddHttpClient<IRecipeClient, HttpRecipeClient>(http => Configure(http, 120));
}

AddRecipes();
builder.Services.AddSingleton(new DemoModeInfo(demo, problems));

// Optional: the shell publishes the app list at {Shell:Url}/apps.json so every UI shows the same top bar.
var shellUrl = builder.Configuration["Shell:Url"];
builder.Services.AddSingleton(new ShellNavOptions(Uri.TryCreate(shellUrl?.TrimEnd('/') + "/", UriKind.Absolute, out var shell) ? shell : null));
builder.Services.AddHttpClient<ShellNavClient>(http => http.Timeout = TimeSpan.FromSeconds(3));

var app = builder.Build();

// The shell proxies /recipes/** here, so the whole UI lives under this path base.
var pathBase = builder.Configuration["PathBase"];
if (!string.IsNullOrEmpty(pathBase)) app.UsePathBase(pathBase);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseRouting();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapGet("/health", () => Results.Ok("ok"));
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
