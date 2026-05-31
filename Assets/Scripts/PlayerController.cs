using UnityEngine;
using System.Collections;

public class EnhancedPlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 5f;
    public float jumpForce = 10f;
    public float doubleJumpForce = 8f; // 더블 점프는 조금 약하게
    public float dashForce = 15f;
    public float dashDuration = 0.2f;
    public float dashCooldown = 1f;

    [Header("Combat Settings")]
    public float attackDamage = 25f;
    public float attackRange = 1.5f;
    public float attackCooldown = 0.5f;
    public float health = 100f;
    public float maxHealth = 100f;

    [Header("Damage Effect Settings")]
    public Color damageColor = Color.red;
    public float damageDuration = 0.3f;

    [Header("Stealth Settings")]
    public bool enableStealth = true;
    public float stealthSpeed = 2.5f;

    [Header("Jump Settings")]
    public int maxJumpCount = 2; // 최대 점프 횟수 (1: 일반 점프만, 2: 더블 점프까지)

    [Header("Wall Settings")]
    public bool enableWallSlide = true; // 벽 타기 기능 활성화
    public float wallSlideSpeed = 1f; // 벽을 타고 미끄러지는 속도
    public float wallJumpForce = 10f; // 벽 점프 힘
    public float wallJumpDirectionX = 5f; // 벽 점프 시 x축 방향으로의 힘
    public float wallStickTime = 0.2f; // 벽에 붙어있는 시간

    [Header("Debug")]
    public bool showDebugInfo = true;

    // 상태 변수
    private int jumpCount = 0; // 현재 사용한 점프 횟수
    private bool isJumping = false; // 점프 중인지 여부
    private bool isGrounded = false; // 지면에 닿아 있는지 여부
    private bool wasGrounded = false; // 이전 프레임에 지면에 닿아 있었는지
    private bool isDashing = false;
    private bool canDash = true;
    private bool isStealth = false;

    // 공격 관련 변수 추가
    private bool isAttacking = false;
    private bool canAttack = true;
    private float attackCooldownTimer;
    private bool isDamaged = false;

    // 벽 타기 관련 변수
    private bool isTouchingWall = false;
    private bool isWallSliding = false;
    private float wallStickCounter;
    private int wallDirection = 0; // 벽 방향 (-1: 왼쪽, 1: 오른쪽)

    // 입력 변수
    private float horizontalInput;
    private bool facingRight = true;
    private float dashTimeLeft;
    private float dashCooldownTimer;

    // 색상 저장 변수 추가
    private Color originalColor;

    // 컴포넌트 참조
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Animator animator;

    void Start()
    {
        // 컴포넌트 가져오기
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();

        // 초기 설정
        health = maxHealth;
        originalColor = spriteRenderer.color;

        if (rb == null)
        {
            Debug.LogError("Rigidbody2D 컴포넌트가 필요합니다!");
            this.enabled = false;
            return;
        }

        if (spriteRenderer == null)
        {
            Debug.LogWarning("SpriteRenderer 컴포넌트가 없습니다. 방향 전환이 시각적으로 표시되지 않습니다.");
        }

        Debug.Log("EnhancedPlayerController 초기화 완료.");
    }

    void Update()
    {
        // 쿨다운 타이머 업데이트
        UpdateCooldowns();

        // 접지 상태와 벽 접촉 상태 체크
        CheckSurroundings();

        // 접지 상태에 따른 점프 카운트 초기화
        if (isGrounded && !wasGrounded)
        {
            // 막 착지했을 때 점프 카운트 초기화
            ResetJumpCount();
            if (showDebugInfo) Debug.Log("땅에 착지했습니다. 점프 카운트 초기화: " + jumpCount);
        }

        // 입력 처리
        ProcessInputs();

        // 벽 타기 처리
        HandleWallSlide();

        // 애니메이션 업데이트 (있을 경우)
        UpdateAnimations();

        // 이전 프레임의 접지 상태 저장
        wasGrounded = isGrounded;
    }

    void FixedUpdate()
    {
        // 공격 중이 아닐 때만 이동 가능
        if (!isDashing && !isAttacking)
        {
            HandleMovement();
        }

        // 대시 처리
        HandleDash();

        // 디버그 정보 주기적 표시
        if (showDebugInfo && Time.frameCount % 60 == 0)
        {
            Debug.Log($"상태: 체력={health}, 지면접촉={isGrounded}, 벽접촉={isTouchingWall}, 벽타기={isWallSliding}, 점프횟수={jumpCount}/{maxJumpCount}, 대시가능={canDash}, 공격가능={canAttack}");
        }
    }

    // 쿨다운 타이머 업데이트 함수 추가
    void UpdateCooldowns()
    {
        // 공격 쿨다운 처리
        if (!canAttack)
        {
            attackCooldownTimer -= Time.deltaTime;
            if (attackCooldownTimer <= 0)
            {
                canAttack = true;
            }
        }
    }

    void CheckSurroundings()
    {
        // 이전에 작성한 접지 상태 확인 로직은 유지
        // (OnCollisionEnter2D, OnCollisionExit2D, OnCollisionStay2D에서 처리)

        // 이전 상태와 현재 상태가 다를 때만 로그를 출력합니다
        if (isGrounded != wasGrounded && showDebugInfo)
        {
            Debug.Log("접지 상태 변경: " + (isGrounded ? "접지" : "공중"));
        }

        // 벽 접촉 확인
        CheckWallTouch();
    }

    void CheckWallTouch()
    {
        // 벽 접촉 여부 초기화
        isTouchingWall = false;
        wallDirection = 0;

        // 양쪽 방향으로 짧은 레이캐스트 발사
        RaycastHit2D hitRight = Physics2D.Raycast(transform.position, Vector2.right, 0.6f);
        RaycastHit2D hitLeft = Physics2D.Raycast(transform.position, Vector2.left, 0.6f);

        // 오른쪽 벽 체크
        if (hitRight.collider != null && hitRight.collider.gameObject != gameObject)
        {
            isTouchingWall = true;
            wallDirection = 1;
        }
        // 왼쪽 벽 체크
        else if (hitLeft.collider != null && hitLeft.collider.gameObject != gameObject)
        {
            isTouchingWall = true;
            wallDirection = -1;
        }

        // 디버그용 레이 시각화
        Debug.DrawRay(transform.position, Vector2.right * 0.6f, hitRight.collider != null ? Color.yellow : Color.red);
        Debug.DrawRay(transform.position, Vector2.left * 0.6f, hitLeft.collider != null ? Color.yellow : Color.red);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        // 충돌 방향 확인
        foreach (ContactPoint2D contact in collision.contacts)
        {
            // 아래쪽에서 충돌한 경우 (캐릭터가 위에 서 있음)
            if (contact.normal.y > 0.7f)
            {
                isGrounded = true;
                ResetJumpCount();
                if (showDebugInfo) Debug.Log("OnCollisionEnter2D: 땅에 착지했습니다. 점프 카운트 초기화.");
                break;
            }
            // 측면 충돌 확인 (벽 접촉)
            else if (Mathf.Abs(contact.normal.x) > 0.7f)
            {
                isTouchingWall = true;
                wallDirection = contact.normal.x > 0 ? -1 : 1; // 법선 방향에 따라 벽 방향 결정
                if (showDebugInfo) Debug.Log($"벽에 닿았습니다. 방향: {(wallDirection > 0 ? "오른쪽" : "왼쪽")}");
                break;
            }
        }
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        // 모든 충돌에서 벗어날 때마다 접지 상태 재확인
        // 다른 콜라이더와의 충돌이 남아있을 수 있으므로 바로 false로 설정하지 않음
        Collider2D[] colliders = Physics2D.OverlapCircleAll(transform.position, 0.1f);
        bool stillGrounded = false;
        bool stillTouchingWall = false;

        foreach (var collider in colliders)
        {
            if (collider.gameObject != gameObject)
            {
                // 간단한 위치 비교로 접지 상태 확인
                if (collider.transform.position.y < transform.position.y - 0.4f)
                {
                    stillGrounded = true;
                }
                // 벽 접촉 상태 확인
                else if (Mathf.Abs(collider.transform.position.x - transform.position.x) > 0.4f &&
                         Mathf.Abs(collider.transform.position.y - transform.position.y) < 0.5f)
                {
                    stillTouchingWall = true;
                }

                if (stillGrounded && stillTouchingWall) break;
            }
        }

        // 더 이상 접지 상태가 아니면 업데이트
        if (!stillGrounded)
        {
            isGrounded = false;
            if (showDebugInfo) Debug.Log("OnCollisionExit2D: 땅에서 떨어졌습니다.");
        }

        // 더 이상 벽에 닿아있지 않으면 업데이트
        if (!stillTouchingWall)
        {
            isTouchingWall = false;
            isWallSliding = false;
            wallDirection = 0;
            if (showDebugInfo) Debug.Log("OnCollisionExit2D: 벽에서 떨어졌습니다.");
        }
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        // 접지 상태를 계속 확인
        foreach (ContactPoint2D contact in collision.contacts)
        {
            // 아래쪽에서 충돌한 경우
            if (contact.normal.y > 0.7f)
            {
                if (!isGrounded)
                {
                    isGrounded = true;
                    if (!wasGrounded) // 막 착지한 경우에만
                    {
                        ResetJumpCount();
                        if (showDebugInfo) Debug.Log("OnCollisionStay2D: 땅에 착지했습니다. 점프 카운트 초기화.");
                    }
                }
                break;
            }
            // 측면 충돌 유지 확인
            else if (Mathf.Abs(contact.normal.x) > 0.7f)
            {
                isTouchingWall = true;
                wallDirection = contact.normal.x > 0 ? -1 : 1; // 법선 방향에 따라 벽 방향 결정
                break;
            }
        }
    }

    void ResetJumpCount()
    {
        jumpCount = 0;
        isJumping = false;
    }

    void ProcessInputs()
    {
        // 좌우 이동 입력
        horizontalInput = Input.GetAxisRaw("Horizontal");

        // 점프 입력 (스페이스바)
        if (Input.GetButtonDown("Jump"))
        {
            // 벽에 붙어있다면 벽 점프 시도
            if (isWallSliding)
            {
                WallJump();
            }
            // 그렇지 않으면 일반 점프 시도
            else
            {
                TryJump();
            }
        }

        // 공격 입력 (마우스 왼쪽 클릭) - 추가
        if (Input.GetMouseButtonDown(0) && canAttack && !isAttacking)
        {
            Attack();
        }

        // 스테이스 모드 토글 (C키)
        if (Input.GetKeyDown(KeyCode.C) && enableStealth)
        {
            ToggleStealth();
        }

        // 대시 입력 (Left Shift 키)
        if (Input.GetKeyDown(KeyCode.LeftShift) && canDash && !isDashing)
        {
            StartDash();
        }
    }

    // 공격 함수 추가
    void Attack()
    {
        isAttacking = true;
        canAttack = false;
        attackCooldownTimer = attackCooldown;

        if (animator != null)
        {
            animator.SetTrigger("attack");
        }

        if (showDebugInfo)
            Debug.Log("플레이어 공격!");

        // 공격 범위 내의 적들에게 데미지
        AttackEnemiesInRange();

        // 공격 애니메이션 종료 후 상태 리셋
        StartCoroutine(ResetAttackState());
    }

    // 적 공격 함수 수정 (넉백 방향 추가)
    void AttackEnemiesInRange()
    {
        // 공격 방향 설정
        Vector2 attackDirection = facingRight ? Vector2.right : Vector2.left;
        Vector2 attackPosition = (Vector2)transform.position + attackDirection * (attackRange / 2);

        // 공격 범위 내의 적들 찾기
        Collider2D[] enemies = Physics2D.OverlapCircleAll(attackPosition, attackRange);

        foreach (Collider2D enemy in enemies)
        {
            if (enemy.CompareTag("Enemy"))
            {
                SkeletonEnemy skeletonEnemy = enemy.GetComponent<SkeletonEnemy>();
                if (skeletonEnemy != null)
                {
                    // 넉백 방향 계산 (플레이어에서 적 방향)
                    Vector2 knockbackDirection = ((Vector2)enemy.transform.position - (Vector2)transform.position).normalized;

                    // 데미지와 넉백 방향 전달
                    skeletonEnemy.TakeDamage(attackDamage, knockbackDirection);

                    if (showDebugInfo) Debug.Log($"적에게 {attackDamage} 데미지! 넉백 방향: {knockbackDirection}");
                }
            }
        }
    }

    // 공격 상태 리셋 코루틴 추가
    IEnumerator ResetAttackState()
    {
        yield return new WaitForSeconds(0.3f); // 공격 애니메이션 시간
        isAttacking = false;
    }

    // 데미지 받기 함수 추가 (적에게서 호출)
    public void TakeDamage(float damage)
    {
        if (isDamaged) return; // 이미 피격 중이면 무시

        health -= damage;
        health = Mathf.Max(0, health); // 0 이하로 내려가지 않도록

        if (showDebugInfo)
            Debug.Log($"플레이어가 {damage} 데미지를 받았습니다. 남은 체력: {health}");

        // 피격 애니메이션
        if (animator != null)
        {
            animator.SetTrigger("hit");
        }

        // 데미지 시각 효과
        StartCoroutine(DamageEffect());

        // 체력이 0 이하면 죽음
        if (health <= 0)
        {
            Die();
        }
    }

    // 데미지 시각 효과 코루틴 추가
    IEnumerator DamageEffect()
    {
        isDamaged = true;

        // 빨간색으로 변경
        spriteRenderer.color = damageColor;

        yield return new WaitForSeconds(damageDuration);

        // 원래 색으로 복구
        spriteRenderer.color = originalColor;
        isDamaged = false;
    }

    // 죽음 함수 추가
    void Die()
    {
        if (showDebugInfo)
            Debug.Log("플레이어가 죽었습니다!");

        if (animator != null)
        {
            animator.SetTrigger("death");
        }

        // 게임 오버 처리 (필요에 따라 추가)
    }

    void TryJump()
    {
        // 아직 최대 점프 횟수에 도달하지 않았다면 점프 실행
        if (jumpCount < maxJumpCount)
        {
            // 점프 실행
            if (jumpCount == 0) // 첫 번째 점프
            {
                rb.velocity = new Vector2(rb.velocity.x, jumpForce);
                if (showDebugInfo) Debug.Log("첫 번째 점프!");

                if (animator != null)
                    animator.SetTrigger("jump");
            }
            else // 두 번째 점프 (더블 점프)
            {
                rb.velocity = new Vector2(rb.velocity.x, doubleJumpForce);
                if (showDebugInfo) Debug.Log("더블 점프!");

                if (animator != null)
                    animator.SetTrigger("doubleJump");
            }

            // 점프 카운트 증가
            jumpCount++;
            isJumping = true;
        }
        else if (showDebugInfo)
        {
            Debug.Log("더 이상 점프할 수 없습니다. 점프 횟수: " + jumpCount);
        }
    }

    void WallJump()
    {
        // 벽 점프: 벽에서 반대 방향으로 튕겨나가기
        rb.velocity = new Vector2(wallJumpDirectionX * -wallDirection, wallJumpForce);

        // 방향 전환 (벽 반대방향으로)
        if ((wallDirection > 0 && facingRight) || (wallDirection < 0 && !facingRight))
        {
            Flip();
        }

        // 벽 타기 상태 해제
        isWallSliding = false;
        wallStickCounter = 0;

        // 점프 카운트 초기화 (벽 점프 후에는 더블 점프 가능)
        jumpCount = 1; // 이미 한 번 점프한 것으로 간주
        isJumping = true;

        if (showDebugInfo) Debug.Log("벽 점프!");

        if (animator != null)
            animator.SetTrigger("wallJump");
    }

    void HandleMovement()
    {
        // 벽 타기 중일 때는 이동 제한
        if (isWallSliding)
        {
            // 벽 방향으로 계속 입력 중이라면 벽에 더 붙어있기
            if ((wallDirection < 0 && horizontalInput < 0) || (wallDirection > 0 && horizontalInput > 0))
            {
                if (wallStickCounter > 0)
                {
                    // 벽에 붙어있는 시간 동안 x축 이동 제한
                    rb.velocity = new Vector2(0, rb.velocity.y);
                    wallStickCounter -= Time.deltaTime;
                    return;
                }
            }
            else
            {
                // 벽에서 떨어지려는 입력이면 바로 벽 타기 해제
                isWallSliding = false;
            }
        }

        // 스테이스 모드일 때는 이동 속도 감소
        float currentSpeed = isStealth ? stealthSpeed : moveSpeed;

        // 기본 좌우 이동
        rb.velocity = new Vector2(horizontalInput * currentSpeed, rb.velocity.y);

        // 방향 전환
        if ((horizontalInput > 0 && !facingRight) || (horizontalInput < 0 && facingRight))
        {
            Flip();
        }
    }

    void HandleWallSlide()
    {
        if (!enableWallSlide) return;

        // 벽에 닿아있고, 땅에 닿지 않았으며, 아래로 떨어지는 중이어야 함
        if (isTouchingWall && !isGrounded && rb.velocity.y < 0)
        {
            // 벽 방향으로 입력 중인지 확인
            bool pushingTowardWall = (wallDirection < 0 && horizontalInput < 0) ||
                                     (wallDirection > 0 && horizontalInput > 0);

            if (pushingTowardWall)
            {
                // 벽 타기 시작
                if (!isWallSliding)
                {
                    isWallSliding = true;
                    wallStickCounter = wallStickTime;
                    if (showDebugInfo) Debug.Log("벽 타기 시작");
                }

                // 낙하 속도 제한
                float slideVelocity = Mathf.Clamp(rb.velocity.y, -wallSlideSpeed, float.MaxValue);
                rb.velocity = new Vector2(rb.velocity.x, slideVelocity);
            }
            else
            {
                // 벽 방향으로 입력하지 않으면 벽 타기 해제
                isWallSliding = false;
            }
        }
        else
        {
            // 조건 불충족 시 벽 타기 해제
            isWallSliding = false;
        }
    }

    void ToggleStealth()
    {
        isStealth = !isStealth;

        // 스테이스 모드일 때 캐릭터 시각적 효과 (반투명)
        if (spriteRenderer != null)
        {
            Color color = spriteRenderer.color;
            color.a = isStealth ? 0.6f : 1f;
            spriteRenderer.color = color;
        }

        if (showDebugInfo)
            Debug.Log("스테이스 모드: " + (isStealth ? "활성화" : "비활성화"));
    }

    void StartDash()
    {
        isDashing = true;
        canDash = false;
        dashTimeLeft = dashDuration;

        // 대시 중 중력 영향 제거
        float originalGravity = rb.gravityScale;
        rb.gravityScale = 0;

        // 현재 바라보는 방향으로 빠르게 이동
        rb.velocity = new Vector2(dashForce * (facingRight ? 1 : -1), 0);

        if (showDebugInfo)
            Debug.Log("대시 시작!");

        if (animator != null)
            animator.SetTrigger("dash");

        // 대시 종료 후 중력 복원을 위한 코루틴
        StartCoroutine(EndDashAfterDuration(originalGravity));
    }

    IEnumerator EndDashAfterDuration(float originalGravity)
    {
        yield return new WaitForSeconds(dashDuration);

        isDashing = false;
        rb.gravityScale = originalGravity; // 원래 중력 복원
        dashCooldownTimer = dashCooldown;

        if (showDebugInfo)
            Debug.Log("대시 종료!");

        // 쿨다운 처리
        StartCoroutine(ResetDashCooldown());
    }

    IEnumerator ResetDashCooldown()
    {
        yield return new WaitForSeconds(dashCooldown);
        canDash = true;

        if (showDebugInfo)
            Debug.Log("대시 쿨다운 완료, 다시 사용 가능");
    }

    void HandleDash()
    {
        // 대시 처리는 코루틴으로 이동
    }

    void Flip()
    {
        // 캐릭터 방향 전환
        facingRight = !facingRight;

        // 스프라이트 뒤집기
        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = !facingRight;
        }

        if (showDebugInfo)
            Debug.Log("방향 전환: " + (facingRight ? "오른쪽" : "왼쪽"));
    }

    void UpdateAnimations()
    {
        if (animator == null) return;

        // 애니메이션 파라미터 업데이트
        animator.SetFloat("speed", Mathf.Abs(horizontalInput));
        animator.SetBool("isGrounded", isGrounded);
        animator.SetBool("isStealth", isStealth);
        animator.SetBool("isDashing", isDashing);
        animator.SetBool("isWallSliding", isWallSliding);
        animator.SetBool("isAttacking", isAttacking); // 공격 상태 추가

        // 수직 속도에 따른 애니메이션
        if (rb.velocity.y > 0.1f)
        {
            animator.SetBool("isJumping", true);
            animator.SetBool("isFalling", false);
        }
        else if (rb.velocity.y < -0.1f)
        {
            animator.SetBool("isJumping", false);
            animator.SetBool("isFalling", true);
        }
        else
        {
            animator.SetBool("isJumping", false);
            animator.SetBool("isFalling", false);
        }
    }

    // 디버그 시각화 (공격 범위 추가)
    void OnDrawGizmos()
    {
        // 접지 감지 범위 시각화
        Gizmos.color = isGrounded ? Color.green : Color.red;
        Gizmos.DrawWireSphere(transform.position, 0.2f);

        // 공격 범위 시각화 추가
        if (Application.isPlaying)
        {
            Gizmos.color = Color.yellow;
            Vector2 attackDirection = facingRight ? Vector2.right : Vector2.left;
            Vector2 attackPosition = (Vector2)transform.position + attackDirection * (attackRange / 2);
            Gizmos.DrawWireSphere(attackPosition, attackRange);
        }

        // 벽 감지 레이 시각화
        Gizmos.color = isTouchingWall ? Color.yellow : Color.gray;
        Gizmos.DrawRay(transform.position, Vector2.right * 0.6f);
        Gizmos.DrawRay(transform.position, Vector2.left * 0.6f);
    }
}