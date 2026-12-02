
using System.Collections;
using UnityEngine;

public class PowerAttackController : MonoBehaviour
{
    PlayerMovement player;
    Rigidbody2D playerRb;
    Rigidbody2D rb;
    Animator animator;
    IEnemy enemy;

    bool counterAttackstart = false;
    public bool IsCounterAttackRunning => counterAttackstart;

    [Header("Starting Positions")]
    [SerializeField] float playerStartX = -5f;
    [SerializeField] float enemyStartX = 5f;

    [Header("Power Attack")]
    [SerializeField] float warningDuration = 2f;
    [SerializeField] float runSpeed = 8f;
    [SerializeField] float attackDistance = 2f;
    [SerializeField] float powerAttackDuration = 1f;

    [Header("Warning UI")]
    [SerializeField] GameObject warningUI;

    [Header("Camera Cinematic")]
    [SerializeField] float zoomedCameraSize = 3.5f;
    [SerializeField] float cameraZoomDuration = 0.3f;
    [SerializeField] float legFocusOffset = 1.2f;

    [Header("Slow Motion")]
    [SerializeField] float slowMotionScale = 0.25f;
    [SerializeField] float slowMotionDuration = 0.5f;

    const string EnemyRun = "Run";
    const string EnemyPowerAttack = "PowerAttack";

    Camera mc;
    Vector3 originalCameraPosition;
    float originalCameraSize;
    Vector3 zoomedCameraPosition;

    float previousTimeScale = 1f;

    void Start()
    {
        player = FindAnyObjectByType<PlayerMovement>();

        if (player == null)
        {
            Debug.LogError("PlayerMovement not found!");
            return;
        }

        playerRb = player.GetComponent<Rigidbody2D>();
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        mc = Camera.main;

        if (mc == null)
        {
            Debug.LogError("Main Camera not found!");
            return;
        }

        originalCameraPosition = mc.transform.position;
        originalCameraSize = mc.orthographicSize;

        if (warningUI != null)
            warningUI.SetActive(false);
    }

    void OnEnable()
    {
        enemy = GetComponent<IEnemy>();

        if (enemy != null)
            enemy.CounterAttack += StartCounterAttack;
    }

    void OnDisable()
    {
        if (enemy != null)
            enemy.CounterAttack -= StartCounterAttack;

        if (counterAttackstart)
        {
            Time.timeScale = 1f;
        }
    }

    public void StartCounterAttack()
    {
        Debug.Log("COUNTER ATTACK EVENT RECEIVED");

        if (counterAttackstart || playerRb == null || mc == null)
        {
            Debug.LogError("PowerAttackController references missing or sequence already running");
            return;
        }

        Debug.Log("STARTING POWER ATTACK SEQUENCE");

        counterAttackstart = true;

        PreparePowerAttackPositions();

        StartCoroutine(PowerAttackRoutine());
    }

    void PreparePowerAttackPositions()
    {
        playerRb.linearVelocity = Vector2.zero;
        rb.linearVelocity = Vector2.zero;

        playerRb.position = new Vector2(
            playerStartX,
            playerRb.position.y
        );

        rb.position = new Vector2(
            enemyStartX,
            rb.position.y
        );
    }

    IEnumerator AnimateCamera(
        Vector3 targetPosition,
        float targetSize,
        float duration)
    {
        Vector3 startPosition = mc.transform.position;
        float startSize = mc.orthographicSize;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            mc.transform.position = Vector3.Lerp(
                startPosition,
                targetPosition,
                t
            );

            mc.orthographicSize = Mathf.Lerp(
                startSize,
                targetSize,
                t
            );

            yield return null;
        }

        mc.transform.position = targetPosition;
        mc.orthographicSize = targetSize;
    }

    IEnumerator PowerAttackRoutine()
    {

        if (warningUI != null)
            warningUI.SetActive(true);

        yield return new WaitForSeconds(warningDuration);

        if (warningUI != null)
            warningUI.SetActive(false);

        zoomedCameraPosition = new Vector3(
            transform.position.x,
            transform.position.y - legFocusOffset,
            originalCameraPosition.z
        );

        yield return StartCoroutine(
            AnimateCamera(
                zoomedCameraPosition,
                zoomedCameraSize,
                cameraZoomDuration
            )
        );

        animator.SetBool(EnemyRun, true);

        float initialDistance = Mathf.Abs(
            rb.position.x - playerRb.position.x
        );

        float runDistance = Mathf.Max(
            initialDistance - attackDistance,
            0.01f
        );

        while (Mathf.Abs(rb.position.x - playerRb.position.x) > attackDistance)
        {
            Vector2 targetPosition = new Vector2(
                playerRb.position.x + attackDistance,
                rb.position.y
            );

            rb.position = Vector2.MoveTowards(
                rb.position,
                targetPosition,
                runSpeed * Time.fixedDeltaTime
            );

            float remainingDistance = Mathf.Abs(
                rb.position.x - playerRb.position.x
            );

            float progress = Mathf.Clamp01(
                (initialDistance - remainingDistance) / runDistance
            );

            mc.transform.position = Vector3.Lerp(
                zoomedCameraPosition,
                originalCameraPosition,
                progress
            );

            mc.orthographicSize = Mathf.Lerp(
                zoomedCameraSize,
                originalCameraSize,
                progress
            );

            yield return new WaitForFixedUpdate();
        }

        rb.linearVelocity = Vector2.zero;
        animator.SetBool(EnemyRun, false);

        mc.transform.position = originalCameraPosition;
        mc.orthographicSize = originalCameraSize;

        animator.SetTrigger(EnemyPowerAttack);

        previousTimeScale = Time.timeScale;
        Time.timeScale = slowMotionScale;

        yield return new WaitForSecondsRealtime(slowMotionDuration);

        Time.timeScale = previousTimeScale;


        yield return new WaitForSeconds(powerAttackDuration);

        counterAttackstart = false;
    }
}
