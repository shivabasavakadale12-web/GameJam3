using System;
using System.Collections;
using UnityEngine;


public class AdvancedEnemyAI : MonoBehaviour, IEnemy
{
    [SerializeField] EnemyData enemyData;

    PlayerCombat player;
    Transform playerTransform;
    Rigidbody2D rb;
    Animator animator;
    public Transform EnemyTransform => transform;
    bool wasPlayerAttacking;
    bool isPlayerAttacking;
    public bool isAttacking = false;
    public bool isDefending = false;
    float distance;
    public float moveSpeed;
    public float runspeed;
    public float attackfrequency;
    float reactiontime;
    public BoxCollider2D[] hitbox;
    const string walk = "Walk";
    const string EnemyRun = "Run";
    const string defend = "Defend";
    const string EnemyPowerAttack = "PowerAttack";

    bool hasWalkParam;
    bool hasDefendParam;
    public event Action CounterAttack;
    bool lockAction = false;
    bool counterAttack = false;
    public int CurrentHitboxIndex { get; set; }

    AdvancedEnemyAiHealth health;
    PowerAttackController powerAttackController;
    AdvancedEnemyState currentstate;
    AdvabcedEnemyAttackStatee attackstate;
    AdvancedEnemyAiDefenseState defenseState;
    AdvancedEnemyAiCounterAttackState CounterAttackState;

    public Animator Animator => animator;
    public Rigidbody2D Rigidbody => rb;
    public EnemyData Enemydata => enemyData;
    public AdvancedEnemyAiHealth Health => health;
    public Transform PlayerTransform => playerTransform;
    public float Distance => distance;
    bool stopAction = false;
    public bool IsAttacking => isAttacking;
    public bool IsStrikeActive
    {
        get
        {
            if (hitbox == null) return false;

            foreach (var hb in hitbox)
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
    public void StopFighting()
    {
        stopAction = true;
        rb.linearVelocity = Vector2.zero;
        animator.SetBool(walk, false);
        animator.SetBool(EnemyRun, false);
        Debug.Log("StopFighting called on " + name);
    }

        IEnumerator LockActionRoutine(float duration)
    {
        lockAction = true;
        yield return new WaitForSeconds(duration);
        counterAttack = false;
        lockAction = false;
    }   


    void Start()
    {
        if(lockAction )
        {
            return;
        }
        reactiontime = 0f;
        attackfrequency = enemyData.attackFrequency;
        moveSpeed = enemyData.moveSpeed;
        runspeed = enemyData.runspeed;

        CounterAttackState = new AdvancedEnemyAiCounterAttackState(this);
        defenseState = new AdvancedEnemyAiDefenseState(this);
        attackstate = new AdvabcedEnemyAttackStatee(this);

        powerAttackController = GetComponent<PowerAttackController>();
        health = GetComponent<AdvancedEnemyAiHealth>();
        hitbox = GetComponentsInChildren<BoxCollider2D>();

        foreach (var hb in hitbox)
        {
            hb.enabled = false;
        }

        playerTransform = GameObject.FindGameObjectWithTag("Player").transform;
        player = playerTransform.GetComponent<PlayerCombat>();
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();

        foreach (var p in animator.parameters)
        {
            if (p.name == walk) hasWalkParam = true;
            if (p.name == defend) hasDefendParam = true;
        }
    }

    void FixedUpdate()
    {
        if (stopAction || powerAttackController.IsCounterAttackRunning) return;

        Vector2 direction =
         (playerTransform.position - transform.position).normalized;

        distance = Vector2.Distance(transform.position, playerTransform.position);

        if (distance <= enemyData.attackRange)
        {
            if (hasWalkParam) animator.SetBool(walk, false);
            animator.SetBool(EnemyRun, false);

            rb.linearVelocity = Vector2.zero;

            if (currentstate == null)
            {
                ChangeToAttack();
            }

            DecideWhatToDo();
        }

        else if (distance > enemyData.rundistance)
        {
            animator.SetBool(EnemyRun, true);
            if (hasWalkParam) animator.SetBool(walk, false);

            rb.linearVelocity = direction * runspeed;
        }

        else
        {
            if (hasWalkParam) animator.SetBool(walk, true);
            animator.SetBool(EnemyRun, false);

            rb.linearVelocity = direction * moveSpeed;
        }

        if (currentstate != null)
        {
            currentstate.Update();
        }

    }

    public void ChangeState(AdvancedEnemyState newstate)
    {
        if (currentstate == newstate)
            return;

        if (currentstate != null)
        {
            currentstate.Exit();
        }

        currentstate = newstate;
        currentstate.Enter();
    }

    public void ChangeToAttack()
    {
        ChangeState(attackstate);
    }

    public void ChangeToDefense()
    {
        ChangeState(defenseState);
    }

    public void ChangeToCounter()
    {
        
        counterAttack = true;
        ChangeState(CounterAttackState);
    }

    public void SetCurrentHitbox(int index)
    {
        CurrentHitboxIndex = index;
    }

    public void AttackingDone()
    {
        if (stopAction) return;
        isAttacking = false;
    }


    public void DefendingDone()
    {
        if (stopAction) return;
        isDefending = false;
        ChangeToAttack();
    }

    public void CounterDone()
    {
        if (stopAction) return;
        counterAttack = false;
        ChangeToAttack();
    }


    void DecideWhatToDo()
    {
        if (health.IsHurt) return;

        reactiontime += Time.fixedDeltaTime;

        if (PlayerCombat.AttackType.None == player.CurrentAttack)
        {
            isPlayerAttacking = false;
        }

        else
        {
            isPlayerAttacking = true;
        }


        if (!wasPlayerAttacking && isPlayerAttacking && !isDefending && hasDefendParam)
        {
            ChangeToDefense();
        }


        if (wasPlayerAttacking && !isPlayerAttacking && !isAttacking && !counterAttack)
        {
            ChangeToCounter();
        }

        wasPlayerAttacking = isPlayerAttacking;


    }
}