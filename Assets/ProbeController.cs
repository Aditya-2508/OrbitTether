using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class ProbeController : MonoBehaviour
{
    [Header("Flight & Orbit Settings")]
    [SerializeField] private float flightSpeed = 5f;
    [SerializeField] private float orbitSpeed = 130f; // degrees per second
    [SerializeField] private float gravityRange = 2.2f;

    [Header("Sling Launch Settings")]
    [SerializeField] private float slingBoostMultiplier = 1.6f;
    [SerializeField] private float boostDecayRate = 5f;

    [Header("Visual Guides")]
    [SerializeField] private LineRenderer tetherLine;
    [SerializeField] private LineRenderer aimLine;
    [SerializeField] private float aimLineLength = 2.2f;

    [Header("Bounds")]
    [SerializeField] private float boundsPadding = 0.5f;

    public bool IsTethered => isTethered;
    public bool HasPlanetInRange { get; private set; }

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Camera mainCam;
    private Color defaultColor;

    private Vector2 startPos;
    private Quaternion startRot;

    private Transform currentPlanet;
    private bool isTethered = false;
    private float currentAngle = 0f;
    private float orbitRadius = 0f;
    private int orbitDirection = 1; // 1 = counter-clockwise, -1 = clockwise
    private float currentSpeed;

    private bool touchPressed = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        mainCam = Camera.main;

        startPos = transform.position;
        startRot = transform.rotation;
        currentSpeed = flightSpeed;

        if (sr != null)
        {
            defaultColor = sr.color;
        }

        InitLine(tetherLine);
        InitLine(aimLine);
    }

    void Start()
    {
        rb.linearVelocity = transform.up * currentSpeed;
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            ResetProbe();
            return;
        }

        HasPlanetInRange = FindClosestPlanet() != null;

        bool pointerDown = Pointer.current != null && Pointer.current.press.isPressed;
        bool spaceDown = Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
        touchPressed = pointerDown || spaceDown;

        bool blockedByUI = !spaceDown && pointerDown && IsPointerOverUI();

        if (touchPressed && !isTethered && !blockedByUI)
        {
            TryTether();
        }
        else if (!touchPressed && isTethered)
        {
            ReleaseTether();
        }
    }

    void FixedUpdate()
    {
        if (isTethered && currentPlanet != null)
        {
            currentAngle += orbitDirection * orbitSpeed * Time.fixedDeltaTime;
            float rad = currentAngle * Mathf.Deg2Rad;

            Vector2 offset = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * orbitRadius;
            Vector2 targetPos = (Vector2)currentPlanet.position + offset;

            rb.MovePosition(targetPos);

            Vector2 tangent = new Vector2(-Mathf.Sin(rad), Mathf.Cos(rad)) * orbitDirection;
            float targetRotation = Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg - 90f;
            rb.MoveRotation(targetRotation);
        }
        else
        {
            currentSpeed = Mathf.MoveTowards(currentSpeed, flightSpeed, boostDecayRate * Time.fixedDeltaTime);
            rb.linearVelocity = transform.up * currentSpeed;
            HandleScreenBounds();
        }
    }

    void LateUpdate()
    {
        if (isTethered && currentPlanet != null)
        {
            if (tetherLine != null)
            {
                tetherLine.enabled = true;
                tetherLine.SetPosition(0, transform.position);
                tetherLine.SetPosition(1, currentPlanet.position);
            }

            if (aimLine != null)
            {
                aimLine.enabled = true;
                aimLine.SetPosition(0, transform.position);
                aimLine.SetPosition(1, transform.position + transform.up * aimLineLength);
            }
        }
        else
        {
            if (tetherLine != null) tetherLine.enabled = false;
            if (aimLine != null) aimLine.enabled = false;
        }
    }

    Transform FindClosestPlanet()
    {
        Collider2D[] colliders = Physics2D.OverlapCircleAll(transform.position, gravityRange);
        Transform closestPlanet = null;
        float closestDist = float.MaxValue;

        foreach (Collider2D col in colliders)
        {
            if (col.CompareTag("Planet"))
            {
                float dist = Vector2.Distance(transform.position, col.transform.position);
                if (dist < closestDist)
                {
                    closestDist = dist;
                    closestPlanet = col.transform;
                }
            }
        }

        return closestPlanet;
    }

    bool IsPointerOverUI()
    {
        if (EventSystem.current == null) return false;

        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
        {
            int touchId = Touchscreen.current.primaryTouch.touchId.ReadValue();
            return EventSystem.current.IsPointerOverGameObject(touchId);
        }

        return EventSystem.current.IsPointerOverGameObject();
    }

    void TryTether()
    {
        Transform closestPlanet = FindClosestPlanet();

        if (closestPlanet != null)
        {
            currentPlanet = closestPlanet;
            isTethered = true;
            rb.linearVelocity = Vector2.zero;

            Vector2 toProbe = (Vector2)transform.position - (Vector2)currentPlanet.position;
            orbitRadius = toProbe.magnitude;
            currentAngle = Mathf.Atan2(toProbe.y, toProbe.x) * Mathf.Rad2Deg;

            Vector2 tangent = new Vector2(-toProbe.y, toProbe.x).normalized;
            float dot = Vector2.Dot(transform.up, tangent);
            orbitDirection = dot >= 0 ? 1 : -1;

            if (sr != null) sr.color = Color.white;
        }
    }

    void ReleaseTether()
    {
        isTethered = false;
        currentPlanet = null;
        currentSpeed = flightSpeed * slingBoostMultiplier;
        rb.linearVelocity = transform.up * currentSpeed;

        if (sr != null) sr.color = defaultColor;
    }

    void HandleScreenBounds()
    {
        if (mainCam == null) return;

        float halfHeight = mainCam.orthographicSize;
        float halfWidth = halfHeight * mainCam.aspect;
        Vector2 pos = rb.position;

        if (pos.x > halfWidth + boundsPadding && rb.linearVelocity.x > 0f)
        {
            Vector2 wrapped = new Vector2(-halfWidth - boundsPadding, pos.y);
            transform.position = wrapped;
            rb.position = wrapped;
        }
        else if (pos.x < -halfWidth - boundsPadding && rb.linearVelocity.x < 0f)
        {
            Vector2 wrapped = new Vector2(halfWidth + boundsPadding, pos.y);
            transform.position = wrapped;
            rb.position = wrapped;
        }
        else if (pos.y > halfHeight + boundsPadding || pos.y < -halfHeight - boundsPadding)
        {
            ResetProbe();
        }
    }

    public void ResetProbe()
    {
        isTethered = false;
        currentPlanet = null;
        currentSpeed = flightSpeed;

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        transform.SetPositionAndRotation(startPos, startRot);
        rb.position = startPos;
        rb.rotation = startRot.eulerAngles.z;
        rb.linearVelocity = transform.up * currentSpeed;

        if (sr != null) sr.color = defaultColor;
        if (tetherLine != null) tetherLine.enabled = false;
        if (aimLine != null) aimLine.enabled = false;
    }

    private void InitLine(LineRenderer lr)
    {
        if (lr == null) return;
        lr.useWorldSpace = true;
        lr.positionCount = 2;
        lr.enabled = false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, gravityRange);
    }
}