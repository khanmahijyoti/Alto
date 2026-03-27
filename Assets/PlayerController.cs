using UnityEngine;

public class HybridPlayerController : MonoBehaviour
{
    private Rigidbody2D rb;
    private Transform characterArt;
    private ScarfAnimator scarf;

    [Header("Arcade Controls")]
    public float jumpForce = 15f;
    public float flipSpeed = 300f;
    public float slopeRotateSpeed = 12f;

    [Header("Momentum Settings")]
    public float baseSpeed = 10f;
    public float maxSpeed = 30f;
    public float acceleration = 20f;
    public float stickyForce = 30f;

    [Header("Ground Detection")]
    public Transform groundCheck;
    public float checkRadius = 0.3f;
    public float groundCastDistance = 0.4f;
    public LayerMask groundLayer;

    [Header("Visual Alignment")]
    public float artAngleOffset = 0f;

    [Header("Crash Settings")]
    public float crashAngle = 90f;

    [Header("Slope Launch")]
    // Below launchSlopeAngle → full grip. Above maxLaunchSlopeAngle → zero grip (full launch).
    public float launchSlopeAngle    = 20f; // degrees downhill where grip starts fading
    public float maxLaunchSlopeAngle = 40f; // degrees downhill where grip is completely gone
    public float rampBoostForce      = 4f;  // small upward impulse added when flying off a ramp

    [Header("Board Edge Checks")]
    public float boardHalfLength = 0.9f;       // half of board scale X (1.8f / 2)
    public float edgeRayDistance = 0.6f;        // how far down each edge ray shoots
    public float frontEdgeMaxAngle = 30f;       // max degrees front edge can dip BELOW back edge
    public bool crashOnFrontEdge = true;        // should nosedive = crash?

    private bool isGrounded;
    private bool wasGrounded = true;
    private bool jumpRequested;
    private bool flipRequested;
    private bool isDead = false;
    private float jumpCooldown;

    private RaycastHit2D groundHit;
    private Vector2 groundNormal = Vector2.up;
    private Vector2 groundTangent = Vector2.right;
    private float lastSlopeAngle = 0f;

