using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public class Scanner : MonoBehaviour
{
    [SerializeField, Tooltip("타겟 검색 범위")] float range = 30f; // 기본30
    public Transform Tgt;

    // range범위의 콜라이더 배열을 반환하여 가장 가까운 적 선택
    public void FindTgt()
    {
        //range범위의 콜라이더 배열을 반환
        Collider[] cols = Physics.OverlapSphere(transform.position, range);

        float minDist = 999f;
        Tgt = null;

        foreach (var c in cols) // cols안의 범위안의 콜라이더들을 순회
        {
            if (!c.CompareTag("Monster")) { continue; } // 적 태그

            // 타겟과 플레이어간의 거리 측정 = dist
            float dist = Vector3.Distance(transform.position, c.transform.position);

            if (dist < minDist)
            {
                minDist = dist;
                Tgt = c.transform; // 가장 가까운 적 선택 
            }
        }
    }
}