using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using RecipesUi.Models;

namespace RecipesUi.Clients;

/// <summary>JSON settings shared by all service clients (camelCase, string enums).</summary>
internal static class ServiceJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    public static async Task<T?> ReadAsync<T>(this HttpResponseMessage response, CancellationToken ct)
    {
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(Options, ct);
    }

    public static Task<HttpResponseMessage> SendJsonAsync<T>(this HttpClient http, HttpMethod method, string url, T body, CancellationToken ct) =>
        http.SendAsync(new HttpRequestMessage(method, url) { Content = JsonContent.Create(body, options: Options) }, ct);

    public static void Ok(this HttpResponseMessage response) => response.EnsureSuccessStatusCode();
}

public sealed class HttpPantryClient(HttpClient http) : IPantryClient
{
    public async Task<IReadOnlyList<Ingredient>> GetIngredientsAsync(CancellationToken ct = default)
    {
        using var response = await http.GetAsync("api/ingredients", ct);
        return (await response.ReadAsync<List<Ingredient>>(ct) ?? []).OrderBy(i => i.Name).ToList();
    }

    public async Task SaveIngredientAsync(Ingredient ingredient, CancellationToken ct = default)
    {
        using var response = ingredient.Id == 0
            ? await http.SendJsonAsync(HttpMethod.Post, "api/ingredients", ingredient, ct)
            : await http.SendJsonAsync(HttpMethod.Put, $"api/ingredients/{ingredient.Id}", ingredient, ct);
        response.Ok();
    }

    public async Task DeleteIngredientAsync(int id, CancellationToken ct = default)
    {
        using var response = await http.DeleteAsync($"api/ingredients/{id}", ct);
        response.Ok();
    }

    public async Task<IReadOnlyList<Staple>> GetStaplesAsync(CancellationToken ct = default)
    {
        using var response = await http.GetAsync("api/staples", ct);
        return (await response.ReadAsync<List<Staple>>(ct) ?? []).OrderBy(s => s.Name).ToList();
    }

    public async Task SaveStapleAsync(Staple staple, CancellationToken ct = default)
    {
        using var response = staple.Id == 0
            ? await http.SendJsonAsync(HttpMethod.Post, "api/staples", staple, ct)
            : await http.SendJsonAsync(HttpMethod.Put, $"api/staples/{staple.Id}", staple, ct);
        response.Ok();
    }

    public async Task DeleteStapleAsync(int id, CancellationToken ct = default)
    {
        using var response = await http.DeleteAsync($"api/staples/{id}", ct);
        response.Ok();
    }
}

public sealed class HttpRecipeClient(HttpClient http) : IRecipeClient
{
    public async Task<IReadOnlyList<Recipe>> ListAsync(CancellationToken ct = default)
    {
        using var response = await http.GetAsync("api/recipes", ct);
        return (await response.ReadAsync<List<Recipe>>(ct) ?? []).OrderBy(r => r.Title).ToList();
    }

    public async Task<Recipe?> GetAsync(int id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"api/recipes/{id}", ct);
        return response.StatusCode == HttpStatusCode.NotFound ? null : await response.ReadAsync<Recipe>(ct);
    }

    public async Task CreateAsync(Recipe recipe, CancellationToken ct = default)
    {
        using var response = await http.SendJsonAsync(HttpMethod.Post, "api/recipes", recipe, ct);
        response.Ok();
    }

    public async Task<Recipe> GenerateAsync(string type, CancellationToken ct = default)
    {
        using var response = await http.SendJsonAsync(HttpMethod.Post, "api/recipes/generate", new { type }, ct);
        return await response.ReadAsync<Recipe>(ct) ?? throw new InvalidOperationException("The service returned no recipe.");
    }

    public async Task SetFavouriteAsync(int id, bool favourite, CancellationToken ct = default)
    {
        using var response = await http.SendJsonAsync(HttpMethod.Put, $"api/recipes/{id}/favourite", new { isFavourite = favourite }, ct);
        response.Ok();
    }

    public async Task MarkMadeAsync(int id, CancellationToken ct = default)
    {
        using var response = await http.PostAsync($"api/recipes/{id}/made", null, ct);
        response.Ok();
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        using var response = await http.DeleteAsync($"api/recipes/{id}", ct);
        response.Ok();
    }
}

