using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Fryer : MonoBehaviour
{
    //One of these per basket. The basket and its knob each need Interactable.cs + PressInteraction.cs
    //Click the basket to put an ingredient in, or take it out (only while the basket is up).
    //Click the knob to lower the basket into the oil (starts cooking), click again to raise it (pauses).
    //Once its fully cooked a burn countdown starts. If it runs out the food is gone.

    [Header("Fryer Data")]
    [Tooltip("Stage lists for what can be fried, in order (ex. Raw Fries -> Cooked Fries). Only items in these lists can go in.")]
    public List<GrillData> data = new List<GrillData>();

    [Header("Parts")]
    public PressInteraction basketInteraction;
    public PressInteraction knobInteraction;
    public Transform basket;

    [Tooltip("Where the item sits in the basket. Make it a child of the basket so it moves with it.")]
    public Transform itemSpot;

    public Transform knob;

    [Header("Basket Movement")]
    [Tooltip("How far down the basket goes into the oil.")]
    public float lowerDistance = 0.3f;
    public float basketMoveSpeed = 1f;

    [Header("Knob")]
    public float knobTurnAngle = 180f;

    
    public Vector3 knobAxis = Vector3.forward;

    public float knobTurnSpeed = 6f;

    [Header("Burning")]
    public float burnTimeMultiplier = 2f;

    [Header("Progress Bar")]
    public Canvas canvas;
    public Image progressBar;

    [Tooltip("Item is in, basket is still up.")]
    public Color readyColor = Color.green;

    [Tooltip("Normal cooking.")]
    public Color cookingColor = Color.yellow;

    [Tooltip("Burn countdown starts this color...")]
    public Color burnWarningStartColor = Color.green;

    [Tooltip("...and fades to this as it runs out.")]
    public Color burnWarningEndColor = Color.red;

    [Tooltip("Food is gone.")]
    public Color burntColor = Color.red;

    //Whats in the basket
    private GrillData currentData;
    private int index;
    private GameObject displayItem;
    private bool hasItem = false;

    //Basket and cooking state
    private bool basketLowered = false;     //Knob says down (could still be moving)
    private bool inOil = false;             //Basket has actually reached the oil
    private bool burnPhase = false;         //Fully cooked, counting down to burning
    private bool isBurnt = false;

    private float timer;        //Time left in the current countdown
    private float phaseTime;    //Full length of the current countdown

    private Vector3 upPosition;
    private Quaternion knobStartRotation;
    private Coroutine basketRoutine;
    private Coroutine knobRoutine;


    
    private void Start()
    {
        upPosition = basket.localPosition;
        knobStartRotation = knob.localRotation;

        basketInteraction.OnComplete += BasketPressed;
        basketInteraction.canInteractCheck = CanUseBasket;

        knobInteraction.OnComplete += KnobPressed;
        knobInteraction.canInteractCheck = CanUseKnob;

        canvas.gameObject.SetActive(false);
    }

    private void Update()
    {
        //Only cooks while its actually in the oil
        if (!hasItem || !inOil || isBurnt) return;

        timer -= Time.deltaTime;

        progressBar.fillAmount = Mathf.Clamp01(timer / phaseTime);

        //Burn countdown fades from the start color to the end color as it runs out
        if (burnPhase)
        {
            progressBar.color = Color.Lerp(burnWarningEndColor, burnWarningStartColor, progressBar.fillAmount);
        }

        if (timer <= 0f)
        {
            if (burnPhase)
            {
                Burn();
            }
            else
            {
                FinishStage();
            }
        }
    }

    //BASKET

    private bool CanUseBasket(Player p)
    {
        if (basketLowered) return false;

        if (!hasItem)
        {
            return CanFry(p.CarriedItemData());
        }

        return p.carriedItem == null;
    }

    private void BasketPressed()
    {
        Player player = basketInteraction.player;

        if (player == null || basketLowered) return;

        if (!hasItem && player.carriedItem != null)
        {
            PutIn(player);
        }
        else if (hasItem && player.carriedItem == null)
        {
            TakeOut(player);
        }
    }

    private void PutIn(Player player)
    {
        ItemSO item = player.CarriedItemData();

        if (!FindStage(item, out GrillData foundData, out int foundIndex)) return;

        currentData = foundData;
        index = foundIndex;

        SpawnDisplayItem();

        hasItem = true;
        isBurnt = false;

        //Already fully cooked (like putting cooked fries back in) goes straight to the burn countdown
        if (IsLastStage())
        {
            StartBurnPhase();
        }
        else
        {
            StartCookPhase();
        }

        //Show the bar in green to say its ready to be lowered
        canvas.gameObject.SetActive(true);
        progressBar.fillAmount = 1f;
        progressBar.color = readyColor;

        //Remove from the players hands
        player.carriedItem = null;
        player.carriedIngredients = new List<ItemSO>();
    }

    private void TakeOut(Player player)
    {
        //Hand over whatever stage its at
        player.carriedItem = currentData.meatStages[index].obj;
        player.carriedIngredients = new List<ItemSO>();

        //Taking it out resets everything, putting it back in starts the timer fresh
        ResetFryer();
    }

    //KNOB

    private bool CanUseKnob(Player p)
    {
        return basketLowered || hasItem;
    }

    private void KnobPressed()
    {
        if (basketLowered)
        {
            RaiseBasket();
        }
        else if (hasItem)
        {
            LowerBasket();
        }

        //Empty basket thats already up - do nothing
    }

    private void LowerBasket()
    {
        basketLowered = true;

        MoveBasket(upPosition + Vector3.down * lowerDistance, true);
        TurnKnob(knobStartRotation * Quaternion.AngleAxis(knobTurnAngle, knobAxis));
    }

    private void RaiseBasket()
    {
        basketLowered = false;
        inOil = false;

        MoveBasket(upPosition, false);
        TurnKnob(knobStartRotation);

        //Bar goes away once its raised
        canvas.gameObject.SetActive(false);

        //Burnt food is already gone, so go back to how it was at the start
        if (isBurnt)
        {
            ResetFryer();
        }
    }

    //Called once the basket reaches the oil
    private void ReachedOil()
    {
        //Knob was flipped back up while it was still going down
        if (!basketLowered) return;

        inOil = true;

        canvas.gameObject.SetActive(true);
        progressBar.fillAmount = Mathf.Clamp01(timer / phaseTime);

        if (burnPhase)
        {
            progressBar.color = Color.Lerp(burnWarningEndColor, burnWarningStartColor, progressBar.fillAmount);
        }
        else
        {
            progressBar.color = cookingColor;
        }
    }

    //Cooking

    private void StartCookPhase()
    {
        burnPhase = false;
        phaseTime = currentData.timeToCook;
        timer = phaseTime;
    }

    private void StartBurnPhase()
    {
        burnPhase = true;
        phaseTime = currentData.timeToCook * burnTimeMultiplier;
        timer = phaseTime;
    }

    //Timer ran out, switch to next stage
    private void FinishStage()
    {
        index++;

        SpawnDisplayItem();

        //fully cooked now, start counting down to burning
        if (IsLastStage())
        {
            StartBurnPhase();
        }
        else
        {
            StartCookPhase();
            progressBar.color = cookingColor;
        }
    }

    //Stayed in too long, the food is gone
    private void Burn()
    {
        isBurnt = true;
        hasItem = false;

        if (displayItem != null)
        {
            Destroy(displayItem);
        }

        //all red until the basket is raised
        progressBar.fillAmount = 1f;
        progressBar.color = burntColor;
    }

    //Back to how the fryer was when the game started (basket position is handled by RaiseBasket)
    private void ResetFryer()
    {
        if (displayItem != null)
        {
            Destroy(displayItem);
        }

        displayItem = null;
        currentData = null;
        index = 0;

        hasItem = false;
        burnPhase = false;
        isBurnt = false;
        timer = 0f;

        canvas.gameObject.SetActive(false);
    }

    


    private bool CanFry(ItemSO item)
    {
        if (item == null || item.isTool) return false;

        return FindStage(item, out GrillData foundData, out int foundIndex);
    }

    //Finds which stage list the item is in and where
    private bool FindStage(ItemSO item, out GrillData foundData, out int foundIndex)
    {
        foundData = null;
        foundIndex = 0;

        if (item == null) return false;

        foreach (GrillData stageList in data)
        {
            if (stageList == null) continue;

            int i = stageList.meatStages.IndexOf(item);

            if (i != -1)
            {
                foundData = stageList;
                foundIndex = i;
                return true;
            }
        }

        return false;
    }

    private bool IsLastStage()
    {
        return index >= currentData.meatStages.Count - 1;
    }

    //This function will allow us to put the interactable item in, but only show the mesh. 
    //This is due to it being a simpler cook item type, as well as making it less buggy with
    //Multiple interactable items being close together. 
    private void SpawnDisplayItem()
    {
        if (displayItem != null)
        {
            Destroy(displayItem);
        }

        ItemSO stage = currentData.meatStages[index];

        if (stage == null || stage.obj == null) return;

        displayItem = Instantiate(stage.obj, itemSpot.position, itemSpot.rotation, itemSpot);

        //Cant be clicked or picked up by itself, the basket handles that
        foreach (Interactable interactable in displayItem.GetComponentsInChildren<Interactable>())
        {
            Destroy(interactable);
        }

        foreach (Interaction displayInteraction in displayItem.GetComponentsInChildren<Interaction>())
        {
            Destroy(displayInteraction);
        }

        //No colliders so nothing gets in the way of clicking the basket
        foreach (Collider col in displayItem.GetComponentsInChildren<Collider>())
        {
            col.enabled = false;
        }

        //Keep it from falling out of the basket
        foreach (Rigidbody rb in displayItem.GetComponentsInChildren<Rigidbody>())
        {
            rb.isKinematic = true;
        }
    }

    private void MoveBasket(Vector3 target, bool goingDown)
    {
        if (basketRoutine != null)
        {
            StopCoroutine(basketRoutine);
        }

        basketRoutine = StartCoroutine(MoveBasketRoutine(target, goingDown));
    }

    private IEnumerator MoveBasketRoutine(Vector3 target, bool goingDown)
    {
        while (Vector3.Distance(basket.localPosition, target) > 0.001f)
        {
            basket.localPosition = Vector3.MoveTowards(basket.localPosition, target, basketMoveSpeed * Time.deltaTime);

            yield return null;
        }

        basket.localPosition = target;

        if (goingDown)
        {
            ReachedOil();
        }
    }

    private void TurnKnob(Quaternion target)
    {
        if (knobRoutine != null)
        {
            StopCoroutine(knobRoutine);
        }

        knobRoutine = StartCoroutine(TurnKnobRoutine(target));
    }

    //Lerps so it starts fast and eases in at the end
    private IEnumerator TurnKnobRoutine(Quaternion target)
    {
        while (Quaternion.Angle(knob.localRotation, target) > 0.5f)
        {
            knob.localRotation = Quaternion.Lerp(knob.localRotation, target, knobTurnSpeed * Time.deltaTime);

            yield return null;
        }

        knob.localRotation = target;
    }

    private void OnDestroy()
    {
        if (basketInteraction != null)
        {
            basketInteraction.OnComplete -= BasketPressed;
        }

        if (knobInteraction != null)
        {
            knobInteraction.OnComplete -= KnobPressed;
        }
    }
}
