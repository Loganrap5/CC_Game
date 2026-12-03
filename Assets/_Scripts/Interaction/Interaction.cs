using System;
using UnityEngine;

public abstract class Interaction : MonoBehaviour
{
    public event Action OnComplete;

    //Optional rule the station can set, like "only usable when carrying something"
    //If it says no the Interactor skips it and checks whats behind it
    public Func<Player, bool> canInteractCheck;

    public virtual bool CanInteract(Player player)
    {
        //No rule set so it can always be used
        if (canInteractCheck == null) return true;

        return canInteractCheck(player);
    }

    public abstract void StartInteraction(Player player);

    public abstract void UpdateInteraction();

    public abstract void CancelInteraction();

    public abstract void CompleteInteraction();

    protected void Complete()
    {
        OnComplete?.Invoke();
    }
}
