using UnityEngine;
using System.Collections;
using System;
public class EarlyEnemyAi : MonoBehaviour, IEnemy
{
    [SerializeField] EnemyData enemyData;
    [SerializeField] int powerAttackHealthThreshold = 30;
    Transform playerTransform;
    PlayerCombat playerCombat;
    EnemyHealth enemyHealth;
    float distance;
    bool ReactTOPlayer = false;
    bool isDefending = false;
    bool iscounterattack = false;
    public bool IScounterattack => iscounterattack;
    public event Action CounterAttack;
    Vector2 currentposition;
    PowerAttackController powerAttackController;
    Animator animator;
    Rigidbody2D rb;
    bool lockAction = false;
    bool isMoveing;
    bool isRunning;
    bool isAttacking = false;
    const string EnemyRun = "Run";
    const string EnemyPowerAttack = "PowerAttack";
    public Transform EnemyTransform => transform;
    public bool IsDefending => isDefending;

    public EnemyData Enemydata => enemyData;

    BoxCollider2D[] Hitbox;
    const string attack1 = "Attack1";
    const string attack2 = "Attack2";
    const string attack3 = "Attack3";
    public bool IsAttacking => isAttacking;

    public bool IsStrikeActive
    {
        get
        {
            if (Hitbox == null) return false;

            foreach (var hb in Hitbox)
            {
                if (hb.enabled) return true;
            }
            return false;
        }
    }
    public void LockAction(float duration)
    {
        StartCoroutine(LockActionRoutine(duration));
    }

    IEnumerator LockActionRoutine(float duration)
    {
        lockAction = true;
        yield return new WaitForSeconds(duration);
        lockAction = false;
    }


    public void StopFighting()
    {
        rb.linearVelocity = Vector2.zero;
        animator.SetBool("Iswalking", false);
        animator.SetBool(EnemyRun, false);
        lockAction = true;
        StopAllCoroutines();
        Debug.Log("StopFighting called on " + name);

    }
    void Start()
    {
        playerTransform = GameObject.FindGameObjectWithTag("Player").transform;
        powerAttackController = GetComponent<PowerAttackController>();
        enemyHealth = GetComponent<EnemyHealth>();
        playerCombat = playerTransform.GetComponent<PlayerCombat>();
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        Hitbox = GetComponentsInChildren<BoxCollider2D>();
        Hitbox[0].enabled = false;
        Hitbox[1].enabled = false;
        Hitbox[2].enabled = false;
        StartCoroutine(EnemyAttackLoop());
    }

    void FixedUpdate()
    {
        if (lockAction)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (powerAttackController.IsCounterAttackRunning)
        {
            return;
        }

        currentposition = rb.position;
        Vector2 direction = (playerTransform.position - transform.position).normalized;
        distance = Vector2.Distance(playerTransform.position, transform.position);

        if (distance <= enemyData.attackRange)
        {
            isMoveing = false;
            isRunning = false;
            rb.linearVelocity = Vector2.zero;
        }

        else if (distance > enemyData.rundistance)
        {
            isRunning = true;
            isMoveing = false;
            rb.linearVelocity = direction * enemyData.moveSpeed;
        }
        else
        {
            isMoveing = true;
            isRunning = false;
            rb.linearVelocity = direction * enemyData.moveSpeed;
        }

        AnimationStates();
        AttacknDefendState();

    }

    private void AttacknDefendState()
    {
        if (playerCombat.IsAttacking && !ReactTOPlayer)
        {
            ReactTOPlayer = true;
            if (playerCombat.CurrentAttack == PlayerCombat.AttackType.Attack1 ||
                playerCombat.CurrentAttack == PlayerCombat.AttackType.Attack2)
            {
                StartCoroutine(EnemyReactionToPlayerAttack());
            }

            else if (playerCombat.CurrentAttack == PlayerCombat.AttackType.PowerAttack)
            {
                StartCoroutine(EnemyReactionToPlayerAttack());
            }

            else if (playerCombat.CurrentAttack == PlayerCombat.AttackType.SuperPowerAttack)
            {
                StartCoroutine(EnemyReactionToPlayerAttack());
            }
        }

        if (!playerCombat.IsAttacking)
        {
            ReactTOPlayer = false;
        }

        if (playerCombat.IsDefending)
        {
            isAttacking = false;
        }
    }

    void NormalAttack()
    {
        int randomAttack = UnityEngine.Random.Range(0, 100);

        isAttacking = true;

        if (randomAttack < 50)
        {
            animator.SetTrigger(attack1);
        }
        else
        {
            animator.SetTrigger(attack2);
        }
    }
    void AnimationStates()
    {

        if (isMoveing)
        {
            animator.SetBool("Iswalking", true);
            animator.SetBool(EnemyRun, false);
        }
        else if (isRunning)
        {
            animator.SetBool(EnemyRun, true);
            animator.SetBool("Iswalking", false);
        }
        else
        {
            animator.SetBool("Iswalking", false);
            animator.SetBool(EnemyRun, false);
        }

    }


    IEnumerator EnemyAttackLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(enemyData.attackFrequency);

            if (distance <= enemyData.attackRange &&
                !isAttacking &&
                !isDefending)
            {
                NormalAttack();
            }
        }
    }

    IEnumerator EnemyReactionToPlayerAttack()
    {
        yield return new WaitForSeconds(enemyData.reactionTime);

        if (distance > enemyData.attackRange ||
            isAttacking ||
            isDefending)
        {
            yield break;
        }

        float defenseRoll = UnityEngine.Random.Range(0f, 100f);

        if (defenseRoll <= enemyData.defenseTendency)
        {
            isDefending = true;
            animator.SetTrigger("Defend");
            yield break;
        }

        float counterRoll = UnityEngine.Random.Range(0f, 100f);

        if (enemyHealth != null &&
            enemyHealth.CurrentHealth < powerAttackHealthThreshold &&
            counterRoll <= enemyData.counterAttackTendency)
        {
            isAttacking = true;
            iscounterattack = true;
            CounterAttack?.Invoke();

            // wait for the power attack sequence to finish, then reset flags
            while (powerAttackController.IsCounterAttackRunning)
            {
                yield return null;
            }

            iscounterattack = false;
            isAttacking = false;
            yield break;
        }

        float aggressionRoll = UnityEngine.Random.Range(0f, 100f);

        if (aggressionRoll <= enemyData.aggression)
        {
            NormalAttack();
        }
    }
    public void EnableHitboxone()
    {
        Hitbox[0].enabled = true;
    }

    public void DisableHitboxone()
    {
        Hitbox[0].enabled = false;
        isAttacking = false;
    }

    public void Enablehitboxtwo()
    {
        Hitbox[1].enabled = true;
    }

    public void Disablehitboxtwo()
    {
        Hitbox[1].enabled = false;
        isAttacking = false;
    }

    public void Enablehitboxthree()
    {
        Hitbox[2].enabled = true;
    }

    public void Disablehitboxthree()
    {
        Hitbox[2].enabled = false;
        iscounterattack = false;
        isAttacking = false;
    }

    public void DefendFinished()
    {
        isDefending = false;
    }
}