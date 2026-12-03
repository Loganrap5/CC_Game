using System.Collections.Generic;
using UnityEngine;

//What one customer asks for. A recipe plus any changes to it.
//Example: Nebula Burger Recipe with Burnt_Patty in changes = burger but burnt.
//This way one recipe covers every version of it, no extra recipe datas needed.
[System.Serializable]
public class CustomerOrder
{
    public RecipeData recipe;

    [Tooltip("Swaps for this order, e.g. Burnt_Patty for a burnt burger. Replaces the recipe ingredient " +
             "from the same stage list. Anything with no match is added as an extra request.")]
    public List<ItemSO> changes = new List<ItemSO>();

    //The full list of what the customer actually wants after the changes are swapped in
    public List<ItemSO> GetWantedIngredients(List<GrillData> families)
    {
        if (recipe == null)
        {
            return new List<ItemSO>();
        }

        return RecipeScorer.ApplyChanges(recipe.ingredients, changes, families);
    }

    //Readable version of the order for debug log testing
    public string Describe()
    {
        if (recipe == null) return "(no recipe)";

        string name = recipe.recipeName;

        if (string.IsNullOrEmpty(name))
        {
            name = recipe.name;
        }

        if (changes == null || changes.Count == 0) return name;

        List<string> changeNames = new List<string>();

        foreach (ItemSO change in changes)
        {
            if (change != null)
            {
                changeNames.Add(change.name);
            }
        }

        return name + " with " + string.Join(", ", changeNames);
    }
}
