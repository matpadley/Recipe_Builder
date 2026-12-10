# Recipes UI

Blazor Server front-end for this API, built as its own container (`recipe-ui` in the root `docker-compose.yml`).
The `home_app` shell reverse-proxies `/apps/recipes/**` and frames it under its own nav bar at `/recipes` to it (`Upstreams__recipes: http://web.local:9101` on the shell).

- Pages: saved recipes, recipe detail (with chat), ingredients, staples. Routes are relative to the `/apps/recipes` path base.
- Talks only to this API (`Services__Recipes__BaseUrl`, key from the shared `Api__Key` secret). It never holds the
  Anthropic key or the database connection string.
- With no BaseUrl it runs on in-memory demo data.

## Run locally
    dotnet run --project ui/src/RecipesUi        # http://localhost:9101/apps/recipes

Build from the real (non-symlinked) path if `~/GitHub` is a symlink, or Razor namespaces break.

## Docker
    docker compose up -d --build                  # API on 8090, UI on 9101

The UI image builds from `ui/` only; the API build ignores `ui/`.
