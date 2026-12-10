using Dr.NutrizioNino.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Dr.NutrizioNino.Api.Infrastructure;

/// <summary>
/// Aggiorna <see cref="ISyncTracked.UpdatedAt"/> prima di ogni salvataggio: sulle entità sincronizzate
/// aggiunte o modificate, e sul padre (alimento o ricetta) quando cambia una riga figlia (nutrienti,
/// supermercati, categorie, ingredienti). Così il pull incrementale del telefono vede ogni modifica.
/// Non copre ExecuteUpdate/ExecuteDelete: chi li usa su queste tabelle imposta UpdatedAt da sé.
/// </summary>
public sealed class SyncTimestampInterceptor : SaveChangesInterceptor
{
    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is DrNutrizioNinoContext context)
        {
            await StampAsync(context, cancellationToken).ConfigureAwait(false);
        }

        return await base.SavingChangesAsync(eventData, result, cancellationToken).ConfigureAwait(false);
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        if (eventData.Context is DrNutrizioNinoContext context)
        {
            StampAsync(context, CancellationToken.None).AsTask().GetAwaiter().GetResult();
        }

        return base.SavingChanges(eventData, result);
    }

    private static async ValueTask StampAsync(DrNutrizioNinoContext context, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var foodIds = new HashSet<Guid>();
        var recipeIds = new HashSet<Guid>();

        foreach (var entry in context.ChangeTracker.Entries().ToList())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
            {
                continue;
            }

            switch (entry.Entity)
            {
                case ISyncTracked tracked when entry.State is EntityState.Added or EntityState.Modified:
                    tracked.UpdatedAt = now;
                    break;
                case FoodNutrient fn:
                    foodIds.Add(fn.FoodId);
                    break;
                case FoodSupermarket fs:
                    foodIds.Add(fs.FoodId);
                    break;
                case FoodCategory fc:
                    foodIds.Add(fc.FoodId);
                    break;
                case RecipeIngredient ri:
                    recipeIds.Add(ri.RecipeId);
                    break;
                case RecipeNutrient rn:
                    recipeIds.Add(rn.RecipeId);
                    break;
                case PortionMeasure pm:
                    // Una misura cambia ciò che il telefono mostra dell'alimento o della ricetta
                    if (pm.FoodId is { } measureFoodId)
                    {
                        foodIds.Add(measureFoodId);
                    }

                    if (pm.RecipeId is { } measureRecipeId)
                    {
                        recipeIds.Add(measureRecipeId);
                    }

                    break;
            }
        }

        // Padri delle righe figlie modificate: se già tracciati basta il timestamp, altrimenti si caricano (tracciati)
        // e diventano Modified nello stesso salvataggio. Un padre appena cancellato fisicamente non c'è più: si salta.
        foreach (var id in foodIds)
        {
            await TouchAsync(context, context.Foods!, id, now, ct).ConfigureAwait(false);
        }

        foreach (var id in recipeIds)
        {
            await TouchAsync(context, context.Recipes!, id, now, ct).ConfigureAwait(false);
        }
    }

    private static async ValueTask TouchAsync<T>(DrNutrizioNinoContext context, DbSet<T> set, Guid id, DateTime now, CancellationToken ct)
        where T : class, ISyncTracked
    {
        var tracked = context.ChangeTracker.Entries<T>()
            .FirstOrDefault(e => Equals(e.Property("Id").CurrentValue, id));
        if (tracked is not null)
        {
            if (tracked.State is not EntityState.Deleted)
            {
                tracked.Entity.UpdatedAt = now;
            }

            return;
        }

        // Lettura del padre ignorando il filtro: anche un padre cancellato logicamente aggiorna il timestamp
        var parent = await set.IgnoreQueryFilters()
            .FirstOrDefaultAsync(e => EF.Property<Guid>(e, "Id") == id, ct)
            .ConfigureAwait(false);
        if (parent is not null)
        {
            parent.UpdatedAt = now;
        }
    }
}
