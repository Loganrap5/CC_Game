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

    //FMOD
    public EventReference placingSFX;
    public EventReference itemDrop;
}
