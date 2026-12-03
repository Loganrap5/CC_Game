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

    private void Start()
    {
        movement = GetComponent<PlayerMovement>();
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
