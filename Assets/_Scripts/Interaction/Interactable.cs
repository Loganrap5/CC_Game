using UnityEngine;

public class Interactable : MonoBehaviour, IInteractable
{
    private Interaction interaction;

    private void Start()
    {
        CacheInteraction();
    }

    //Grabs the interaction if we dont have it yet (just incase this gets called before Start)
    private void CacheInteraction()
    {
        if (interaction == null)
        {
            interaction = GetComponent<Interaction>();
        }
    }

    //called by interactor.cs to figure out which object along the ray to use
    public bool CanInteract(Player player)
    {
        CacheInteraction();

        if (interaction == null) return false;

        return interaction.CanInteract(player);
    }

    //called by interactor.cs
    public void Interact(Player player)
    {
        CacheInteraction();

        if (interaction == null)
        {
            Debug.LogWarning($"{gameObject.name} has Interactable.cs but no Interaction component.");
            return;
        }

        interaction.StartInteraction(player);
    }

    //used for interactions that need to update while the button is held
    public void UpdateInteraction()
    {
        if (interaction != null)
            interaction.UpdateInteraction();
    }

    //called when the player releases the interaction button
    public void CancelInteraction()
    {
        if (interaction != null)
            interaction.CancelInteraction();
    }
}
