using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//  프로젝트 창에서 마우스 우클릭으로 데이터를 생성할 수 있게 만듬
[CreateAssetMenu(fileName = "NewStatData", menuName = "Stat_mst/StatData")]
public class StatData_Mst : ScriptableObject
{
    [Header("공격력")]
    [Tooltip("데미지1")] public float dmg = 1;
    [Tooltip("데미지2")] public float dmg2 = 2;

    [Header("공격속도")]
    [Tooltip("공격속도")] public float atkDelay = 3;

    [Header("투사체")]
    [Tooltip("화살 발사 갯수")] public int arrowCount = 1;

    [Tooltip("기본 이동 속도")] public float spd = 1;
    [Tooltip("추적 배수 (진동을 느꼈을때)")] public float moveM = 1.5f;
    [Tooltip("추적 배수2 (인간이 가깝다면)")] public float moveM2 = 3f; //(Multiplier)

    [Header("체력")]
    [Tooltip("최대 체력")] public int maxHP = 100;

}