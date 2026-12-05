package it.davraf.nutrizionino.domain

import it.davraf.nutrizionino.Config

/** Quantità di un nutriente con la sua unità di misura. */
data class NutrientAmount(val quantity: Double, val unitId: String)

/** Nutrienti di un alimento, riferiti a [referenceQuantity] (di norma 100 g/ml). Chiave = id del nutriente. */
data class FoodNutrition(val referenceQuantity: Double, val nutrients: Map<String, NutrientAmount>)

/** Un ingrediente di ricetta: grammi e valori dell'alimento. */
data class IngredientInput(val grams: Double, val food: FoodNutrition)

/** Risultato del calcolo di una ricetta: peso totale e nutrienti sul peso totale. */
data class RecipeNutrition(val weightGrams: Double, val nutrients: Map<String, NutrientAmount>) {
    /** Valori riportati a 100 g di ricetta (vuoti se il peso è zero). */
    fun per100(): Map<String, NutrientAmount> {
        if (weightGrams <= 0.0) return emptyMap()
        return nutrients.mapValues { (_, v) -> v.copy(quantity = v.quantity * 100.0 / weightGrams) }
    }
}

object NutrientMath {

    /** Valore riportato ai grammi mangiati: valore × grammi / quantità di riferimento. */
    fun scale(value: Double, referenceQuantity: Double, grams: Double): Double =
        if (referenceQuantity <= 0.0) 0.0 else value * grams / referenceQuantity

    /**
     * Anteprima dei nutrienti di una ricetta: per ogni ingrediente il valore dell'alimento
     * (per [FoodNutrition.referenceQuantity], di norma 100) × grammi / riferimento, sommato.
     * Il peso della ricetta è la somma dei grammi degli ingredienti. Il server ricalcola comunque tutto.
     */
    fun recipe(ingredients: List<IngredientInput>): RecipeNutrition {
        val totals = LinkedHashMap<String, NutrientAmount>()
        var weight = 0.0
        for (ingredient in ingredients) {
            weight += ingredient.grams
            for ((nutrientId, amount) in ingredient.food.nutrients) {
                val part = scale(amount.quantity, ingredient.food.referenceQuantity, ingredient.grams)
                val current = totals[nutrientId]
                totals[nutrientId] = NutrientAmount((current?.quantity ?: 0.0) + part, current?.unitId ?: amount.unitId)
            }
        }
        return RecipeNutrition(weight, totals)
    }

    /** Kcal di [grams] di un alimento dalla riga "Energia"; se l'unità è kJ converte in kcal. */
    fun kcal(energyValue: Double, referenceQuantity: Double, unitAbbreviation: String?, grams: Double): Double {
        val scaled = scale(energyValue, referenceQuantity, grams)
        return if (unitAbbreviation.equals("kJ", ignoreCase = true)) scaled / Config.KJ_PER_KCAL else scaled
    }
}