    // Edge hit results — exposed so gizmos can draw them
    private RaycastHit2D frontEdgeHit;
    private RaycastHit2D backEdgeHit;
    private Vector2 frontEdgeOrigin;
    private Vector2 backEdgeOrigin;
    private float currentEdgeAngle = 0f;
    private bool  wasLaunched = false; // track transition for ramp boost impulse

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        scarf = GetComponentInChildren<ScarfAnimator>();
    }

    void Update()
    {
        if (isDead) return;

        if (characterArt == null)
        {
            characterArt = transform.Find("CharacterArt");
            if (characterArt == null) return;
        }

        CheckGround();
        CheckBoardEdges();

        if (jumpCooldown > 0f)
            jumpCooldown -= Time.deltaTime;

        if (!wasGrounded && isGrounded)
            CheckLanding();

        wasGrounded = isGrounded;

        if ((Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space)) && isGrounded)
            jumpRequested = true;

        flipRequested = Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space);

        HandleVisualRotation();

        // Feed speed into the scarf so it streams back at high speed / droops at low speed
        ScarfAnimator scarf = GetComponentInChildren<ScarfAnimator>();
        if (scarf != null)
    scarf.speedFactor = Mathf.InverseLerp(baseSpeed, maxSpeed, rb.velocity.magnitude);
    }

    void FixedUpdate()
    {
        if (isDead) return;

        HandleMovement();
        HandleJump();
        HandleStickToGround();
    }

    private void CheckGround()
    {
        isGrounded = Physics2D.OverlapCircle(groundCheck.position, checkRadius, groundLayer);

        Vector2 rayOrigin = (Vector2)transform.position + Vector2.up * 0.5f;
        groundHit = Physics2D.Raycast(rayOrigin, Vector2.down, 2f, groundLayer);

        if (groundHit.collider != null)
        {
            groundNormal  = groundHit.normal.normalized;
            groundTangent = new Vector2(groundNormal.y, -groundNormal.x).normalized;
            if (groundTangent.x < 0f) groundTangent *= -1f;

            lastSlopeAngle = Mathf.Atan2(groundTangent.y, groundTangent.x) * Mathf.Rad2Deg;

            // --- Visualize: center ground ray (white = miss portion, green = hit portion) ---
            Debug.DrawLine(rayOrigin, groundHit.point, Color.white);
            // Normal at hit point (green)
            Debug.DrawRay(groundHit.point, groundNormal * 0.4f, Color.green);
            // Tangent along surface (yellow)
            Debug.DrawRay(groundHit.point, groundTangent * 0.4f, Color.yellow);
        }
        else
        {
            groundNormal  = Vector2.up;
            groundTangent = Vector2.right;

            // Full ray in red when nothing is hit
            Debug.DrawLine(rayOrigin, rayOrigin + Vector2.down * 2f, Color.red);
        }
    }

    private void CheckBoardEdges()
    {
        if (!isGrounded || characterArt == null) return;

        Vector2 boardDirection = characterArt.right;
        frontEdgeOrigin = (Vector2)transform.position + boardDirection * boardHalfLength;
        backEdgeOrigin  = (Vector2)transform.position - boardDirection * boardHalfLength;

        frontEdgeHit = Physics2D.Raycast(frontEdgeOrigin, Vector2.down, edgeRayDistance, groundLayer);
        backEdgeHit  = Physics2D.Raycast(backEdgeOrigin,  Vector2.down, edgeRayDistance, groundLayer);

        // --- Visualize board edge rays ---
        // Front edge: cyan if hit, magenta if miss
        Debug.DrawLine(frontEdgeOrigin,
            frontEdgeHit.collider != null ? frontEdgeHit.point : frontEdgeOrigin + Vector2.down * edgeRayDistance,
            frontEdgeHit.collider != null ? Color.cyan : Color.magenta);

        // Back edge: cyan if hit, magenta if miss
        Debug.DrawLine(backEdgeOrigin,
            backEdgeHit.collider != null ? backEdgeHit.point : backEdgeOrigin + Vector2.down * edgeRayDistance,
            backEdgeHit.collider != null ? Color.cyan : Color.magenta);

        // Line connecting the two contact points (blue) — this is what drives the board angle
        if (frontEdgeHit.collider != null && backEdgeHit.collider != null)
        {
            Debug.DrawLine(backEdgeHit.point, frontEdgeHit.point, Color.blue);

            float heightDiff = frontEdgeHit.point.y - backEdgeHit.point.y;
            currentEdgeAngle = Mathf.Atan2(heightDiff, boardHalfLength * 2f) * Mathf.Rad2Deg;
        }
        else
        {
            currentEdgeAngle = lastSlopeAngle;
        }

        // Crash on nosedive
        if (frontEdgeHit.collider != null && backEdgeHit.collider != null)
        {
            if (currentEdgeAngle < -frontEdgeMaxAngle && crashOnFrontEdge)
                Crash();
        }
    }

    private void HandleVisualRotation()
{
    if (characterArt == null) return;

    if (isGrounded && !jumpRequested)
    {
        // We use the angle derived from the two edge hits for maximum "stickiness"
        float targetAngle = currentEdgeAngle + artAngleOffset;
        Quaternion targetRotation = Quaternion.Euler(0f, 0f, targetAngle);

        characterArt.rotation = Quaternion.Lerp(
            characterArt.rotation,
            targetRotation,
            slopeRotateSpeed * Time.deltaTime
        );
    }
    else if (!isGrounded)
    {
        if (flipRequested)
        {
            characterArt.Rotate(0f, 0f, flipSpeed * Time.deltaTime);
        }
        else
        {
            // Smoothly move back to a neutral 0-degree angle while in the air
            characterArt.rotation = Quaternion.Lerp(
                characterArt.rotation,
                Quaternion.identity,
                (slopeRotateSpeed * 0.5f) * Time.deltaTime
            );
        }
    }
}

    private void HandleMovement()
    {
        Vector2 velocity = rb.velocity;

        if (isGrounded && groundHit.collider != null)
        {
            float currentSlopeSpeed = Vector2.Dot(velocity, groundTangent);
            float targetSlopeSpeed  = Mathf.Clamp(currentSlopeSpeed + acceleration * Time.fixedDeltaTime, baseSpeed, maxSpeed);

            Vector2 tangentVelocity = groundTangent * targetSlopeSpeed;
            float normalVelocity    = Vector2.Dot(velocity, -groundNormal);
            Vector2 normalComponent = -groundNormal * Mathf.Max(0f, normalVelocity);

            rb.velocity = tangentVelocity + normalComponent;
        }
        else
        {
            float targetX = Mathf.Clamp(velocity.x + acceleration * Time.fixedDeltaTime, baseSpeed, maxSpeed);
            rb.velocity = new Vector2(targetX, velocity.y);
        }
    }

    private void HandleJump()
    {
        if (!jumpRequested) return;

        Vector2 jumpDirection = isGrounded ? groundNormal : Vector2.up;
        rb.velocity = new Vector2(rb.velocity.x, 0f);
        rb.AddForce(jumpDirection * jumpForce, ForceMode2D.Impulse);

        jumpRequested = false;
        jumpCooldown = 0.15f;
    }

    private void HandleStickToGround()
    {
        if (!isGrounded || jumpCooldown > 0f) return;

        // Use velocity angle as a reliable slope proxy — no raycasting required.
        // slopeDown is positive when descending, negative when climbing.
        float slopeDown = -Mathf.Atan2(rb.velocity.y, Mathf.Abs(rb.velocity.x)) * Mathf.Rad2Deg;

        // Grip multiplier: 1 on flat/uphill → fades to 0 on steep downhill
        float gripT = 1f - Mathf.InverseLerp(launchSlopeAngle, maxLaunchSlopeAngle, slopeDown);

        if (gripT > 0.01f)
        {
            // Push into slope (use normal if available, else straight down)
            Vector2 stickDir = (groundHit.collider != null) ? -groundNormal : Vector2.down;
            rb.AddForce(stickDir * (stickyForce * gripT), ForceMode2D.Force);
            wasLaunched = false;
        }
        else if (!wasLaunched)
        {
            // One-shot ramp boost the first frame grip is gone — satisfying "pop" off the ramp
            Vector2 boostDir = (groundHit.collider != null) ? groundNormal : Vector2.up;
            rb.AddForce(boostDir * rampBoostForce, ForceMode2D.Impulse);
            wasLaunched = true;
        }
    }

    private void CheckLanding()
    {
        if (characterArt == null) return;

        float localZ     = NormalizeAngle(characterArt.localEulerAngles.z);
        float slopeZ     = NormalizeAngle(lastSlopeAngle + artAngleOffset);
        float angleDelta = NormalizeAngle(localZ - slopeZ);

        if (Mathf.Abs(angleDelta) > crashAngle)
            Crash();
    }

    private float NormalizeAngle(float angle)
    {
        angle %= 360f;
        if (angle > 180f)  angle -= 360f;
        if (angle < -180f) angle += 360f;
        return angle;
    }

    private void Crash()
    {
        if (isDead) return;
        isDead = true;
        Debug.Log("CRASHED!");

        rb.velocity = Vector2.zero;
        rb.AddForce(new Vector2(5f, 10f), ForceMode2D.Impulse);
        rb.constraints = RigidbodyConstraints2D.None;
        rb.AddTorque(-50f);
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(groundCheck.position, checkRadius);
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(groundCheck.position, groundCheck.position + Vector3.down * groundCastDistance);
        }

        // Draw board edge rays so you can tune them in the editor
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(frontEdgeOrigin, frontEdgeOrigin + Vector2.down * edgeRayDistance);
        Gizmos.DrawLine(backEdgeOrigin,  backEdgeOrigin  + Vector2.down * edgeRayDistance);

        if (frontEdgeHit.collider != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(frontEdgeHit.point, 0.05f);
        }
        if (backEdgeHit.collider != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(backEdgeHit.point, 0.05f);
        }
    }
}