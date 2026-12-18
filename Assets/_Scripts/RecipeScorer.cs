using System.Collections.Generic;
using UnityEngine;

//Compares the ingredients a dish was made with against the ingredients that were wanted.
//
//Each wanted ingredient is worth the same amount (100 points / 4 ingredients = 25 each)
// - Exact ingredient                              -> full points for that ingredient
// - Same ingredient, wrong stage (burnt, raw etc)  -> partial points, loses stagePenalty per stage away
//                                                    and can't go higher than that items qualityCap
// - Missing                                       -> 0 for that ingredient
// - Any extra / wrong ingredients left over take away extraPenalty each
public static class RecipeScorer
{
    public struct Result
    {
        public float score;      //0 - 1
        public int exact;        //Perfect ingredients
        public int wrongStage;   //Right ingredient but wrong cook / cut stage
        public int missing;      //Wanted but not there
        public int extra;        //There but doesnt belong
    }

    public static Result Evaluate(List<ItemSO> wanted, List<ItemSO> given, List<GrillData> families, float stagePenalty, float extraPenalty)
    {
        Result result = new Result();

        //Copy the lists and skip any empty slots
        List<ItemSO> wantedList = new List<ItemSO>();

        if (wanted != null)
        {
            foreach (ItemSO w in wanted)
            {
                if (w != null) wantedList.Add(w);
            }
        }

        List<ItemSO> remaining = new List<ItemSO>();

        if (given != null)
        {
            foreach (ItemSO g in given)
            {
                if (g != null) remaining.Add(g);
            }
        }

        int slotCount = wantedList.Count;

        //Nothing was wanted so everything given is extra
        if (slotCount == 0)
        {
            result.extra = remaining.Count;
            return result;
        }

        float[] slotScores = new float[slotCount];
        bool[] filled = new bool[slotCount];

        //First pass - exact matches. Done first so a correct item never gets used up on a partial match.
        for (int i = 0; i < slotCount; i++)
        {
            int index = remaining.IndexOf(wantedList[i]);

            if (index == -1)
                continue;

            slotScores[i] = 1f;
            filled[i] = true;
            remaining.RemoveAt(index);
            result.exact++;
        }

        //Second pass - right ingredient but wrong stage (raw / burnt / wrong cut)
        for (int i = 0; i < slotCount; i++)
        {
            if (filled[i])
                continue;

            int bestIndex = -1;
            float bestScore = -1f;

            for (int g = 0; g < remaining.Count; g++)
            {
                if (!TryStageScore(wantedList[i], remaining[g], families, stagePenalty, out float stageScore))
                    continue;

                if (stageScore > bestScore)
                {
                    bestScore = stageScore;
                    bestIndex = g;
                }
            }

            if (bestIndex == -1)
                continue;

            slotScores[i] = bestScore;
            filled[i] = true;
            remaining.RemoveAt(bestIndex);
            result.wrongStage++;
        }

        result.missing = slotCount - result.exact - result.wrongStage;
        result.extra = remaining.Count;

        float total = 0f;

        foreach (float slotScore in slotScores)
        {
            total += slotScore;
        }

        //Whatever is left over didnt belong in the recipe
        total -= result.extra * extraPenalty;

        result.score = Mathf.Clamp01(total / slotCount);

        return result;
    }

    //Builds the list of what the customer wants. Starts with the recipe then swaps in the changes.
    //Each change replaces the recipe ingredient from the same stage list (Burnt_Patty replaces Cooked_Patty)
    //If a change doesnt match anything its added as an extra request.
    public static List<ItemSO> ApplyChanges(List<ItemSO> recipeIngredients, List<ItemSO> changes, List<GrillData> families)
    {
        List<ItemSO> result = new List<ItemSO>();

        if (recipeIngredients != null)
        {
            result = new List<ItemSO>(recipeIngredients);
        }

        if (changes == null) return result;

        bool[] replaced = new bool[result.Count];

        foreach (ItemSO change in changes)
        {
            if (change == null)
                continue;

            bool swapped = false;

            //Only the recipe's own ingredients can be swapped, not extras added on the end
            for (int i = 0; i < replaced.Length; i++)
            {
                if (replaced[i] || !InSameFamily(result[i], change, families))
                    continue;

                result[i] = change;
                replaced[i] = true;
                swapped = true;
                break;
            }

            if (!swapped)
            {
                result.Add(change);
            }
        }

        return result;
    }

    //True if both items are in the same stage list (like Patty and Burnt_Patty both being in GD_Burger)
    public static bool InSameFamily(ItemSO a, ItemSO b, List<GrillData> families)
    {
        if (a == null || b == null) return false;
        if (a == b) return true;
        if (families == null) return false;

        foreach (GrillData family in families)
        {
            if (family == null)
                continue;

            if (family.meatStages.Contains(a) && family.meatStages.Contains(b))
                return true;
        }

        return false;
    }

    private static bool TryStageScore(ItemSO wanted, ItemSO given, List<GrillData> families, float stagePenalty, out float score)
    {
        score = 0f;
        bool found = false;

        if (wanted == null || given == null || families == null) return false;

        //An item can be in more than one list so keep whichever is closest
        foreach (GrillData family in families)
        {
            if (family == null)
                continue;

            int wantedIndex = family.meatStages.IndexOf(wanted);
            int givenIndex = family.meatStages.IndexOf(given);

            if (wantedIndex == -1 || givenIndex == -1)
                continue;

            //Lose points for every stage away, then cap it (so raw / burnt cant score high)
            float stageScore = 1f - Mathf.Abs(wantedIndex - givenIndex) * stagePenalty;
            stageScore = Mathf.Clamp01(Mathf.Min(stageScore, given.qualityCap));

            if (!found || stageScore > score)
            {
                score = stageScore;
            }

            found = true;
        }

        return found;
    }
}
