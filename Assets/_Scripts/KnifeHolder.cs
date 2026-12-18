using System.Collections.Generic;
using FMODUnity;
using UnityEngine;

public class KnifeHolder : MonoBehaviour
{
    //Knife block. Interact with empty hands to take a knife, interact while holding a knife to put it back.
    //Takes and returns knives from left to right.
    //Put this on the knife block along with Interactable.cs and PressInteraction.cs

    [Tooltip("The knife item the player gets (the Knife ItemSO).")]
    public ItemSO knifeItem;

    [Tooltip("The knife models sitting in the block, in order from left to right.")]
    public GameObject[] knifeSlots = new GameObject[2];

    //FMOD
    public EventReference takeSound;
    public EventReference returnSound;

    private PressInteraction interaction;

    private void Start()
    {
        interaction = GetComponent<PressInteraction>();

        interaction.OnComplete += UseHolder;

        //Tells the Interactor when the block can be used
        interaction.canInteractCheck = CanUseHolder;
    }

    //Empty hands - usable if theres a knife left to take
    //Holding a knife - usable if theres an empty slot to put it in
    //Holding anything else - not usable
    private bool CanUseHolder(Player p)
    {
        if (p.carriedItem == null)
        {
            return FirstFullSlot() != -1;
        }

        if (p.IsHoldingKnife())
        {
            return FirstEmptySlot() != -1;
        }

        return false;
    }

    private void UseHolder()
    {
        Player player = interaction.player;

        if (player == null) return;

        if (player.carriedItem == null)
        {
            TakeKnife(player);
        }
        else if (player.IsHoldingKnife())
        {
            ReturnKnife(player);
        }
    }

    private void TakeKnife(Player player)
    {
        int slot = FirstFullSlot();

        //No knives left
        if (slot == -1) return;

        if (knifeItem == null || knifeItem.obj == null)
        {
            Debug.LogError(gameObject.name + " needs a Knife Item with its Obj (prefab) set.");
            return;
        }

        //Hide that knife in the block
        knifeSlots[slot].SetActive(false);

        //Put the knife in the players hands
        player.carriedItem = knifeItem.obj;
        player.carriedIngredients = new List<ItemSO>();

        //FMOD
        if (!takeSound.IsNull)
        {
            RuntimeManager.PlayOneShot(takeSound);
        }
    }

    private void ReturnKnife(Player player)
    {
        int slot = FirstEmptySlot();

        //Block is already full
        if (slot == -1) return;

        //Show the knife back in the block
        knifeSlots[slot].SetActive(true);

        //Take it out of the players hands
        player.carriedItem = null;
        player.carriedIngredients = new List<ItemSO>();

        //FMOD
        if (!returnSound.IsNull)
        {
            RuntimeManager.PlayOneShot(returnSound);
        }
    }

    //First slot (left to right) that still has a knife in it, or -1 if none
    private int FirstFullSlot()
    {
        for (int i = 0; i < knifeSlots.Length; i++)
        {
            if (knifeSlots[i] != null && knifeSlots[i].activeSelf)
                return i;
        }

        return -1;
    }

    //First slot (left to right) thats empty, or -1 if the block is full
    private int FirstEmptySlot()
    {
        for (int i = 0; i < knifeSlots.Length; i++)
        {
            if (knifeSlots[i] != null && !knifeSlots[i].activeSelf)
                return i;
        }

        return -1;
    }

    private void OnDestroy()
    {
        if (interaction != null)
        {
            interaction.OnComplete -= UseHolder;
        }
    }
}
