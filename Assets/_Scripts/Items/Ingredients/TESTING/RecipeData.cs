using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Cooking Recipes")]
public class RecipeData : ScriptableObject
{
    public string recipeName;

    public List<ItemSO> ingredients;

    [Tooltip("Without these on the table, the recipe never cooks (e.g. no bun = no burger). " +
             "Any version from the same stage list counts, so a burnt patty still counts as a patty.")]
    public List<ItemSO> requiredIngredients = new List<ItemSO>();

    [Tooltip("If true, required ingredients must be the exact version listed (a burnt patty would NOT count).")]
    public bool requireExactVersion = false;

    public ItemSO result;

    [Tooltip("Optional. What the customer has to be given, if its not the Result itself " +
             "(ex. Result = Raw Kebab, Served As = Cooked Kebab after grilling). Leave empty to serve the Result.")]
    public ItemSO servedAs;

    //What the customer needs to be handed for this recipe
    public ItemSO ServedItem
    {
        get
        {
            if (servedAs != null) return servedAs;

            return result;
        }
    }
}
