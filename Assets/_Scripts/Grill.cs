using UnityEngine;
//using UnityEngine.UIElements;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine.UI;
using FMODUnity;
using FMOD.Studio;

public class Grill : MonoBehaviour
{
    public Transform ingredientLoc;

    private PressInteraction interaction;

    private bool populated = false;
    private bool cooked = false;

    public GameObject spawnedObject;
    public ItemSO itemRef;

    public float timeToCount;
    private float startingTime;

    public int index = 0;

    public Image progressBar;
    public Canvas canvas;

    [Header("Meat Types and Stages")]
    public List<GrillData> data = new List<GrillData>();
    public GrillData currentGrillData;

    //What the item on the grill was made with (for crafted things like the kebab).
    //Plain meat just has an empty list.
    private List<ItemSO> madeWith = new List<ItemSO>();

    //FMOD
    [SerializeField] private EventReference cookingSFX;
    private EventInstance cookingInstance;
    [SerializeField] private EventReference cookingDone;




    //TODO - Determine when player picks up meat from grill it resets everything. 
    //TODO - After that make sure to reset grill.
    //TODO - Allow player to take meat off thats half cooked and continue to cook it. 


    //make it check index regardless because the itemso if starting at nothing will be 0 anyway. 

    private void Start()
    {
        interaction = GetComponent<PressInteraction>();

        interaction.OnComplete += PlaceItemOnGrill;

        //Only usable to place something on an empty grill. Empty hands go straight to the meat instead
        interaction.canInteractCheck = CanUseGrill;
    }

    private bool CanUseGrill(Player p)
    {
        //Tools like the knife cant go on the grill
        return p.carriedItem != null && !populated && !p.IsHoldingTool();
    }

    private void Update()
    {
        if(populated && !cooked)
        {
            timeToCount -= Time.deltaTime;

            progressBar.fillAmount = timeToCount / startingTime;

            if (timeToCount <= 0)
            {
                if (index < 3)
                {
                    SpawnNextMeatType();
                }
                else if(index == 3)
                {
                    //This is where it would be burnt stop here.
                    cooked = true;

                    //Reset timer
                    timeToCount = 0;

                    StopCookingSound();
                }
            }
        }

        
        
    }

    public void PlaceItemOnGrill()
    {
        if (populated) return;
        if (interaction.player.carriedItem == null) return;

        Debug.Log("Item placed");

        Item item = interaction.player.carriedItem.GetComponent<Item>();

        if (item == null)
            return;

        //Tools like the knife cant go on the grill
        if (item.itemData != null && item.itemData.isTool)
            return;

        //Spawn item on grill
        spawnedObject = Instantiate(item.itemData.obj, ingredientLoc.position, Quaternion.identity);

        //Remember what it was made with, and put it on the item sitting on the grill
        madeWith = new List<ItemSO>(interaction.player.carriedIngredients);
        ApplyMadeWith();

        //Prevent object from moving
        spawnedObject.GetComponent<Rigidbody>().isKinematic = true;

        //Assign reference
        itemRef = item.itemData;

        //FMOD
        RuntimeManager.PlayOneShot(itemRef.placingSFX);
        StartCookingSound();

        //Inside the ItemSO, set this Grill as its reference, so when it's picked up it can stop this grill from doing it's thing. 
        //itemRef.GetComponent<PickupInteraction>().SetGrill(this);

        PickupInteraction pickup = spawnedObject.GetComponent<PickupInteraction>();

        if (pickup != null)
            pickup.SetGrill(this);

        //Remove item from player inventory
        interaction.player.carriedItem = null;
        interaction.player.carriedIngredients = new List<ItemSO>();

        StartGrill();
    }

    public void StartGrill()
    {

        for (int i = 0; i < data.Count; i++)   //Check all meat data
        {
            foreach(ItemSO meatType in data[i].meatStages)
            {
                if(meatType == itemRef)
                {
                    //Set grill data so it knows what to switch next to
                    currentGrillData = data[i];

                    //Set correct index
                    index = meatType.index;


                }
            }
        }

        //Enable timer
        canvas.gameObject.SetActive(true);

        //Set timer based on meat data.
        timeToCount = currentGrillData.timeToCook;
        startingTime = timeToCount;

        populated = true;

    }

    public void SpawnNextMeatType()
    {
        index++;

        StartCookingSound();
        RuntimeManager.PlayOneShot(cookingDone);

        //Get rid of old temp meat
        Destroy(spawnedObject);

        //Spawn new temp of meat
        spawnedObject = Instantiate(currentGrillData.meatStages[index].obj, ingredientLoc.position, Quaternion.identity);

        //Keep what it was made with on the new stage too
        ApplyMadeWith();

        //Prevent object from moving
        spawnedObject.GetComponent<Rigidbody>().isKinematic = true; 

        PickupInteraction pickup = spawnedObject.GetComponent<PickupInteraction>();

        if (pickup != null)
            pickup.SetGrill(this);

        //Reset timer
        timeToCount = currentGrillData.timeToCook;
        startingTime = timeToCount;
    }

    public void RemoveIngredient()
    {
        Debug.Log("INGREDIENT REMOVED");

        StopCookingSound();

        //Reset timer
        timeToCount = 0;

        //Delete item
        Destroy(spawnedObject);

        //Unassign ItemSO reference
        itemRef = null;

        //Grill is empty, forget what was on it
        madeWith = new List<ItemSO>();

        //Reset index
        index = 0;

        populated = false;
        cooked = false;
        currentGrillData = null;

        //Remove timer
        canvas.gameObject.SetActive(false);
    }

    //Puts the saved ingredient list on whatever is sitting on the grill
    private void ApplyMadeWith()
    {
        if (spawnedObject == null) return;

        Item grillItem = spawnedObject.GetComponent<Item>();

        if (grillItem != null)
        {
            grillItem.madeWith = new List<ItemSO>(madeWith);
        }
    }

    private void OnDestroy()                        
    {
        if (interaction != null)
        {
            interaction.OnComplete -= PlaceItemOnGrill;
        }
    }

    private void StartCookingSound()
    {
        // Prevent multiple instances from playing
        cookingInstance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
        cookingInstance.release();

        cookingInstance = RuntimeManager.CreateInstance(cookingSFX);
        cookingInstance.start();
    }

    private void StopCookingSound()
    {
        if(cookingInstance.isValid())
        {
            cookingInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            cookingInstance.release();
        }
    }
}
