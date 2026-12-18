using FMODUnity;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;


public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 2f;
    public float jumpHeight = 1.5f;
    public float gravity = -20f;

    private CharacterController characterController;

    private Vector2 moveInput;

    private float verticalVelocity;

    Interactor interactor;

    public Animator animator;

    //FMOD
    [SerializeField] private EventReference footstepEvent;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        interactor = GetComponent<Interactor>();
        animator = GetComponentInChildren<Animator>();
    }

    private void Update()
    {
        Move();
        UpdateAnimation();
    }

    public void OnMove(InputAction.CallbackContext context)
    {
        moveInput = context.ReadValue<Vector2>();
    }

    private void Move()
    {
        //if (characterController.isGrounded && verticalVelocity < 0)
        //{

        //}
        Vector3 movement = transform.right * moveInput.x + transform.forward * moveInput.y;

        characterController.Move(movement * moveSpeed * Time.deltaTime);

        verticalVelocity += gravity * Time.deltaTime;

        characterController.Move(Vector3.up * verticalVelocity * Time.deltaTime);
    }

    public void OnEscape(InputAction.CallbackContext context)
    {
        SceneManager.LoadScene("StartMenu");
    }

    public void OnInteract(InputAction.CallbackContext context)
    {
        //Only start when pressed and cancel when let go.
        //Calling InteractEvent every time made one press go off 2-3 times
        if (context.started)
        {
            interactor.InteractEvent();
        }
        if (context.canceled)
        {
            interactor.CancelInteraction();
        }
    }

     public void UpdateAnimation()
    {
        float speed = moveInput.magnitude;

        animator.SetFloat("Speed", speed);
    }

    

    //FMOD
    public void PlayFootstep()
    {
        RuntimeManager.PlayOneShot(footstepEvent, transform.position);
    }
}
