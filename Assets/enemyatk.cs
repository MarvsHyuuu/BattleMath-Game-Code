using UnityEngine;
using System.Collections;

public class EnemyAttackSinglePlayer_MoveParent : MonoBehaviour
{
    [Header("References")]
    public Animator enemyAnimator;   // Animator on the enemy
    public Animator playerAnimator;  // Animator on the player
    public Transform moveObject;     // Object to move (parent of enemy)

    [Header("Movement Settings")]
    public float attackX = -0.81f;
    public float defaultX = 1.58f;
    public float moveSpeed = 5f;
    public float attackDuration = 0.5f;   // Time isAtk stays true
    public float stayDuration = 0.3f;     // Time to stay at attack position

    private bool isAttacking = false;

    void Update()
    {
        // Trigger attack only if player is hit and enemy is not attacking
        if (playerAnimator.GetBool("isHit") && !isAttacking)
        {
            StartCoroutine(AttackAndMove());
        }

        // Ensure enemy isAtk is false if player not hit and not currently attacking
        if (!playerAnimator.GetBool("isHit") && !isAttacking)
        {
            enemyAnimator.SetBool("isAtk", false);
        }
    }

    private IEnumerator AttackAndMove()
    {
        isAttacking = true;

        // Move parent to attackX
        while (Mathf.Abs(moveObject.position.x - attackX) > 0.01f)
        {
            moveObject.position = Vector3.Lerp(
                moveObject.position,
                new Vector3(attackX, moveObject.position.y, moveObject.position.z),
                moveSpeed * Time.deltaTime
            );
            yield return null;
        }

        // Trigger attack
        enemyAnimator.SetBool("isAtk", true);

        // Wait for attack duration
        yield return new WaitForSeconds(attackDuration);

        // Stay at attack position
        yield return new WaitForSeconds(stayDuration);

        // Stop attack
        enemyAnimator.SetBool("isAtk", false);

        // Return to default position
        while (Mathf.Abs(moveObject.position.x - defaultX) > 0.01f)
        {
            moveObject.position = Vector3.Lerp(
                moveObject.position,
                new Vector3(defaultX, moveObject.position.y, moveObject.position.z),
                moveSpeed * Time.deltaTime
            );
            yield return null;
        }

        isAttacking = false;
    }
}
