using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CookingStation : MonoBehaviour
{
    private HoldInteraction interaction;
    public Player player;
    public List<RecipeData> recipes = new List<RecipeData>();
    public List<ItemSO> addedIngredients = new List<ItemSO>();

    //Holds the ingredient families and penalties. Finds it by itself if left empty.
    public GameManager gameManager;

    [Header("Recipe Matching")]
    [Tooltip("More incorrect ingredients than this and nothing gets cooked.")]
    public int maxIncorrectIngredients = 2;

    [Tooltip("If true, a wrong stage (burnt patty for cooked patty) counts toward the incorrect limit. " +
             "If false, only missing, extra or wrong ingredients count; wrong stages just lose points.")]
    public bool countWrongStageAsIncorrect = false;

    public float cookTime = 4f;

    [Header("Cooking Control")]
    [Tooltip("Optional. A separate object (with Interactable + HoldInteraction) the player holds to cook. " +
             "If set, the station's box only places ingredients. If empty, the box places and cooks.")]
    public HoldInteraction cookInteraction;

    //Locations for where the ingredients populate on the grill
    public Transform[] ingredientSpots = new Transform[4];

    private GameObject[] spawnedIngredients = new GameObject[4];

    private ItemSO[] ingredientSlots = new ItemSO[4];

    public Transform finishedFoodSpot;
    private GameObject finishedFood;

    [Header("Progress Bar")]
    public Image progressBar;
    public Canvas canvas;

    private void Start()
    {
        //Make the hidden lists match however many spots are set in the inspector
        spawnedIngredients = new GameObject[ingredientSpots.Length];
        ingredientSlots = new ItemSO[ingredientSpots.Length];

        if (gameManager == null)
            gameManager = FindFirstObjectByType<GameManager>();

        interaction = GetComponent<HoldInteraction>();
        interaction.OnComplete += AddCarriedItem;

        if (cookInteraction == null)
        {
            //One box does everything. Click to place, hold to cook.
            interaction.requiredTimeProvider = GetBoxHoldTime;
            interaction.canInteractCheck = CanUseBox;
        }
        else
        {
            //Box only places items, cook object is what you hold to cook.
            interaction.requiredTimeProvider = GetPlaceTime;
            interaction.canInteractCheck = IsCarryingSomething;

            cookInteraction.OnComplete += CookPressed;
            cookInteraction.requiredTimeProvider = GetCookTime;
            cookInteraction.canInteractCheck = HasEmptyHands;
        }

        //Bar starts hidden, same as the cutting board
        if (canvas != null)
        {
            canvas.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (canvas == null || progressBar == null) return;

        //Whichever hold does the cooking. The cook object if theres one, otherwise the box itself
        HoldInteraction cookHold = interaction;
        if (cookInteraction != null)
        {
            cookHold = cookInteraction;
        }

        //Only show while actually cooking. Placing is instant (0 time) so it never shows for that
        if (cookHold.interacting && cookHold.requiredTime > 0f)
        {
            canvas.gameObject.SetActive(true);

            progressBar.fillAmount = cookHold.timer / cookHold.requiredTime;
        }
        else
        {
            canvas.gameObject.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (interaction != null)
        {
            interaction.OnComplete -= AddCarriedItem;
        }

        if (cookInteraction != null)
        {
            cookInteraction.OnComplete -= CookPressed;
        }
    }

    //These get checked by the interactions when the player starts holding / looks at it
    private float GetBoxHoldTime(Player p)
    {
        //Placing is instant
        if (p.carriedItem != null) return 0f;

        return GetCookTime(p);
    }

    private float GetPlaceTime(Player p)
    {
        return 0f;
    }

    private float GetCookTime(Player p)
    {
        //Only takes time if the food is actually close enough to a recipe, otherwise it just fails right away
        if (TryFindRecipe(out RecipeData recipe)) return cookTime;

        return 0f;
    }

    private bool CanUseBox(Player p)
    {
        //Tools like the knife cant go on the station
        if (p.IsHoldingTool()) return false;

        return p.carriedItem != null || addedIngredients.Count > 0;
    }

    private bool IsCarryingSomething(Player p)
    {
        //Tools like the knife cant go on the station
        return p.carriedItem != null && !p.IsHoldingTool();
    }

    private bool HasEmptyHands(Player p)
    {
        return p.carriedItem == null;
    }

    private void CookPressed()
    {
        if (addedIngredients.Count > 0)
        {
            TryCook();
        }
        else
        {
            Debug.Log("Nothing on the station to cook.");
        }
    }

    public bool AddIngredient(ItemSO ingredient)
    {
        if (ingredient == null || ingredient.obj == null)
            return false;

        int slot = GetNextAvailableSpot();

        if (slot == -1)
        {
            Debug.Log("The grill is full!");
            return false;
        }

        if (ingredientSpots[slot] == null)
        {
            Debug.LogError($"Ingredient spot {slot} is not assigned!");
            return false;
        }

        GameObject spawned = Instantiate(ingredient.obj, ingredientSpots[slot].position, ingredientSpots[slot].rotation);

        spawned.transform.SetParent(ingredientSpots[slot], true);

        spawnedIngredients[slot] = spawned;
        ingredientSlots[slot] = ingredient;
        addedIngredients.Add(ingredient);

        //Connect the spawned ingredient to this station
        PickupInteraction pickup = spawned.GetComponent<PickupInteraction>();

        if (pickup != null)
        {
            pickup.SetCookingStation(this, slot);
        }
        else
        {
            Debug.LogWarning($"The prefab {ingredient.name} needs a PickupInteraction component.");
        }

        Debug.Log($"Added {ingredient.name} to grill slot {slot}.");

        return true;
    }

    private void AddCarriedItem()
    {
        if (interaction.player == null)
            return;

        if (interaction.player.carriedItem != null)
        {
            Item item = interaction.player.carriedItem.GetComponent<Item>();

            if (item == null)
                return;

            //Tools like the knife cant go on the station
            if (item.itemData != null && item.itemData.isTool)
                return;

            if (AddIngredient(item.itemData))
            {
                //Remove ingredient from player inventory
                interaction.player.carriedItem = null;
                interaction.player.carriedIngredients = new List<ItemSO>();
            }

            return;
        }

        //Empty hands on the box only cooks if there isnt a seperate cook object
        if (cookInteraction == null && addedIngredients.Count > 0)
        {
            TryCook();
        }
    }

    //Finds the recipe the ingredients are closest to, as long as there arent too many wrong ones.
    //Fewest mistakes wins, if its a tie then the higher score wins.
    private bool TryFindRecipe(out RecipeData bestRecipe)
    {
        bestRecipe = null;

        if (addedIngredients.Count == 0) return false;

        //Grab settings from the game manager, or use defaults if theres no game manager
        List<GrillData> families = null;
        float stagePenalty = 0.35f;
        float extraPenalty = 0.5f;

        if (gameManager != null)
        {
            families = gameManager.ingredientFamilies;
            stagePenalty = gameManager.stagePenalty;
            extraPenalty = gameManager.extraPenalty;
        }

        int bestIncorrect = int.MaxValue;
        float bestScore = -1f;

        foreach (RecipeData recipe in recipes)
        {
            if (recipe == null || recipe.result == null)
                continue;

            //Missing something important (like no bun) so this recipe cant be made at all
            if (!HasRequiredIngredients(recipe, families))
                continue;

            RecipeScorer.Result scoreResult = RecipeScorer.Evaluate(recipe.ingredients, addedIngredients, families, stagePenalty, extraPenalty);

            int incorrect = scoreResult.missing + scoreResult.extra;

            if (countWrongStageAsIncorrect)
            {
                incorrect += scoreResult.wrongStage;
            }

            if (incorrect > maxIncorrectIngredients)
                continue;

            bool fewerMistakes = incorrect < bestIncorrect;
            bool sameMistakesButBetter = incorrect == bestIncorrect && scoreResult.score > bestScore;

            if (fewerMistakes || sameMistakesButBetter)
            {
                bestIncorrect = incorrect;
                bestScore = scoreResult.score;
                bestRecipe = recipe;
            }
        }

        return bestRecipe != null;
    }

    //Checks that every required ingredient is on the station.
    //Each ingredient can only count once, so 2 required buns needs 2 buns.
    private bool HasRequiredIngredients(RecipeData recipe, List<GrillData> families)
    {
        if (recipe.requiredIngredients == null) return true;

        List<ItemSO> available = new List<ItemSO>(addedIngredients);

        foreach (ItemSO required in recipe.requiredIngredients)
        {
            if (required == null)
                continue;

            int match = available.IndexOf(required);

            //Not the exact one, check if a different version of it is there (burnt patty still counts as a patty)
            if (match == -1 && !recipe.requireExactVersion)
            {
                for (int i = 0; i < available.Count; i++)
                {
                    if (RecipeScorer.InSameFamily(required, available[i], families))
                    {
                        match = i;
                        break;
                    }
                }
            }

            if (match == -1) return false;

            available.RemoveAt(match);
        }

        return true;
    }

    private void TryCook()
    {
        if (finishedFood != null)
        {
            Debug.Log("Pick up the finished dish before cooking another.");
            return;
        }

        if (finishedFoodSpot == null)
        {
            Debug.LogError("Finished Food Spot is not assigned!");
            return;
        }

        if (!TryFindRecipe(out RecipeData recipe))
        {
            //Too far off from any recipe, nothing happens and ingredients stay on the station
            Debug.Log("Can't cook: a required ingredient is missing, or more than " + maxIncorrectIngredients + " ingredients are incorrect.");
            return;
        }

        ItemSO result = recipe.result;

        if (result.obj == null)
        {
            Debug.LogError("Recipe result prefab is missing: " + recipe.name);
            return;
        }

        //Always spawn the recipes model even if the ingredients were a little off
        finishedFood = Instantiate(result.obj, finishedFoodSpot.position, finishedFoodSpot.rotation);

        finishedFood.transform.SetParent(finishedFoodSpot, true);

        //Dish remembers what it was made with so the car can score it later
        Item dishItem = finishedFood.GetComponent<Item>();

        if (dishItem != null)
        {
            dishItem.madeWith = new List<ItemSO>(addedIngredients);
        }
        else
        {
            Debug.LogWarning(result.name + " prefab needs an Item component so it can be scored.");
        }

        //Clear all ingredients from the grill
        for (int i = 0; i < spawnedIngredients.Length; i++)
        {
            if (spawnedIngredients[i] != null)
                Destroy(spawnedIngredients[i]);

            spawnedIngredients[i] = null;
            ingredientSlots[i] = null;
        }

        addedIngredients.Clear();

        Debug.Log("Cooked " + recipe.name);
    }

    private int GetNextAvailableSpot()
    {
        for (int i = 0; i < ingredientSpots.Length; i++)
        {
            if (spawnedIngredients[i] == null)
                return i;
        }

        return -1;
    }

    public void RemoveIngredientAt(int slot)
    {
        if (slot < 0 || slot >= spawnedIngredients.Length)
            return;

        ItemSO ingredient = ingredientSlots[slot];

        if (ingredient != null)
        {
            //Remove only one occurrence, allowing duplicate ingredients.
            addedIngredients.Remove(ingredient);
        }

        //The pickup script destroys the actual GameObject.
        spawnedIngredients[slot] = null;
        ingredientSlots[slot] = null;

        Debug.Log($"Removed ingredient from grill slot {slot}.");
    }
}
