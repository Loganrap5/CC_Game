using System.Collections.Generic;
using UnityEngine;

public class Player : MonoBehaviour
{
    //Store player data here, avatar chosen, name etc

    public string name;
    public int playerIndex;

    public GameObject carriedItem = null;

    //What the carried dish was made with. carriedItem is just the prefab so this has to be stored on the player
    [HideInInspector] public List<ItemSO> carriedIngredients = new List<ItemSO>();

    public bool isHoldingDown = false;

    public PlayerMovement movement;

    //This is a start point for where items should be dropped and where the player is looking at.
    public Transform eyes;
    public float dropRange = 1f;

    [Header("Knife")]
    [Tooltip("The knife model on the players hand. Shows up only while holding a knife.")]
    public GameObject handKnife;

    private void Start()
    {
        movement = GetComponent<PlayerMovement>();
    }

    private void Update()
    {
        //Show the knife in the players hand only while they're holding one
        if (handKnife != null)
        {
            bool show = IsHoldingKnife();

            if (handKnife.activeSelf != show)
            {
                handKnife.SetActive(show);
            }
        }
    }

    //The item data of whatever the player is holding, or null if nothing
    public ItemSO CarriedItemData()
    {
        if (carriedItem == null) return null;

        Item item = carriedItem.GetComponent<Item>();

        if (item == null) return null;

        return item.itemData;
    }

    public bool IsHoldingKnife()
    {
        ItemSO data = CarriedItemData();

        return data != null && data.canCut;
    }

    public bool IsHoldingTool()
    {
        ItemSO data = CarriedItemData();

        return data != null && data.isTool;
    }

    public void DropItem()    // TODO -- Right now it just drops the first item in line in the inventory, or wont if its empty. will change later.
    {
        if (carriedItem == null) return;

        Ray r = new Ray(eyes.transform.position, eyes.transform.forward);
        if(Physics.Raycast(r, out RaycastHit hitinfo, dropRange))
        {
            Vector3 hitLoc = hitinfo.point;

            hitLoc.y = 0.5f;
            SpawnDroppedItem(hitLoc);
        }
        else
        {
            Vector3 playerForward = eyes.transform.position + eyes.transform.forward * dropRange;

            SpawnDroppedItem(playerForward);
        }
    }

    private void SpawnDroppedItem(Vector3 position)
    {
        GameObject dropped = Instantiate(carriedItem.gameObject, position, Quaternion.identity);

        //Keep what the dish was made with so its still the same when its picked back up
        Item droppedItem = dropped.GetComponent<Item>();

        if (droppedItem != null)
        {
            droppedItem.madeWith = new List<ItemSO>(carriedIngredients);
        }

        carriedItem = null;
        carriedIngredients = new List<ItemSO>();
    }
}
