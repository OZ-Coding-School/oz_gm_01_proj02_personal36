
using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;

// 선수: 감독의 명령에 따라 스프라이트만 출력
public class Brain : MonoBehaviour
{
    [HideInInspector] public Vector3 myOffset; // 각 좀비의 고유 대열 위치 (My Offset) - 커맨드가 설정

    private bool _isAtking = false;            // [변수] _isAttacking: 현재 공격 중인지 확인

    SpriteRenderer _sr;
    SpriteAtlas _curAt;
    Stat _stat;            // 부모의 데이터 참조 (Stat)
    Rigidbody2D _rb;

    int _curDir = 0;    //현재 바라보는 방향
    int _curFrm = 0;    //현재 재생중인 아틀라스의 프레임 번호 

    void Awake()
    {
        _sr = GetComponentInChildren<SpriteRenderer>();
        _stat = GetComponentInParent<Stat>();
        _rb = GetComponent<Rigidbody2D>();
    }

    //모든 이동 연산이 끝난 후 호출됨 - 리지드바디2D로 전환
    //private void LateUpdate()   
    //{
    //    // 부모(Commander)의 위치에서 나의 고유 오프셋만큼 떨어진 곳으로 위치 고정
    //   transform.localPosition = myOffset; 
    //}

    void Start() => PlayAnim().Forget();
    
    private void FixedUpdate()      // 물리 연산은 여기서 수행(목표 지점으로 이동) 
    {
        if (_stat == null || _rb == null || _isAtking)
        {
            if (_isAtking) _rb.velocity = Vector2.zero; // [설명] 공격 중엔 이동 멈춤
            return;
        }

        //  목표 위치 계산: 커맨더 위치 + 나의 고유 오프셋
        Vector3 targetPos = transform.parent.position + myOffset;
        Vector3 dir = (targetPos - transform.position);
        float dist = dir.magnitude;

        // 일정 거리 이상일 때만 이동 (미세 떨림 방지)
        if (dist > 0.1f)
        {
            float moveSpd = _stat.curSpd; //] Stat에서 현재 속도 가져옴
            _rb.velocity = dir.normalized * moveSpd; // 물리 속도(Velocity) 대입
        }
        else
        {
            _rb.velocity = Vector2.zero; // 목표 도달 시 정지
        }
    }

    // 오직 애니메이션 프레임만 돌림 
    private async UniTaskVoid PlayAnim()        //프레임(종이)를 넘김
    {
        var ct = this.GetCancellationTokenOnDestroy();  //유니티가 꺼지거나 이 좀비가 사라지면 종이 넘기기를 멈추란 알람시계 
        while (true)    //좀비가 살아있는 동안은 계속 그림을 넘겨야 하니깐 
        {
            if (_curAt != null)       //좀비가 현재 들고 있는 아틀라스가 있다면?
            {
                //아틀라스에서 꺼낼 그림 조각의 이름을 이름표로 만듬 "방향 2번, 5번째 그림 조각"
                string sprName = $"BakedSprite_Dir{_curDir}_Frame{_curFrm}";

                Sprite nextSpr = _curAt.GetSprite(sprName); //이름표로 만든 그림을 실제 좀비 몸에 붙임 
                if (nextSpr != null)
                {
                    _sr.sprite = nextSpr;
                }
            }

            _curFrm = (_curFrm + 1) % 10;   //종이를 넘긴다.  (0~9번까지 넘겼다면 다시 0번으로 돌아감)

            // '잠깐 쉼' 0.1초 동안 <너무 빠르면 좀비가 미치고, 너무 느리면 뚝뚝 끊겨보임>
            await UniTask.Delay(TimeSpan.FromSeconds(0.1f), cancellationToken: ct);
        }
    }

    public void SetState(MstState next)
    {
        if (_isAtking) { return; }

        //  내가 아닌 부모(Stat)가 가진 딕셔너리에서 아틀라스를 가져옴 ***
        if (_stat != null && _stat.dic.TryGetValue(next, out var m))
        {
            _curAt = m.stateAt;
            _curFrm = 0; // 애니메이션 리셋
        }
    }
    public void SetAtk()
    {
        if (_isAtking) { return; }

        _isAtking = true;

        //  실제 공격용 아틀라스로 모션이 보이게 함 
        //  Stat 딕셔너리에 MstState.Atk 키로 저장된 공격용 아틀라스를 가져옴
        if (_stat != null && _stat.dic.TryGetValue(MstState.Atk, out var m))
        {
            _curAt = m.stateAt; // [설명] 그림책을 공격용으로 교체
            _curFrm = 0;        // [설명] 첫 프레임부터 재생

            Debug.Log($"{gameObject.name}: 아틀라스 공격 재생");
        }

        //  애니메이션 이벤트 대신 Invoke로 타격 시점 예약 (0.5초 뒤 타격) 
        Invoke(nameof(OnCheckHit), 0.5f);
        Invoke(nameof(EndAtk), 1.2f); // 공격 종료 후 상태 복구 예약
    }

    
    private void OnCheckHit()       // 실제 데미지를 줄지 말지 거리로 판정
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player == null)
        {
            Debug.LogError($"브레인의 온체크히트에서 플레이어를 못찾았습니다.");
            return;
        }

        if (player != null)
        {
            //  좀비와 플레이어 사이의 물리적 거리 계산 
            float _dist = Vector3.Distance(transform.position, player.transform.position);

            // 1.5m 이내일 때만 플레이어의 Base 스크립트에 데미지 전달 
            if (_dist <= 1.5f)
            {
                Base pBase = player.GetComponent<Base>(); // 플레이어의 베이스 (Base)
                if (pBase != null)
                {
                    //  플레이어에게 1의 데미지를 입힘 (Base 내부에서 차징 감액 처리됨)
                    pBase.TakeDmg(1f);
                }
            }
        }
        // 레이캐스트 없이 순수 거리 계산(1.5m)으로 타격 여부 결정 
        float dist = Vector3.Distance(transform.position, player.transform.position);

        if (dist <= 1.5f)
        {
            if (player.TryGetComponent<Base>(out var Base))
            {
                Base.TakeDmg(1f); // 데미지 전달
            }
        }
    }

    private void EndAtk() 
    { 
        _isAtking = false;

        //  공격이 끝났으므로 강제로 기본 걷기(Walk2) 아틀라스로 되돌림 
        // Stat에 정의된 MstState.Walk2를 기본 복구 상태로 지정합니다.
        if (_stat != null && _stat.dic.TryGetValue(MstState.Walk2, out var m))
        {
            _curAt = m.stateAt;
            _curFrm = 0;
        }
    }
    public void SetDir(int dir) => _curDir = dir;
}