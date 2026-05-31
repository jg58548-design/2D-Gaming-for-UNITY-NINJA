using UnityEngine;
using System.Collections;

public class SkeletonEnemy : MonoBehaviour
{
    [Header("적 설정")]
    public float health = 100f;
    public float speed = 2f;
    public float attackRange = 0.15f;
    public float attackDamage = 20f;
    public float attackCooldown = 2f;

    [Header("넉백 설정")]
    public float knockbackForce = 20f;      // 넉백 힘 증가 (10 → 20)
    public float knockbackDuration = 0.5f;  // 넉백 지속시간 증가 (0.3 → 0.5)
    public float knockbackUpForce = 8f;     // 위쪽 넉백 힘 증가 (3 → 8)

    [Header("카메라 활성화 설정")]
    public float activationDistance = 12f;

    [Header("데미지 이펙트")]
    public Color damageColor = Color.red;
    public float damageDuration = 0.2f;

    private Animator animator;
    private Transform player;
    private Rigidbody2D rb;
    private bool isDead = false;
    private bool isAttacking = false;
    private bool canAttack = true;
    private bool isKnockedBack = false;
    private bool isActive = true;  // 기본적으로 활성화
    private float lastAttackTime;
    private float distanceToPlayer;
    private Color originalColor;
    private SpriteRenderer spriteRenderer;

    void Start()
    {
        // 컴포넌트 가져오기
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();

        // Rigidbody2D가 없으면 추가
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            Debug.Log("Rigidbody2D가 자동으로 추가되었습니다.");
        }

