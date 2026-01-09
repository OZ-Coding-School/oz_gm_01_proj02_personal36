using Den.Tools;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class pCon : MonoBehaviour
{
    public enum WpnType { Melee, Ranged } // 무기 타입 (근접, 원거리)

    [Header("플레이어")]
    [SerializeField, Tooltip("스탯 데이터")] StatData_Sc data;
    //[SerializeField, Tooltip("벽 레이어")] LayerMask wallLayer;

    public WpnType curWpn = WpnType.Melee; // 현재 장착 무기 

    //현재 상태 
    float curHP;
    float maxHP;

    Anim _anim;
    //Rigidbody _rb;
    Mover _mover;
    //Scanner _scanner;
    Atk _atk;
    Base _base;

    void Awake()
    {
        _anim = GetComponent<Anim>();
        //_rb = GetComponent<Rigidbody>();
        _mover = GetComponent<Mover>();
        _atk = GetComponent<Atk>();
        _base = GetComponent<Base>();
        //_scanner = GetComponent<Scanner>();
    }

    void Update()
    {
        if (_base.isDead) { return; }

        //  공격이나 차지 중에는 이동 및 방향 전환 입력을 무시
        if (_anim.curState == Anim.State.Atk || _anim.curState == Anim.State.Charge)
        {
            _mover.Stop(); // 관성 제거를 위해 멈춤 호출
            return;
        }

        _mover.Move();  //타겟을 안바라봐도 안어색할련지? 일단 이동애니까지 자동 
                                     //공격할때만 부드럽게 바라보면서 공격?.

        _atk.Attck(curWpn, false);  //장착무기종류(근거리,원거리) 
                                    //오토서치(true = 가까운몬스터서치후 공격
                                    //         false = 마우스커서 위치방향으로 공격) 
    }




    private void OnTriggerEnter(Collider other)
    {
        //if (other.CompareTag("Monster")) { ContactMst(other.transform.position); }    //몬스터와 출동 체크시 호출(받는 데미지+밀려남)
    }

}
