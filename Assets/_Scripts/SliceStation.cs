using System.Collections.Generic;
using UnityEngine;

public class SliceStation : MonoBehaviour
{
    //Spot where the cut block (like the sliced cheese block) gets placed, then slices are taken out one at a time.
    //Click with the cut block to place it. Click with empty hands to take one slice. When its empty it takes a new block.
    //Put this on the spot along with Interactable.cs, PressInteraction.cs and one collider.
    //The block itself is a model already sitting in the scene (Slices Parent). Its slices just get turned on and off.

    [Tooltip("The cut block item that gets placed here (ex. Cheese Slices).")]
    public ItemSO block;

    [Tooltip("The single slice the player gets each time (ex. Cheese Slice).")]
    public ItemSO slice;

    [Tooltip("The block model on the station. Every child of this is one slice.")]
    public Transform slicesParent;

    [Tooltip("Start the game with a full block already on the station.")]
    public bool startFull = false;

    [Header("Slice Order")]
    [Tooltip("Slices are taken in order along this axis of the block. Cheese slices are lined up on X.")]
    public Vector3 sliceAxis = Vector3.right;

    [Tooltip("Start taking slices from the positive end of the axis instead of the negative end.")]
    public bool startFromPositiveEnd = false;

    private PressInteraction interaction;

    private List<GameObject> slices = new List<GameObject>();
    private int nextSlice = 0;      //Index of the next slice to take. Equal to slices.Count means empty.

    private void Start()
    {
        interaction = GetComponent<PressInteraction>();

        interaction.OnComplete += StationPressed;

        //Tells the Interactor when the station can be used
        interaction.canInteractCheck = CanUseStation;

        //Every child of the block model is one slice
        foreach (Transform child in slicesParent)
        {
            slices.Add(child.gameObject);
        }

        //Put them in order so they come off one end at a time
        slices.Sort(CompareSlices);

        if (startFull)
        {
            FillBlock();
        }
        else
        {
            EmptyBlock();
        }
    }

    private bool IsEmpty()
    {
        return nextSlice >= slices.Count;
    }

    //Empty + holding the cut block - place it
    //Has slices left + empty hands - take one
    //Anything else - not usable
    private bool CanUseStation(Player p)
    {
        if (IsEmpty())
        {
            return p.CarriedItemData() == block;
        }

        return p.carriedItem == null;
    }

    private void StationPressed()
    {
        Player player = interaction.player;

        if (player == null) return;

        if (IsEmpty() && player.CarriedItemData() == block)
        {
            //Remove from the players hands
            player.carriedItem = null;
            player.carriedIngredients = new List<ItemSO>();

            FillBlock();
        }
        else if (!IsEmpty() && player.carriedItem == null)
        {
            TakeSlice(player);
        }
    }

    private void TakeSlice(Player player)
    {
        if (slice == null || slice.obj == null)
        {
            Debug.LogError(gameObject.name + " has no Slice item (or its Obj prefab) set.");
            return;
        }

        //Hide the next slice on the block
        slices[nextSlice].SetActive(false);
        nextSlice++;

        //Give the player one slice
        player.carriedItem = slice.obj;
        player.carriedIngredients = new List<ItemSO>();
    }

    //Shows every slice, a fresh full block
    private void FillBlock()
    {
        foreach (GameObject s in slices)
        {
            s.SetActive(true);
        }

        nextSlice = 0;
    }

    //Hides every slice, nothing on the station
    private void EmptyBlock()
    {
        foreach (GameObject s in slices)
        {
            s.SetActive(false);
        }

        nextSlice = slices.Count;
    }

    private int CompareSlices(GameObject a, GameObject b)
    {
        float aPos = Vector3.Dot(a.transform.localPosition, sliceAxis);
        float bPos = Vector3.Dot(b.transform.localPosition, sliceAxis);

        if (startFromPositiveEnd)
        {
            return bPos.CompareTo(aPos);
        }

        return aPos.CompareTo(bPos);
    }

    private void OnDestroy()
    {
        if (interaction != null)
        {
            interaction.OnComplete -= StationPressed;
        }
    }
}
