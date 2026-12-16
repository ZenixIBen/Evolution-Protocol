using System.Collections;
using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController2D : MonoBehaviour
{

    public int facingDirection = 1; // 1 for right, -1 for left
    public string attackTrigger = "Attack";
    public Transform attackPoint;
    public float attackRange = 0.5f;
    public LayerMask enemyLayers;

    public Rigidbody2D rb;
    public Animator anim;

    private Vector2 movement;
    private bool isKnockedBack;
    private GameStateController _gameState;

    private void OnEnable()
    {
        _gameState = GameStateController.Instance;
        if (_gameState != null) _gameState.StateChanged += ClearMovement;
    }

    private void OnDisable()
    {
        if (_gameState != null) _gameState.StateChanged -= ClearMovement;
        ClearMovement();
    }

    private void ClearMovement()
    {
        movement = Vector2.zero;
    }

    // Called by the new Input System
    public void OnMove(InputValue value)
    {
        movement = GameStateController.GameplayBlocked ? Vector2.zero : value.Get<Vector2>();
    }

    public void OnAttack(InputValue value)
    {
        if (GameStateController.GameplayBlocked || !value.isPressed)
        {
            return;
        }

        if (anim != null)
        {
            anim.SetTrigger(attackTrigger);
        }

        if (StatsManager.Instance == null || StatsManager.Instance.damage <= 0)
        {
            return;
        }

        if (attackPoint == null)
        {
            attackPoint = transform.Find("AttackPoint");
            if (attackPoint == null)
            {
                Debug.LogError("Player AttackPoint is not assigned and no child named AttackPoint was found.", this);
                return;
            }
        }

        Collider2D[] hits = Physics2D.OverlapCircleAll(attackPoint.position, attackRange, enemyLayers);
        foreach (Collider2D hit in hits)
        {
            if (hit.isTrigger)
            {
                continue;
            }

            Enemy_Movement enemy = hit.GetComponentInParent<Enemy_Movement>();
            if (enemy == null ||
                (enemy.transform.position.x - transform.position.x) * facingDirection <= 0)
            {
                continue;
            }

            enemy.TakeDamage(StatsManager.Instance.damage);
            break;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (attackPoint == null)
        {
            return;
        }

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(attackPoint.position, attackRange);
    }

    private void FixedUpdate()
    {
        if (GameStateController.GameplayBlocked) return;
        if (rb != null && isKnockedBack == false)
        {
            if (anim != null)
            {
                anim.SetFloat("horizontal", Mathf.Abs(movement.x));
                anim.SetFloat("vertical", Mathf.Abs(movement.y));
            }

            if (movement.x > 0 && transform.localScale.x < 0 ||
                (movement.x < 0 && transform.localScale.x > 0))
            {
                Flip();
            }

            if (StatsManager.Instance != null)
            {
                rb.linearVelocity = movement * StatsManager.Instance.speed;
            }
        }
    }


    void Flip()
    {
        facingDirection *= -1;
        Vector3 scale = transform.localScale;
        scale.x *= -1;
        transform.localScale = scale;
    }

    public void Knockback(Transform enemy, float force, float stunTime)
    {
        if (GameStateController.GameplayBlocked) return;
        isKnockedBack = true;
        Vector2 direction = transform.position - enemy.position;
        if (rb != null)
        {
            rb.linearVelocity = direction.normalized * force;
            StartCoroutine(KnockbackCounter(stunTime));
        }

    }



    IEnumerator KnockbackCounter(float stunTime)
    {
        yield return new WaitForSeconds(stunTime);
        rb.linearVelocity = Vector2.zero;
        isKnockedBack = false;
    }


}


