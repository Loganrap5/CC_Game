using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.InputSystem;

//Every player contains this Class. It allows you to interact with items or objects that have "Interactable.cs" attached to them

interface IInteractable
{
    public void Interact(Player player);
}

public class Interactor : MonoBehaviour
{
    public Transform interactorSource;
    public float interactRange;

    Player player;

    private Interactable currentInteractable;
    private bool interacting;

    private void Start()
    {
        player = GetComponent<Player>();
    }

    public void InteractEvent()
    {
        Ray r = new Ray(interactorSource.position, interactorSource.forward);

        //Grab everything along the ray, closest first, and use the first thing that makes sense right now.
        //Example - empty hands skip a stations place box and grab the ingredient sitting in it
        RaycastHit[] hits = Physics.RaycastAll(r, interactRange);
        System.Array.Sort(hits, CompareDistance);

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.TryGetComponent(out Interactable interactable))
            {
                if (!interactable.CanInteract(player))
                    continue;   //Cant use it right now, check whats behind it

                currentInteractable = interactable;
                interacting = true;

                currentInteractable.Interact(player);
                return;
            }

            //Solid object with nothing to interact with blocks the ray (so no interacting through walls)
            //Trigger zones get ignored
            if (!hit.collider.isTrigger)
                return;
        }
    }

    //Used to sort the raycast hits from closest to farthest
    private int CompareDistance(RaycastHit a, RaycastHit b)
    {
        return a.distance.CompareTo(b.distance);
    }

    private void Update()
    {
        if (interacting && currentInteractable != null)
        {
            currentInteractable.UpdateInteraction();
        }
    }

    public void CancelInteraction()
    {
        if (!interacting || currentInteractable == null)
            return;

        currentInteractable.CancelInteraction();

        currentInteractable = null;
        interacting = false;
    }
}
