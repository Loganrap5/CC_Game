using UnityEngine;
using FMODUnity;

[CreateAssetMenu(fileName = "Create Item", menuName = "Item")]
public class ItemSO : ScriptableObject
{
    public string itemName;
    public GameObject obj;

    public int index;

    [Header("Scoring")]
    [Tooltip("Best score this item can earn when it's NOT the exact stage a recipe wants. " +
             "Leave at 1 for normal stages; set burnt/ruined stages low (ex. 0.2).")]
    [Range(0f, 1f)] public float qualityCap = 1f;

    [Header("Tools")]
    [Tooltip("Tools (like the knife) cant be put on stations or given to customers.")]
    public bool isTool = false;

    [Tooltip("Holding this lets the player cut on the cutting board.")]
    public bool canCut = false;

    //FMOD
    public EventReference placingSFX;
    public EventReference itemDrop;
}
