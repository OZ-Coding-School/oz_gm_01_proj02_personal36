using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Fire : MonoBehaviour
{
    [SerializeField, Tooltip("발사체 프리팹")] GameObject arrow;
    [SerializeField, Tooltip("프리팹 생성 위치")] Transform PfbPos;

    public void Launch(Transform Tget)  // 화살 생성(타겟 방향으로) 및 발사 정보 주입을 여기서 완료
    {
        if (Tget == null || PfbPos == null) return;

        Vector3 tgtCenter = Tget.position + Vector3.up * 5f; // 임시 초기화 (안하면 오류뜸)
        Collider tgtColl = Tget.GetComponent<Collider>(); // 몬스터의 콜라이더를 가져옴 

        if (tgtColl != null) { tgtCenter = tgtColl.bounds.center; } // 몬스터 콜라이더의 정중앙 월드좌표

        Vector3 dir = (tgtCenter - PfbPos.position).normalized; // 타겟 방향 계산 

        // 생성할 때 이미 타겟을 바라보게 회전값을 넣어서 던져줌 
        Instantiate(arrow, PfbPos.position, Quaternion.LookRotation(dir)); 
    }
}

