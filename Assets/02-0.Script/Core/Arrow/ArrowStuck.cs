using System.Collections.Generic;
using UnityEngine;

public class ArrowStuck : MonoBehaviour
{
    private List<Arrow> _stuckArrows = new List<Arrow>(); // 해당 몬스터에 박힌 모든 화살 저장 (MstStat에서 분리)
    private Base _ownerBase; // 이 컴포넌트가 붙은 주인(몬스터 등)의 베이스 정보

    private void Awake()
    {
        _ownerBase = GetComponent<Base>();

        // [핵심] 주인이 죽었다는 신호(OnDead)가 오면 화살 방출 함수를 실행하도록 예약
        if (_ownerBase != null) { _ownerBase.OnDead += ReleaseAllArrows; }
    }

    // 화살이 몬스터에게 박힐 때 호출해서 리스트에 등록
    public void RegArrow(Arrow arrow)
    {
        // 리스트에 해당 화살이 없다면 추가 (중복 방지)
        if (!_stuckArrows.Contains(arrow)) { _stuckArrows.Add(arrow); }
    }

    // 화살 회수시 리스트에서 제거 및 도트 데미지 감소
    public void RemoveArrow(Arrow arrow)
    {
        if (_stuckArrows.Contains(arrow))
        {
            _stuckArrows.Remove(arrow); // 리스트에서 제거

            // 도트데미지 컴포넌트가 있다면 화살 갯수(배수) 감소 호출
            if (TryGetComponent<DotDmg>(out var dot))
            {
                dot.SubStack();
            }
        }
    }

    // 몬스터 사망 시 호출되어 모든 화살을 바닥으로 떨어뜨림 (이벤트 방식)
    public void ReleaseAllArrows()
    {
        // [중요] 이벤트 연결 해제 (오브젝트 파괴 전 메모리 정리)
        if (_ownerBase != null) { _ownerBase.OnDead -= ReleaseAllArrows; }

        for (int i = _stuckArrows.Count - 1; i >= 0; i--)
        {
            if (_stuckArrows[i] != null)
            {
                _stuckArrows[i].Drop(); // 화살 스스로 바닥 낙하 연출 실행
            }
        }
        _stuckArrows.Clear(); // 리스트 비우기
        Destroy(this); // 화살 처리가 끝났으므로 컴포넌트 제거
    }
}