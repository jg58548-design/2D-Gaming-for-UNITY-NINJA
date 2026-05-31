using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("대상 설정")]
    public Transform target; // 따라다닐 대상 (Player)

    [Header("따라다니기 설정")]
    public float smoothSpeed = 0.125f; // 카메라 이동 부드러움 (값이 클수록 빠르게 따라감)
    public Vector2 offset = new Vector2(2f, 1f); // 플레이어와의 거리

    [Header("경계 설정")]
    public bool useBounds = false; // 카메라 이동 제한 사용 여부
    public float minX = -10f; // 왼쪽 경계
    public float maxX = 10f; // 오른쪽 경계
    public float minY = -5f; // 아래쪽 경계
    public float maxY = 5f; // 위쪽 경계

    [Header("고급 설정")]
    public bool followX = true; // X축 따라다니기 여부
    public bool followY = true; // Y축 따라다니기 여부
    public bool lookAhead = true; // 플레이어 진행 방향 예측 여부

    private Vector3 velocity = Vector3.zero;
    private float lookAheadFactor = 0;
    private float lookAheadReturnSpeed = 0.5f;
    private float lookAheadMoveThreshold = 0.1f;
    private float lastTargetX = 0;

    void Start()
    {
        if (target == null)
        {
            // 타겟이 지정되지 않은 경우 Player 태그를 가진 오브젝트 찾기
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                target = player.transform;
                Debug.Log("타겟이 자동으로 설정되었습니다: " + target.name);
            }
            else
            {
                Debug.LogError("카메라 타겟을 찾을 수 없습니다! Player 오브젝트에 'Player' 태그를 추가하거나 Inspector에서 타겟을 수동으로 지정하세요.");
            }
        }

        // 초기 위치 설정
        if (target != null)
        {
            lastTargetX = target.position.x;
            transform.position = CalculateDesiredPosition();
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        // 타겟 위치 추적
        Vector3 desiredPosition = CalculateDesiredPosition();

        // 부드러운 이동
        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref velocity, smoothSpeed);

        // 경계 제한 적용
        if (useBounds)
        {
            transform.position = new Vector3(
                Mathf.Clamp(transform.position.x, minX, maxX),
                Mathf.Clamp(transform.position.y, minY, maxY),
                transform.position.z
            );
        }
    }

    private Vector3 CalculateDesiredPosition()
    {
        // 기본 오프셋 위치
        float targetX = target.position.x;
        float targetY = target.position.y;
        float offsetX = offset.x;

        // 진행 방향 예측
        if (lookAhead)
        {
            float directionX = (targetX - lastTargetX);
            if (Mathf.Abs(directionX) > lookAheadMoveThreshold)
            {
                lookAheadFactor = Mathf.Lerp(lookAheadFactor, (directionX > 0 ? 1 : -1), Time.deltaTime * lookAheadReturnSpeed);
            }
            else
            {
                lookAheadFactor = Mathf.Lerp(lookAheadFactor, 0, Time.deltaTime * lookAheadReturnSpeed);
            }

            offsetX += lookAheadFactor * 2;
        }

        lastTargetX = targetX;

        // 최종 위치 계산
        float posX = followX ? targetX + offsetX : transform.position.x;
        float posY = followY ? targetY + offset.y : transform.position.y;

        return new Vector3(posX, posY, transform.position.z);
    }

    // 에디터에서 경계 시각화
    void OnDrawGizmosSelected()
    {
        if (useBounds)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(new Vector3(minX, minY, 0), new Vector3(minX, maxY, 0));
            Gizmos.DrawLine(new Vector3(maxX, minY, 0), new Vector3(maxX, maxY, 0));
            Gizmos.DrawLine(new Vector3(minX, minY, 0), new Vector3(maxX, minY, 0));
            Gizmos.DrawLine(new Vector3(minX, maxY, 0), new Vector3(maxX, maxY, 0));
        }
    }
}