using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FMODUnity;

public class Car : MonoBehaviour
{
    //Order the car wants, GameManager picks one when the car spawns.
    [Tooltip("Overwritten by GameManager if it has Possible Orders.")]
    public CustomerOrder order = new CustomerOrder();

    [HideInInspector] public GameManager manager;   //Set by GameManager when the car spawns

    [Header("Reactions")]
    [Tooltip("If true, the customer takes the wrong dish (scores 0). If false, they refuse it.")]
    public bool acceptWrongDish = true;

    [Tooltip("Quality at or above this plays the happy animation.")]
    [Range(0f, 1f)] public float happyThreshold = 0.6f;

    public string happyTrigger = "Fulfilled";
    public string unhappyTrigger = "Fulfilled";     //Change once you have an unhappy animation

    public float lastScore;                         //0 - 1, just for debugging

    private PressInteraction interaction;

    private float carSpeed = 10f;

    public bool foodDelivered = false;

    //Set manually for now from NPC to car. for now
    public Animator animator;

    //FMOD
    [SerializeField] private EventReference carHonk;

    private void Start()
    {
        interaction = GetComponentInChildren<PressInteraction>();

        interaction.OnComplete += DeliverFood;

        //Only lets the player interact if they have food and havent already delivered
        interaction.canInteractCheck = CanTakeOrder;

        animator = GetComponentInChildren<Animator>();
    }

    private bool CanTakeOrder(Player p)
    {
        return p.carriedItem != null && !foodDelivered;
    }

    private void PlayCarHonk()
    {
        RuntimeManager.PlayOneShot(carHonk);
    }

    public void DeliverFood()
    {
        //Already got their food
        if (foodDelivered) return;

        Player player = interaction.player;

        if (player == null || player.carriedItem == null)
        {
            Debug.Log("No item held!");
            return;
        }

        Item carriedItem = player.carriedItem.GetComponent<Item>();

        if (carriedItem == null) return;

        //Check if its the right dish (burger for a burger order etc)
        bool rightDish = order != null && order.recipe != null && carriedItem.itemData == order.recipe.result;

        if (!rightDish && !acceptWrongDish)
        {
            Debug.Log("Carrying incorrect item!");
            return;
        }

        //Wrong dish gets 0, right dish gets scored on how close it is to what they wanted
        float quality = 0f;

        if (rightDish && manager != null)
        {
            List<ItemSO> wanted = order.GetWantedIngredients(manager.ingredientFamilies);

            quality = manager.ScoreDish(wanted, player.carriedIngredients);
        }

        lastScore = quality;

        //Remove item from inventory
        player.carriedItem = null;
        player.carriedIngredients = new List<ItemSO>();

        //Send the score to the game manager
        if (manager != null)
        {
            manager.RecordOrder(quality);
        }

        //Get car to leave - in this case setting foodDeliviered to true as GameManager handles the logic
        foodDelivered = true;

        //Happy or unhappy animation depending on the score
        string trigger = unhappyTrigger;

        if (quality >= happyThreshold)
        {
            trigger = happyTrigger;
        }

        if (animator != null && !string.IsNullOrEmpty(trigger))
        {
            animator.SetTrigger(trigger);
        }
    }


    public void MoveCar(Transform loc)
    {
        StartCoroutine(MoveCarForward(loc));
    }


    public IEnumerator MoveCarForward(Transform loc)
    {
        while(Vector3.Distance(this.transform.position, loc.position) > 0.01f)
        {
            //Move car slowly towards the windows position.
            transform.position = Vector3.MoveTowards(transform.position, loc.position, carSpeed * Time.deltaTime);

            yield return null;

        }

        //Set at the end to ensure correct placement.
        this.transform.position = loc.position;

        PlayCarHonk();
    }

    private void OnDestroy()
    {
        if (interaction != null)
        {
            interaction.OnComplete -= DeliverFood;
        }
    }

}
