using UnityEngine;
using UnityEngine.InputSystem;

// First person movement: looking around, walking, sprinting, jumping and the animations.
// RequireComponent makes sure the object also has a CharacterController
[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraHolder;
    [SerializeField] private Animator animator;

    [Header("Movement")]
    [SerializeField] private float walkSpeed = 2f;
    [SerializeField] private float sprintSpeed = 5.3f;
    [SerializeField] private float jumpHeight = 1.2f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float speedChangeRate = 10f;

    [Header("Look")]
    [SerializeField] private float mouseSensitivity = 0.1f;
    [SerializeField] private float maxLookAngle = 85f;

    private CharacterController controller;
    private Vector2 moveInput;
    private Vector2 lookInput;
    private bool sprinting;
    // jumpQueued remembers that i pressed jump until the next Update uses it
    private bool jumpQueued;
    private bool isDead;
    private bool jumped;
    private float verticalRotation;
    private float verticalVelocity;
    private float animationBlend;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        // If the Animator field is empty, look for one on the character child
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        // hide the mouse and keep it in the middle of the screen
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // Called automatically by the Player Input component (Send Messages)
    public void OnMove(InputValue value) => moveInput = value.Get<Vector2>();
    public void OnLook(InputValue value) => lookInput = value.Get<Vector2>();
    public void OnSprint(InputValue value) => sprinting = value.isPressed;

    public void OnJump(InputValue value)
    {
        if (value.isPressed) jumpQueued = true;
    }

    // Call this from your health script when health reaches zero
    public void Die()
    {
        if (isDead) return;
        isDead = true;
        moveInput = Vector2.zero;
        // The Starter Assets controller has no death animation, so nothing plays here yet
    }

    private void Update()
    {
        if (!isDead)
            HandleLook();

        HandleMovement();
        UpdateAnimator();
    }

    private void HandleLook()
    {
        // left/right turns the whole player, up/down only tilts the camera
        Vector2 look = lookInput * mouseSensitivity;
        lookInput = Vector2.zero; // mouse delta is per-frame, so consume it

        transform.Rotate(Vector3.up * look.x);

        // Clamp stops me from looking so far up or down that the camera flips over
        verticalRotation = Mathf.Clamp(verticalRotation - look.y, -maxLookAngle, maxLookAngle);
        cameraHolder.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);
    }

    private void HandleMovement()
    {
        Vector3 move = Vector3.zero;
        // makes the movement follow the direction the player is facing
        if (!isDead)
            move = transform.right * moveInput.x + transform.forward * moveInput.y;

        // ? : is a short if, sprint speed if sprinting and walk speed if not
        float speed = sprinting ? sprintSpeed : walkSpeed;

        jumped = false;

        if (controller.isGrounded)
        {
            // a small push down so the player stays on the ground
            if (verticalVelocity < 0f)
                verticalVelocity = -2f;

            if (jumpQueued && !isDead)
            {
                // math that finds the speed needed to jump exactly jumpHeight high
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                jumped = true;
            }
        }
        jumpQueued = false;

        // gravity pulls down a bit more every frame
        verticalVelocity += gravity * Time.deltaTime;

        // normalized so walking diagonally isnt faster
        // Time.deltaTime makes the speed the same no matter the frame rate
        Vector3 velocity = move.normalized * speed;
        velocity.y = verticalVelocity;
        controller.Move(velocity * Time.deltaTime);
    }

    private void UpdateAnimator()
    {
        if (animator == null) return;

        // Smoothly blend toward the real horizontal speed
        float planarSpeed = new Vector3(controller.velocity.x, 0f, controller.velocity.z).magnitude;
        animationBlend = Mathf.Lerp(animationBlend, planarSpeed, Time.deltaTime * speedChangeRate);
        if (animationBlend < 0.01f) animationBlend = 0f;

        bool grounded = controller.isGrounded;

        // send the values to the Animator so it knows which animation to play
        animator.SetFloat("Speed", animationBlend);
        animator.SetFloat("MotionSpeed", 1f);
        animator.SetBool("Grounded", grounded);
        animator.SetBool("Jump", jumped || (!grounded && verticalVelocity > 0f));
        animator.SetBool("FreeFall", !grounded && verticalVelocity < -2f);
    }
}
