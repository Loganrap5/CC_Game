using System.Collections.Generic;
using UnityEngine;

public class Item : MonoBehaviour
{
    public ItemSO itemData;

    //Only used while playing. For a cooked dish its the ingredients it was actually made with
    [HideInInspector] public List<ItemSO> madeWith = new List<ItemSO>();
}
