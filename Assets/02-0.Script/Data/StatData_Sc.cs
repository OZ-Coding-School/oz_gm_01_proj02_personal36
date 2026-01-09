using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//  프로젝트 창에서 마우스 우클릭으로 데이터를 생성할 수 있게 만듬
[CreateAssetMenu(fileName = "NewStatData", menuName = "Stat/StatData")]
public class StatData_Sc : ScriptableObject
{
    [Header("공격력")]
    [Tooltip("데미지1")] public float Dmg = 10;
    [Tooltip("데미지2")] public float Dmg2 = 10;

    [Header("공격속도")]
    [Tooltip("공격속도")] public float atkDelay = 2;

    [Header("화살 갯수증가")]
    [Tooltip("화살 발사 갯수")] public int arrowCount = 1;

    [Header("이동 속도")]
    [Tooltip("플레이어 이동 속도")] public float moveSpd = 20f;
    [Tooltip("플레이어 달리기 배수")] public float runM = 1.5f; //(Multiplier)

    [Header("플레이어 체력")]
    [Tooltip("최대 체력")] public int maxHP = 100;

    [Header("레벨 설정")]
    [Tooltip("레벨")] public int level = 1;
    [Tooltip("현재 경험치")] public int curExp = 0;
    [Tooltip("최대 경험치")] public int maxExp = 30;

    // [해석] 모든 스탯을 합산 계산하는 함수
    //public void UpdateTotalStats()
    //{
    //    arrowDmg_To = arrowDmg + arrowDmg_Sk; 
    //    atkDelay_To = atkDelay - atkDelay_Sk; 
    //    arroCount_To = arrowCount + arrowCount_Sk; 
    //    moveSpd_To = moveSpd + moveSpd_Sk; 
    //    maxHP_To = maxHP + maxHP_Sk; 
    //    maxExp_To = maxExp + maxExp_Sk; 
    //}
}