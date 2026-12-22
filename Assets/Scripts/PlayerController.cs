using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public static PlayerController instance;

    public Animator playerAnimator;
    public float moveSpeed = 5f;
    private float jumpForce = 6f;

    [Header("Day 21 : Sprint")]
    public float sprintMultiplier = 1.7f;
    public float maxStamina = 3f;
    public float stamina;
    public bool isSprinting;
    private bool isTired;

    [Header("Day 22 : Power Up")]
    public float speedBoost = 1f;

    // Lets another script play the game (used for automatic testing)
    public static Vector2? botMove;
    public static bool botSprint;

    private Vector3 targetMoveDir;
    private Vector3 currentMoveDir;
    private Vector3 smoothVelocity;
    private Vector3 knockback;

    public float rotationSpeed = 10f;

    private Rigidbody rb;
    private bool isGrounded;
    private Vector3 startPosition;

    void Awake()
    {
        instance = this;
        stamina = maxStamina;
    }

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous; // never pass through thin walls
        startPosition = rb.position;

        // no friction, so the player slides along walls instead of sticking to them
        PhysicsMaterial slippery = new PhysicsMaterial { dynamicFriction = 0f, staticFriction = 0f, frictionCombine = PhysicsMaterialCombine.Minimum };
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.material = slippery;
    }

    void Update()
    {
        Vector2 move = botMove ?? new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        targetMoveDir = new Vector3(move.x, 0, move.y).normalized;

        HandleSprint();

        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            playerAnimator.SetBool("isJumping", true);
            if (AudioManager.instance) AudioManager.instance.Play("jump");
        }
    }

    void HandleSprint()
    {
        bool wantsSprint = Input.GetKey(KeyCode.LeftShift) || (botMove.HasValue && botSprint);
        isSprinting = wantsSprint && !isTired && targetMoveDir != Vector3.zero;

        if (isSprinting) stamina -= Time.deltaTime;
        else stamina += Time.deltaTime * 0.6f;
        stamina = Mathf.Clamp(stamina, 0f, maxStamina);

        if (stamina <= 0f) isTired = true;
        if (stamina >= maxStamina * 0.4f) isTired = false;

        playerAnimator.speed = isSprinting || speedBoost > 1f ? 1.35f : 1f;
    }

    private void FixedUpdate()
    {
        currentMoveDir = Vector3.SmoothDamp(currentMoveDir, targetMoveDir, ref smoothVelocity, 0.1f);
        playerAnimator.SetBool("isRunning", currentMoveDir.magnitude > 0.1f);

        float speed = moveSpeed * speedBoost * (isSprinting ? sprintMultiplier : 1f);
        Vector3 velocity = currentMoveDir * speed + knockback;
        velocity.y = rb.linearVelocity.y;   // keep gravity and jump
        rb.linearVelocity = velocity;
        knockback = Vector3.MoveTowards(knockback, Vector3.zero, 25f * Time.fixedDeltaTime);

        // fell out of the map: go back to the start
        if (rb.position.y < -5f) { rb.position = startPosition; rb.linearVelocity = Vector3.zero; }

        if (currentMoveDir.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(currentMoveDir);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRot, rotationSpeed * Time.fixedDeltaTime));
        }
    }

    public void Knockback(Vector3 direction, float force)
    {
        direction.y = 0f;
        knockback = direction.normalized * force;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            isGrounded = true;
            playerAnimator.SetBool("isJumping", false);
        }
    }

    void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            isGrounded = false;
        }
    }
}
