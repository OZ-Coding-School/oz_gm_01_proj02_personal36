using System.Collections.Generic;
using UnityEngine;

// 몬스터 데이터 및 상태 변화 관리 (Monster Stat)
public class Stat : MonoBehaviour
{
    public float baseSpd = 1f;    // 기본 속도 (Base Speed)
    public float curSpd;          // 현재 속도 (Current Speed)

    [Header("공유 데이터")]
    public List<StateModule> mods;      //  모든 좀비가 함께 쓸 아틀라스 리스트 

    // 빠른 조회를 위한 저장소 (Dictionary)
    public Dictionary<MstState, StateModule> dic = new Dictionary<MstState, StateModule>();

    private Mst_Commander _cmd; // 지휘관 참조

    void Awake()
    {
        _cmd = GetComponent<Mst_Commander>();
        curSpd = baseSpd;

        foreach (var m in mods)
        {
            if (!dic.ContainsKey(m.stateType)) dic.Add(m.stateType, m);
        }
    }

    // *** [핵심] 상태에 따라 모든 수치를 한 번에 변경 (State Update) ***
    public void StateUp(MstState next)
    {
        // 1. 상태에 따른 속도 배율 적용
        switch (next)
        {
            case MstState.Idle: curSpd = 0f; break;
            case MstState.Walk2: curSpd = baseSpd * 1.5f; break;
            case MstState.Run: curSpd = baseSpd * 2.5f; break;
            default: curSpd = baseSpd; break;
        }

        // 2. 지휘관에게 상태 변경 하달 (애니메이션 등 일괄 처리)
        if (_cmd != null) { _cmd.ApplyState(next); }
    }
}