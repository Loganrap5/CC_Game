using UnityEngine;

public class HoldInteraction : Interaction
{
    //This class is important because lots of interactions will be done by holding down. 
    //Put this Class on along with Interactable.cs on the object. 

    public float requiredTime;

    public float timer;
    public Player player;
    public bool interacting;

    //Optional. Lets the station decide how long to hold right when the player starts holding
    //(instant when placing an ingredient, longer when cooking)
    public System.Func<Player, float> requiredTimeProvider;

    //Only the cutting board turns this on (CuttingBoard.cs does it in Start).
    //Doors, the cooking station etc. leave it off so the player doesnt do the chopping animation.
    [Tooltip("Plays the player's chopping animation while holding. The cutting board turns this on by itself.")]
    public bool playChopAnimation = false;

    public override void StartInteraction(Player _player)
    {
        this.player = _player;

        if (requiredTimeProvider != null)
        {
            requiredTime = requiredTimeProvider(_player);
        }

        timer = 0f;
        interacting = true;

        player.isHoldingDown = true;

        if (playChopAnimation)
        {
            player.movement.animator.SetBool("Holding", true);
        }
    }

    public override void UpdateInteraction()
    {
        if (!interacting)
            return;

        timer += Time.deltaTime;

        Debug.Log("Timer: " + timer + " / Required: " + requiredTime);

        float progress = timer / requiredTime;

        //progress bar will go here
        //progressBar.value = progress;



        if (progress >= 1f)
        {
            CompleteInteraction();
        }
    }

    public override void CancelInteraction()
    {
        if (!interacting)
            return;

        interacting = false;
        timer = 0f;

        player.isHoldingDown = false;

        if (playChopAnimation)
        {
            player.movement.animator.SetBool("Holding", false);
        }

        //reset progress bar here


    }

    public override void CompleteInteraction()
    {
        if (!interacting)
            return;

        interacting = false;
        player.isHoldingDown = false;

        if (playChopAnimation)
        {
            player.movement.animator.SetBool("Holding", false);
        }



        Complete();
    }

    public void SetInteractionTime(float time)
    {
        requiredTime = time;
    }
}
