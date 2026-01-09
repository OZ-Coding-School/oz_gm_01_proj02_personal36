using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DotDmg : MonoBehaviour
{
    private Base _targetBase; // 지속 데미지를 입힐 대상 (플레이어/몬스터 공용)
    private int _tickDmg;     // 화살 1개당 기본 틱 데미지 수치
    private int _multi;       // 현재 몸에 박힌 화살의 개수 (배수)

    private const float TICK_RATE = 1f; // 데미지가 들어가는 주기 (1초마다)
    private Coroutine _dotCoroutine;

    private void Awake()
    {
        // 대상의 기본 로직(Base)을 가져옴 (없으면 도트뎀 작동 불가하므로 파괴)
        _targetBase = GetComponent<Base>();
        if (_targetBase == null) { Destroy(this); }
    }

    // 처음 화살이 박힐 때 데미지 수치를 설정하며 초기화
    public void Init(int dmgPerArrow)
    {
        _tickDmg = dmgPerArrow; // 화살 개당 데미지 저장
        AddStack(); // 첫 번째 스택 추가
    }

    // 화살이 추가로 박히면 배수(중첩) 증가
    public void AddStack()
    {
        _multi++;

        // 코루틴이 실행 중이 아니라면 새로 시작
        if (_dotCoroutine == null)
        {
            _dotCoroutine = StartCoroutine(DotRoutine());
        }
    }

    // 화살이 회수되면 배수(중첩) 감소
    public void SubStack()
    {
        _multi = Mathf.Max(0, _multi - 1); // 배수 감소 (최소 0 유지)

        // 모든 화살이 빠지면 도트 데미지 중단
        if (_multi <= 0) { StopDot(); }
    }

    // [핵심] 실제 데미지를 주기적으로 입히는 루틴
    private IEnumerator DotRoutine()
    {
        // 대상이 살아있고 박힌 화살이 있는 동안 무한 반복
        while (_targetBase != null && _multi > 0)
        {
            yield return new WaitForSeconds(TICK_RATE); // 1초 대기

            int totalDmg = _tickDmg * _multi; // 틱데미지 * 화살수 계산

            _targetBase.TakeDmg(totalDmg); // 대상에게 최종 데미지 전달
            _targetBase.DotGreen();        // 지속뎀 연출 (초록색 깜빡임) 호출
        }

        _dotCoroutine = null;
        Destroy(this); // 모든 조건 종료 시 컴포넌트 자동 제거
    }

    // 외부에서 도트 데미지 강제 종료 (사망 시 등)
    public void StopDot()
    {
        if (_dotCoroutine != null) { StopCoroutine(_dotCoroutine); }
        Destroy(this); // 컴포넌트 즉시 제거
    }
}