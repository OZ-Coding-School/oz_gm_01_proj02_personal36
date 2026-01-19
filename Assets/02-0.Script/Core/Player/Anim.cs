using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using Animancer; // Animancer 네임스페이스 사용 //Animancer Lite v8

public class Anim : MonoBehaviour
{
    private AnimancerComponent _anim;      // Animancer(애니맨서)의 핵심 컴포넌트 

    [Header("애니메이션 클립")]
    [Tooltip("기본 정지")] public AnimationClip idleClip;
    
    [Tooltip("걷기")] public AnimationClip walkClip;
    [Tooltip("달리기")] public AnimationClip runClip;
    [Tooltip("공격")] public AnimationClip atkClip;
    [Tooltip("사망")] public AnimationClip dieClip;
    [Tooltip("등장 포즈")] public AnimationClip ActionClip;

    [Header("차지 공격")]
    [Tooltip("기모으기")] public AnimationClip chargeClip; 
    [Tooltip("양손 휘두르기")] public AnimationClip heavyAtkClip; 

    public enum State { Idle, Move, Run, Atk, Charge, Die }  // 상태머신 FSM
    public State curState = State.Idle;
    public AnimancerState _curAtkState; // 차지 공격 상태 추적용

    private float _vibTimer = 0f;
    public float vibInterval = 0.4f; // 발소리 간격 (달릴 때)

    private void Awake()
    {
        Animancer.OptionalWarning.ProOnly.Disable();    //애니맨서 라이트의 프로 전용 기능 사용경고를 강제로 끔 

        // 스스로 AnimancerComponent를 찾아오거나 없으면 추가
        _anim = GetComponent<AnimancerComponent>();
        if (_anim == null) _anim = gameObject.AddComponent<AnimancerComponent>();
    }

    private bool CanChangeState(State newState)  // 상태 변경이 가능한지 체크하는 로직 (FSM의 핵심)
    {
        if (curState == State.Die) return false; // 죽었으면 어떤 상태로도 못 감

        //  공격중이거나 차지 중일 때는 이동(Move/Run/Idle)으로 못 가게 막음
        if ((curState == State.Atk || curState == State.Charge) &&
            (newState == State.Move || newState == State.Run || newState == State.Idle))
        {
            return false;
        }

        //차지 중에는 죽거나 공격 발동 외엔 상태변경X
        if (curState == State.Charge && (newState != State.Atk && newState != State.Die)) { return false; }
        // 공격 중엔 죽는 것 외엔 상태 변경 불가
        if (curState == State.Atk && newState != State.Die) return false; 
        return true;
    }

    public void SetMove(float move, bool isRun)  //전진, 후진, 달리기 등 이동처리 
    {
        if (!CanChangeState(isRun ? State.Run : State.Move)) { return; }

        if (move > 0.01f || move < -0.01f)    //전진
        {
            var clip = isRun ? runClip : walkClip;  //달리기 중이면 런클립, 아니면 걷기클립 저장
            _anim.Play(clip, 0.1f);     //클립 재생
            curState = isRun ? State.Run : State.Move;  //현재 상태 저장

            if (isRun)              // 달리기 중일 때 진동 발생
            {
                _vibTimer += Time.deltaTime;
                if (_vibTimer >= vibInterval)
                {
                    _vibTimer = 0f;
                    EmitVi(20f); // 20m 반경 진동
                }
            }
        }
        //else if (spd < -0.01f) // 후진 (걷는건 후진 빼버림) 
        //{
        //    _anim.Play(backClip, 0.1f); //후진 클립 재생
        //    curState = State.Move;      // 현재 상태 저장 
        //}
        else            //정지
        {
            _vibTimer = 0f; // 정지 시 타이머 초기화
            if (curState != State.Idle) // 이미 Idle이면 중복 재생 방지
            {
                _anim.Play(idleClip, 0.1f);
                curState = State.Idle;
            }
        }
    }

  
    private void EmitVi(float power)       // 진동 발사 함수
    {
        // 현재 검색하는 레이어 번호를 로그로 찍어 확인 
        int layer = LayerMask.GetMask("Leader");

        // 검색 반경 내에 콜라이더가 하나라도 있는지 먼저 확인
        Collider2D[] groups = Physics2D.OverlapCircleAll(transform.position, power, layer);

        if (groups.Length == 0)
        {
            Debug.Log($"주변에 Leader 레이어를 가진 2D콜라이더가 없음. 거리: {power}");
            return;
        }

        foreach (var col in groups)
        {
            //감지된 커맨더의 OnVibration 함수 호출
            if (col.TryGetComponent<Mst_Commander>(out var commander))
            {
                commander.OnVi(transform.position, power);  //커멘드의 OnVi 함수 이벤트 발동

                Debug.LogWarning("달리기 이벤트 발생함");
            }
            else
            {
                // 레이어는 맞는데 스크립트를 못 찾는 경우 
                Debug.Log("Leader 레이어는 찾았으나 Mst_Commander 스크립트가 없음: " + col.gameObject.name);
            }
        }
    }

    public void SetAtk()
    {
        if (!CanChangeState(State.Atk)) return;

        curState = State.Atk;
        var state = _anim.Play(atkClip, 0.25f);
        //var state = _anim.Play(ActionClip, 0.25f);    //테스트용으로 쓰는곳 

        CancelInvoke(nameof(EndAtk));
        Invoke(nameof(EndAtk), state.Duration);
    }

    public void EndAtk()
    {
        if (curState == State.Die) return;

        curState = State.Idle; // 상태 해제
        _anim.Play(idleClip, 0.2f);
    }

    public void PlayerDie()
    {
        curState = State.Die; // 사망 상태로 고정
        var state = _anim.Play(dieClip, 0.1f);
        Invoke(nameof(PauseAnim), state.Duration);
    }

    private void PauseAnim() { _anim.Play(dieClip).Speed = 0; }

    public void StartCharge()       // [차지 시작] 우클릭 누름
    {
        if (!CanChangeState(State.Charge)) { return; }

        curState = State.Charge;
        _anim.Play(chargeClip, 0.25f);

        CancelInvoke(nameof(ReleaseCharge));
        Invoke(nameof(ReleaseCharge), 2.0f);    //2초 뒤에 자동으로 차지종료 후 발동으로 예약 
    }
    
    public void ReleaseCharge()     // [차지 종료 및 공격 발동] 
    {
        if (curState != State.Charge) { return; }

        curState = State.Atk;
        var state = _anim.Play(heavyAtkClip, 0.25f);

        CancelInvoke(nameof(EndAtk));   //이전에 예약된 EndAtk호출 전부 취소(연타,차지,공격 겹침 방지))
        Invoke(nameof(EndAtk), state.Duration); //현재 재생중인 애니메 길이만큼 기다렸다가 EndAtk 실행 
    }
}