        // 원본 색상 저장
        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }

        // 스케일을 0.1로 고정 설정
        transform.localScale = new Vector3(0.1f, 0.1f, 1f);

        // 플레이어 찾기
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
        }
        else
        {
            Debug.LogWarning("Player를 찾을 수 없습니다! Player 태그를 확인하세요.");
        }
    }

    void Update()
    {
        // 죽었거나 넉백 중이면 아무것도 하지 않음
        if (isDead || player == null || isKnockedBack) return;

        // 간단한 카메라 거리 체크 (에러 방지)
        CheckSimpleCameraDistance();

        // 비활성화 상태면 멈춤
        if (!isActive) return;

        // 공격 쿨다운 업데이트
        if (!canAttack && Time.time - lastAttackTime >= attackCooldown)
        {
            canAttack = true;
        }

        // 플레이어와의 거리 계산
        distanceToPlayer = Vector2.Distance(transform.position, player.position);

        if (distanceToPlayer <= attackRange && canAttack && !isAttacking)
        {
            // 가까우면 공격
            AttackPlayer();
        }
        else if (distanceToPlayer > attackRange && !isAttacking)
        {
            // 멀면 추적
            if (animator != null)
            {
                animator.SetBool("Attack", false);
            }
            MoveToPlayer();
        }

        // 애니메이터에 거리 정보 전달
        if (animator != null)
        {
            animator.SetFloat("Speed", distanceToPlayer > attackRange ? speed : 0f);
        }
    }

    // 간단한 카메라 거리 체크 (에러 방지 버전)
    void CheckSimpleCameraDistance()
    {
        // 메인 카메라 안전하게 찾기
        Camera cam = Camera.main;
        if (cam == null)
        {
            // 카메라를 찾을 수 없으면 항상 활성화
            isActive = true;
            return;
        }

        try
        {
            // 카메라와의 거리 계산
            float distanceToCamera = Vector2.Distance(transform.position, cam.transform.position);

            // 활성화 거리 내에 있으면 활성화
            isActive = distanceToCamera <= activationDistance;
        }
        catch
        {
            // 에러 발생 시 항상 활성화
            isActive = true;
        }
    }

    // 플레이어 쪽으로 이동
    void MoveToPlayer()
    {
        Vector2 direction = (player.position - transform.position).normalized;

        // Rigidbody2D를 사용한 이동
        if (rb != null)
        {
            rb.velocity = new Vector2(direction.x * speed, rb.velocity.y);
        }

        // 스프라이트 방향 바꾸기 (0.1 스케일 유지)
        if (direction.x > 0)
            transform.localScale = new Vector3(0.1f, 0.1f, 1f);
        else if (direction.x < 0)
            transform.localScale = new Vector3(-0.1f, 0.1f, 1f);
    }

    // 플레이어 공격
    void AttackPlayer()
    {
        isAttacking = true;
        canAttack = false;
        lastAttackTime = Time.time;

        if (animator != null)
        {
            animator.SetBool("Attack", true);
        }

        Debug.Log("해골이 플레이어를 공격!");

        // 실제로 플레이어에게 데미지 주기
        EnhancedPlayerController playerController = player.GetComponent<EnhancedPlayerController>();
        if (playerController != null)
        {
            playerController.TakeDamage(attackDamage);
        }

        // 공격 상태 리셋
        StartCoroutine(ResetAttackState());
    }

    IEnumerator ResetAttackState()
    {
        yield return new WaitForSeconds(1f);
        isAttacking = false;
        if (animator != null)
        {
            animator.SetBool("Attack", false);
        }
    }

    // 데미지 받기 (넉백 포함)
    public void TakeDamage(float damage, Vector2 knockbackDirection)
    {
        if (isDead) return;

        health -= damage;

        if (animator != null)
        {
            animator.SetTrigger("Hit");
        }

        Debug.Log($"해골이 {damage} 데미지를 받았습니다. 남은 체력: {health}");

        // 넉백 적용
        ApplyKnockback(knockbackDirection);

        // 데미지 시각 효과 (빨간색)
        StartCoroutine(DamageEffect());

        if (health <= 0)
        {
            Die();
        }
    }

    // 기존 버전 호환성
    public void TakeDamage(float damage)
    {
        Vector2 knockbackDir = Vector2.zero;
        if (player != null)
        {
            knockbackDir = ((Vector2)transform.position - (Vector2)player.position).normalized;
        }
        TakeDamage(damage, knockbackDir);
    }

    // 넉백 적용 (더 강하게!)
    void ApplyKnockback(Vector2 direction)
    {
        if (rb == null) return;

        isKnockedBack = true;

        if (direction.magnitude == 0)
        {
            direction = Vector2.right;
        }

        // 더 강한 넉백 힘 적용
        Vector2 knockbackVelocity = direction * knockbackForce + Vector2.up * knockbackUpForce;
        rb.velocity = knockbackVelocity;

        Debug.Log($"강한 넉백 적용! 방향: {direction}, 힘: {knockbackForce}");

        StartCoroutine(EndKnockback());
    }

    // 넉백 종료
    IEnumerator EndKnockback()
    {
        yield return new WaitForSeconds(knockbackDuration);
        isKnockedBack = false;

        if (rb != null)
        {
            rb.velocity = new Vector2(rb.velocity.x * 0.5f, rb.velocity.y);
        }
    }

    // 데미지 시각 효과 (빨간색으로 변화)
    IEnumerator DamageEffect()
    {
        if (spriteRenderer != null)
        {
            // 빨간색으로 변경
            spriteRenderer.color = damageColor;

            Debug.Log("해골이 빨간색으로 변했습니다!");

            // 설정된 시간만큼 대기
            yield return new WaitForSeconds(damageDuration);

            // 원래 색으로 복구
            spriteRenderer.color = originalColor;

            Debug.Log("해골 색상이 원래대로 돌아왔습니다!");
        }
        else
        {
            Debug.LogWarning("SpriteRenderer가 없어서 색상 변경을 할 수 없습니다!");
        }
    }

    // 죽음 처리
    void Die()
    {
        isDead = true;
        isKnockedBack = false;

        if (animator != null)
        {
            animator.SetBool("Death", true);
        }

        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.isKinematic = true;
        }

        Debug.Log("해골이 죽었습니다!");
        Destroy(gameObject, 3f);
    }
}