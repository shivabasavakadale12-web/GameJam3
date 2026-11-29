using System.Collections;
using UnityEngine;

public class PowerAttackController : MonoBehaviour
{
    PlayerMovement player;
    Rigidbody2D rb;
    Rigidbody2D playerRb;
    Animator animator;
    bool counterAttackstart = false;
    public bool IsCounterAttackRunning => counterAttackstart;
    Camera mc;
    [SerializeField] float anticipationDuration;
    IEnemy enemy;
    void Start()
    {
        player = FindAnyObjectByType<PlayerMovement>();
        playerRb = player.GetComponent<Rigidbody2D>();
        mc = Camera.main;
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();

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
    }

    public void StartCounterAttack()
    {
        if (counterAttackstart) return;
        counterAttackstart = true;
        SnapToAttackPosition();
        StartCoroutine(PowerAttackRoutine());
    }

    void PreparePowerAttackPositions()
    {

    }

    public void SnapToAttackPosition()
    {
        Vector3 playerPosition = player.transform.position;
        playerPosition = new Vector3(-1f, 0f, 0f);
        playerRb.position = playerPosition;
        float d = Random.Range(7f, 8f);

        float enemyX = playerPosition.x + d;
        rb.position = new Vector2(enemyX, rb.position.y);
    }

    IEnumerator PowerAttackRoutine()
    {
        animator.SetTrigger("CounterAnti");

        yield return new WaitForSeconds(anticipationDuration);

        animator.SetBool("Run", true);

        // TODO: Move enemy toward player

        // 3. Stop running and trigger power attack
        animator.SetBool("Run", false);
        animator.SetTrigger("PowerAttack");

        // TODO: Wait for attack and handle recoil
    }
}
