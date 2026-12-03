using RecipeIngredients.Models;
using RecipeIngredients.Services;

namespace RecipeIngredients.Endpoints;

public static class RecipeEndpoints
{
    public static void MapRecipeEndpoints(this IEndpointRouteBuilder api)
    {
        var recipes = api.MapGroup("/recipes");

        recipes.MapGet("/", (IRecipeStore store) => store.GetAllAsync());

        recipes.MapGet("/{id:int}", async (int id, IRecipeStore store) =>
            await store.GetAsync(id) is { } recipe ? Results.Ok(recipe) : Results.NotFound());

        recipes.MapPost("/", async (Recipe recipe, IRecipeStore store) =>
        {
            if (string.IsNullOrWhiteSpace(recipe.Title) || recipe.Ingredients.Count == 0 || recipe.Steps.Count == 0)
            {
                return Results.BadRequest("title, ingredients and steps are required");
            }

            await store.AddAsync(recipe);
            return Results.Created($"/api/recipes/{recipe.Id}", recipe);
        });

        recipes.MapPost("/generate", async (GenerateRecipeRequest request, IRecipeGenerator generator, ILogger<GenerateRecipeRequest> logger, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Type))
            {
                return Results.BadRequest("type is required");
            }

            logger.LogInformation("Generate recipe requested: type={Type}, servings={Servings}", request.Type, request.Servings);
            try
            {
                var recipe = await generator.GenerateAsync(request.Type.Trim(), request.Servings, ct);
                return Results.Created($"/api/recipes/{recipe.Id}", recipe);
            }
            catch (RecipeGenerationException ex) when (ex.NotConfigured)
            {
                logger.LogError(ex, "Recipe generation not configured");
                return Results.Problem(ex.Message, statusCode: StatusCodes.Status503ServiceUnavailable);
            }
            catch (RecipeGenerationException ex)
            {
                logger.LogError(ex, "Recipe generation failed: {Message}", ex.Message);
                return Results.Problem(ex.Message, statusCode: StatusCodes.Status502BadGateway);
            }
            catch (Anthropic.Exceptions.AnthropicApiException ex)
            {
                logger.LogError(ex, "Claude request failed: {Message}", ex.Message);
                return Results.Problem("Claude request failed: " + ex.Message, statusCode: StatusCodes.Status502BadGateway);
            }
        });

        // Applies an edit, e.g. a proposal from the chat endpoint the user accepted.
        recipes.MapPut("/{id:int}", async (int id, Recipe recipe, IRecipeStore store) =>
        {
            try
            {
                RecipeGenerator.ValidateRecipe(recipe);
            }
            catch (RecipeGenerationException ex)
            {
                return Results.BadRequest(ex.Message);
            }

            return await store.UpdateAsync(id, recipe) is { } saved ? Results.Ok(saved) : Results.NotFound();
        });

        // Chat about a saved recipe. A changed recipe is returned as a proposal and is not saved.
        recipes.MapPost("/{id:int}/chat", async (int id, ChatRequest request, IRecipeChat chat, ILogger<ChatRequest> logger, CancellationToken ct) =>
        {
            var turns = request.Messages?.Select(m => new ChatTurn(m.Role ?? "", m.Content ?? "")).ToList();
            if (RecipeChat.ValidateMessages(turns) is { } error)
            {
                return Results.BadRequest(error);
            }

            logger.LogInformation("Recipe chat: id={Id}, messages={Count}", id, turns!.Count);
            try
            {
                return await chat.ChatAsync(id, turns, ct) is { } result ? Results.Ok(result) : Results.NotFound();
            }
            catch (RecipeGenerationException ex) when (ex.NotConfigured)
            {
                logger.LogError(ex, "Recipe chat not configured");
                return Results.Problem(ex.Message, statusCode: StatusCodes.Status503ServiceUnavailable);
            }
            catch (RecipeGenerationException ex)
            {
                logger.LogError(ex, "Recipe chat failed: {Message}", ex.Message);
                return Results.Problem(ex.Message, statusCode: StatusCodes.Status502BadGateway);
            }
            catch (Anthropic.Exceptions.AnthropicApiException ex)
            {
                logger.LogError(ex, "Claude request failed: {Message}", ex.Message);
                return Results.Problem("Claude request failed: " + ex.Message, statusCode: StatusCodes.Status502BadGateway);
            }
        });

        recipes.MapDelete("/{id:int}", async (int id, IRecipeStore store) =>
            await store.DeleteAsync(id) ? Results.NoContent() : Results.NotFound());

        recipes.MapPut("/{id:int}/favourite", async (int id, FavouriteRequest request, IRecipeStore store) =>
        {
            if (await store.GetAsync(id) is null)
            {
                return Results.NotFound();
            }

            await store.SetFavouriteAsync(id, request.IsFavourite);
            return Results.NoContent();
        });

        // Same as the "I made this" button: deducts ingredients and records last used.
        recipes.MapPost("/{id:int}/made", async (int id, IRecipeStore store, IIngredientStore ingredientStore) =>
        {
            if (await store.GetAsync(id) is not { } recipe)
            {
                return Results.NotFound();
            }

            var lines = await ingredientStore.UseAsync(recipe.Ingredients);
            await store.MarkUsedAsync(id);
            return Results.Ok(lines);
        });
    }
}

public sealed record FavouriteRequest(bool IsFavourite);

public sealed record GenerateRecipeRequest(string Type, int? Servings = null);

public sealed record ChatMessage(string? Role, string? Content);

public sealed record ChatRequest(List<ChatMessage>? Messages);
