using System.Collections.Generic;
using FMODUnity;
using UnityEngine;

public class PickupInteraction : Interaction
{
    //This class is for whenever you want an object to be picked up and stored.
    //Put this Class on along with Interactable.cs on the object.

    //Cooking station
    private CookingStation cookingStation;
    private int stationSlot = -1;

    //Grill
    private Grill grill;

    //Cutting board
    private CuttingBoard cuttingBoard;

    [Tooltip("On a cutting board: release faster than this to pick up. Hold longer to cut.")]
    public float tapTime = 0.35f;

    private Player holdingPlayer;
    private float holdTimer;
    private bool cuttingThroughBoard;

    //FMOD
    public EventReference itemPickup;

    public void SetCookingStation(CookingStation station, int slot)
    {
        cookingStation = station;
        stationSlot = slot;
    }

    public void SetGrill(Grill g)
    {
        grill = g;
    }

    public void SetCuttingBoard(CuttingBoard c)
    {
        cuttingBoard = c;
    }

    //Can only pick things up with empty hands.
    //If your carrying something the Interactor skips this and goes to the station behind it instead.
    public override bool CanInteract(Player player)
    {
        return player.carriedItem == null && base.CanInteract(player);
    }

    public override void StartInteraction(Player player)
    {
        //dont pick anything up if you already have something
        if (player.carriedItem != null)
            return;

        //If its on a cutting board and can still be cut, wait and see if its a tap (pick up) or a hold (cut)
        //Only happens while holding the knife, so with empty hands this always just picks the ingredient up
        if (cuttingBoard != null && cuttingBoard.CanCut && player.IsHoldingKnife())
        {
            holdingPlayer = player;
            holdTimer = 0f;
            cuttingThroughBoard = true;

            //Start the boards cut timer right away so it feels the same as holding the board itself
            cuttingBoard.interaction.StartInteraction(player);
            return;
        }

        PickUp(player);
    }

    public override void UpdateInteraction()
    {
        if (!cuttingThroughBoard || cuttingBoard == null)
            return;

        holdTimer += Time.deltaTime;

        //When the cut is done the board swaps this object out for the next stage (this one gets destroyed)
        cuttingBoard.interaction.UpdateInteraction();
    }

    public override void CancelInteraction()
    {
        if (!cuttingThroughBoard)
            return;

        cuttingThroughBoard = false;

        if (cuttingBoard != null)
        {
            cuttingBoard.interaction.CancelInteraction();
        }

        //Let go quick so it was a tap, pick it up at whatever stage its at
        if (holdTimer < tapTime && holdingPlayer != null)
        {
            PickUp(holdingPlayer);
        }
    }

    public override void CompleteInteraction()
    {
        //Not needed
    }

    private void PickUp(Player player)
    {
        if (player.carriedItem != null)
            return;

        Item item = GetComponent<Item>();

        if (item == null)
            return;

        //tell the cooking station to remove this ingredient.
        if (cookingStation != null && stationSlot >= 0)
            cookingStation.RemoveIngredientAt(stationSlot);

        //or if there is a grill present
        if (grill != null)
            grill.RemoveIngredient();

        if (cuttingBoard != null)
            cuttingBoard.RemoveIngredient();

        //get the prefab from the scriptable object
        player.carriedItem = item.itemData.obj;

        //Prefab cant hold what the dish was made with, so the player holds onto it
        player.carriedIngredients = new List<ItemSO>(item.madeWith);

        //FMOD
        RuntimeManager.PlayOneShot(itemPickup);

        //then get rid of the object
        Destroy(gameObject);
    }
}
