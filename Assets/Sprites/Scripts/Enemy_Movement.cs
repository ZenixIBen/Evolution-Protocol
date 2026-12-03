using System.Collections;
using System.Collections.Generic;
using UnityEditor.Tilemaps;
using UnityEngine;

public class Enemy_Movement : MonoBehaviour
{
    public float speed;
    public float attackRange = 2;
    public float attackCooldown = 2;
    public float attackWindup = 1;
    public float playerDetectRange = 5;
    public Transform detectionPoint;
    public LayerMask playerLayer;
    public int maxHealth = 3;
    private int currentHealth;

    private float attackCooldownTimer;
    private float attackWindupTimer;
    private bool attackPending;
    private int facingDirection = -2; // 2 for right, -2 for left
    private EnemyState enemyState;


    private Rigidbody2D rb;
    private Transform Player;
    private Animator anim;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        currentHealth = maxHealth;
        ChangeState(EnemyState.Idle);

    }

    void Update()
    {
        if (attackCooldownTimer > 0)
        {
            attackCooldownTimer -= Time.deltaTime;
        }

        CheckForPlayer();

        if (attackPending)
        {
            attackWindupTimer -= Time.deltaTime;
            if (attackWindupTimer <= 0)
            {
                attackPending = false;
                if (enemyState == EnemyState.Attacking &&
                    Player != null &&
                    Vector2.Distance(transform.position, Player.position) <= attackRange)
                {
                    Enemy_Combat combat = GetComponent<Enemy_Combat>();
                    if (combat != null)
                    {
                        combat.Attack();
                    }
                }
            }
        }

        if (enemyState == EnemyState.Chasing)
        {
            Chase();
        }
        else if (enemyState == EnemyState.Attacking)
        {
            //attacky stuff
            rb.linearVelocity = Vector2.zero;
        }
    }

    void Chase()
    {
        if (Player == null)
        {
            return;
        }
        if ((Player.position.x > transform.position.x && facingDirection == -2) ||
            (Player.position.x < transform.position.x && facingDirection == 2))
        {
            Flip();
        }

        Vector2 direction = (Player.position - transform.position).normalized;
        rb.linearVelocity = direction * speed;
    }

    void Flip()
    {
        facingDirection *= -1;
        transform.localScale = new Vector3(transform.localScale.x * -1, transform.localScale.y, transform.localScale.z);
    }

    //if player enters Enemy detection range
    private void CheckForPlayer()
    {
        if (detectionPoint == null)
        {
            return;
        }

        Collider2D[] hits = Physics2D.OverlapCircleAll(detectionPoint.position, playerDetectRange, playerLayer);

        if (hits.Length > 0)
        {
            Player = hits[0].transform;

            if (Vector2.Distance(transform.position, Player.position) <= attackRange)
            {
                if (enemyState != EnemyState.Attacking)
                {
                    ChangeState(EnemyState.Attacking);
                }
                if (rb != null)
                {
                    rb.linearVelocity = Vector2.zero;
                }

                if (attackCooldownTimer <= 0 && !attackPending)
                {
                    attackPending = true;
                    attackWindupTimer = attackWindup;
                    attackCooldownTimer = attackCooldown;
                    anim.Play("attack", 0, 0f);
                }
            }
            else
            {
                attackPending = false;
                if (enemyState != EnemyState.Chasing)
                {
                    ChangeState(EnemyState.Chasing);
                }
            }
        }

        else
        {
            attackPending = false;
            Player = null;
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }
            ChangeState(EnemyState.Idle);
        }
    }

    public void TakeDamage(int damage)
    {
        if (damage <= 0)
        {
            return;
        }

        currentHealth -= damage;
        if (currentHealth <= 0)
        {
            Destroy(gameObject);
        }
    }



    void ChangeState(EnemyState newState)
    {
        //Exit current Animation
        if (enemyState == EnemyState.Idle)
            anim.SetBool("isIdle", false);
        else if (enemyState == EnemyState.Chasing)
            anim.SetBool("isChasing", false);
        else if (enemyState == EnemyState.Attacking)
            anim.SetBool("isAttacking", false);

        //Update animation state
        enemyState = newState;

        // Update new animation
        if (enemyState == EnemyState.Idle)
            anim.SetBool("isIdle", true);
        else if (enemyState == EnemyState.Chasing)
            anim.SetBool("isChasing", true);
        else if (enemyState == EnemyState.Attacking)
        {
            anim.SetBool("isAttacking", true);
            anim.Play("attack", 0, 0f);
        }
    }

    private void OnDrawGizmosSelected()
{
    if (detectionPoint != null)
    {
        // Player detection range
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(detectionPoint.position, playerDetectRange);
    }

    // Slime attack distance
    Gizmos.color = Color.yellow;
    Gizmos.DrawWireSphere(transform.position, attackRange);
}
}

public enum EnemyState
{
    Idle,
    Chasing,
    Attacking,
}