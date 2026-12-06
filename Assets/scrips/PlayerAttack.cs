using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Lets the player attack with right click and damages what the camera is looking at.
// Also shows a sword in front of the camera and swings it when i attack.
public class PlayerAttack : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private Camera playerCamera;

    [Header("Attack")]
    [SerializeField] private float attackCooldown = 0.8f;
    [SerializeField] private float attackRange = 2.5f;
    [SerializeField] private float damage = 10f;
    [SerializeField] private float hitDelay = 0.3f; // when in the swing the hit lands

    [Header("Sword")]
    [SerializeField] private GameObject swordPrefab; // the sword model, it is made when the game starts
    [SerializeField] private float swordScale = 0.7f;
    [SerializeField] private float swingTime = 0.6f; // the sword is furthest out at half of this, so use 2 x hitDelay
    // position and rotation are relative to the camera, so x is right, y is up and z is forward
    [SerializeField] private Vector3 swordRestPosition = new Vector3(0.38f, -0.42f, 0.65f);
    [SerializeField] private Vector3 swordRestRotation = new Vector3(25f, 10f, 20f);
    [SerializeField] private Vector3 swordSwingPosition = new Vector3(-0.15f, -0.3f, 0.75f);
    [SerializeField] private Vector3 swordSwingRotation = new Vector3(80f, 20f, -60f);

    private float nextAttackTime; // the earliest time i can attack again
    private Transform sword; // the sword that was made from the prefab
    private Coroutine swingRoutine; // remembers the swing that is running so i can restart it

    private void Awake()
    {
        // if i didnt drag them in, look for them on the player and its children
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>();

        if (swordPrefab != null && playerCamera != null)
        {
            // make the sword and hang it on the camera, so it follows where i look
            GameObject swordObject = Instantiate(swordPrefab, playerCamera.transform);
            sword = swordObject.transform;
            sword.localScale = Vector3.one * swordScale;
            sword.localPosition = swordRestPosition;
            sword.localRotation = Quaternion.Euler(swordRestRotation);

            // the sword is only for looks, a collider would block the attack ray
            foreach (Collider swordCollider in swordObject.GetComponentsInChildren<Collider>())
                Destroy(swordCollider);
        }
    }

    private void Update()
    {
        if (Mouse.current == null) return; // no mouse, so nothing to check

        // only attack if i right click and the cooldown is over
        if (Mouse.current.rightButton.wasPressedThisFrame && Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackCooldown;
            StartAttack();
        }
    }

    private void StartAttack()
    {
        Debug.Log("Attack!");

        if (animator != null)
            animator.SetTrigger("Attack");

        // start the sword swing, and stop the old one first if it is still going
        if (sword != null)
        {
            if (swingRoutine != null) StopCoroutine(swingRoutine);
            swingRoutine = StartCoroutine(SwingSword());
        }

        // Invoke waits for hitDelay seconds and then runs DealDamage, so the damage matches the swing
        Invoke(nameof(DealDamage), hitDelay);
    }

    // IEnumerator (coroutine) lets the swing continue a little every frame
    private IEnumerator SwingSword()
    {
        float t = 0f; // goes from 0 to 1 during the swing

        while (t < 1f)
        {
            t += Time.deltaTime / swingTime;

            // Sin goes 0 -> 1 -> 0, so the sword swings out and then comes back by itself
            float amount = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);

            // Lerp and Slerp blend between the rest pose and the swing pose
            sword.localPosition = Vector3.Lerp(swordRestPosition, swordSwingPosition, amount);
            sword.localRotation = Quaternion.Slerp(Quaternion.Euler(swordRestRotation), Quaternion.Euler(swordSwingRotation), amount);
            yield return null; // wait for the next frame
        }

        // make sure it ends exactly in the rest pose
        sword.localPosition = swordRestPosition;
        sword.localRotation = Quaternion.Euler(swordRestRotation);
    }

    private void DealDamage()
    {
        if (playerCamera == null) return;

        // a ray is an invisible line, this one goes from the camera and straight forward
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        // Raycast checks if the line hits a collider within attackRange, hit saves what it was
        if (Physics.Raycast(ray, out RaycastHit hit, attackRange))
        {
            Debug.Log("Hit: " + hit.collider.name);

            // runs TakeDamage on the thing i hit or its parents
            // DontRequireReceiver means no error if it doesnt have one, like a wall
            hit.collider.SendMessageUpwards("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
        }
    }
}