namespace RecipesUi.Models;

public enum MeasurementUnit { g, kg, ml, l, tsp, tbsp, cup, pcs }

public sealed class Ingredient
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Amount { get; set; }
    public MeasurementUnit Unit { get; set; }
    public int Available { get; set; } = 1;
    public bool Frozen { get; set; }
    public bool Canned { get; set; }
    public DateTime? CreatedAtUtc { get; set; }
}

public sealed class Staple
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public bool Available { get; set; } = true;
    public DateTime? CreatedAtUtc { get; set; }
}

public sealed class RecipeIngredient
{
    public string Name { get; set; } = "";
    public decimal? Amount { get; set; }
    public MeasurementUnit? Unit { get; set; }
    public string? Note { get; set; }
}

public sealed class Nutrition
{
    public int Kcal { get; set; }
    public decimal ProteinG { get; set; }
    public decimal CarbsG { get; set; }
}

public sealed class Recipe
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public int? Servings { get; set; }
    public int? PrepMinutes { get; set; }
    public int? CookMinutes { get; set; }
    public Nutrition? Nutrition { get; set; }
    public List<RecipeIngredient> Ingredients { get; set; } = [];
    public List<string> Steps { get; set; } = [];
    public List<string> Tags { get; set; } = [];
    public string? Notes { get; set; }
    public bool IsFavourite { get; set; }
    public DateTime? LastUsedUtc { get; set; }
}

public static class RecipeText
{
    public static string Quantity(RecipeIngredient i) =>
        i.Amount.HasValue ? $"{i.Amount:0.##}{(i.Unit.HasValue ? " " + i.Unit : "")}" : "";

    public static string Describe(RecipeIngredient i)
    {
        var q = Quantity(i);
        var text = q.Length > 0 ? $"{q} {i.Name}" : i.Name;
        return string.IsNullOrWhiteSpace(i.Note) ? text : $"{text}, {i.Note}";
    }
}

