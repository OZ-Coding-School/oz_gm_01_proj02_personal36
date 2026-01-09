using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Player8DirMv : MonoBehaviour // Mv: Movement (이동)
{
    [Header("설정")]
    public float moveSpeed = 5f;        // [매개변수] 이동 속도
    public Sprite[] dirSprites;        // [매개변수] 추출한 8방향 스프라이트 (0:아래, 1:남동, 2:오른쪽...)

    private SpriteRenderer _sr;        // Sr: SpriteRenderer (스프라이트 렌더러)
    private Rigidbody _rb;            // Rb: Rigidbody (물리 컴포넌트)
    private Vector3 _mvDir;           // MvDir: Movement Direction (이동 방향)

    void Start()
    {
        _sr = GetComponent<SpriteRenderer>();
        _rb = GetComponent<Rigidbody>();

        // [해석] 3D 환경에서 캐릭터가 물리 충돌로 넘어지지 않게 회전 고정
        if (_rb != null)
        {
            _rb.constraints = RigidbodyConstraints.FreezeRotationX |
                             RigidbodyConstraints.FreezeRotationY |
                             RigidbodyConstraints.FreezeRotationZ;
        }
    }

    void Update()
    {
        // 1. [해석] 키보드 입력 받기 (WASD 또는 방향키)
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        // 2. [해석] 입력 벡터 생성 및 정규화
        _mvDir = new Vector3(h, 0, v).normalized;

        // 3. [해석] 입력이 있을 때만 스프라이트 방향 업데이트
        if (_mvDir.magnitude > 0.1f)
        {
            UpdateDirection(_mvDir);
        }
    }

    void FixedUpdate()
    {
        // 4. [해석] 물리 엔진을 이용한 실제 이동 처리
        if (_rb != null)
        {
            _rb.MovePosition(transform.position + _mvDir * moveSpeed * Time.fixedDeltaTime);
        }
    }

    void UpdateDirection(Vector3 dir)
    {
        // 5. [해석] Atan2를 사용해 3D 평면(X, Z)에서의 각도 계산
        // 유니티의 Atan2는 오른쪽(X+)이 0도이므로, 정면(Z-)이 0번 스프라이트가 되도록 90도를 더해 보정합니다.
        float angle = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; // -180 ~ 180

        // 6. [해석] 각도를 0 ~ 360도로 변환하고, 180도 반전(정면이 아래를 보게) 보정
        float adjustedAngle = angle + 180f;

        // 7. [매개변수] 45도 간격으로 나누어 0~7 인덱스 산출
        int index = Mathf.RoundToInt(adjustedAngle / 45f) % 8;

        // 8. [해석] 현재 인덱스에 맞는 스프라이트로 교체
        if (index >= 0 && index < dirSprites.Length)
        {
            _sr.sprite = dirSprites[index]; 
        }
    }
}