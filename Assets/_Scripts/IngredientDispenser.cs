using System.Collections.Generic;
using FMODUnity;
using UnityEngine;

public class IngredientDispenser : MonoBehaviour
{
    //Click the station and it puts its ingredient in your hands. Never runs out.
    //Put this on the station along with Interactable.cs and PressInteraction.cs

    public ItemSO ingredient;

    //FMOD
    public EventReference itemPickup;

    private PressInteraction interaction;

    private void Start()
    {
        interaction = GetComponent<PressInteraction>();

        interaction.OnComplete += GiveIngredient;

        //Only usable with empty hands
        interaction.canInteractCheck = HasEmptyHands;
    }

    private bool HasEmptyHands(Player p)
    {
        return p.carriedItem == null;
    }

    private void GiveIngredient()
    {
        Player player = interaction.player;

        //Already holding something
        if (player == null || player.carriedItem != null) return;

        //Put the ingredient in the players hands
        player.carriedItem = ingredient.obj;
        player.carriedIngredients = new List<ItemSO>();

        //FMOD
        RuntimeManager.PlayOneShot(itemPickup);
    }

    private void OnDestroy()
    {
        if (interaction != null)
        {
            interaction.OnComplete -= GiveIngredient;
        }
    }
}
