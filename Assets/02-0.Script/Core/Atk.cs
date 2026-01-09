using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static pCon;  //플레이어컨안에 있는 enum/static 멤버를 자유롭게 사용할수 있게됨 

public class Atk : MonoBehaviour
{
    //[SerializeField] StatData_Sc data;
    [SerializeField, Tooltip("몬스터 레이어")] LayerMask mstLayer;
    [SerializeField, Tooltip("원거리 공격 발사 위치좌표")] Transform pfbPos;
    [SerializeField, Tooltip("발사체(화살) 프리팹")] GameObject arrowPfb; 
    [SerializeField, Tooltip("마우스 조준용 바닥 레이어")] LayerMask groundLayer; //(조준이 바닥좌표?에 반응하도록) 
    [SerializeField, Tooltip("히트박스 오브젝트")] Transform hitBoxObj;   

    Anim _anim;
    Scanner _scanner;
    Mover _mover;
    Base _base;

    void Awake()
    {
        _anim = GetComponent<Anim>();
        _mover = GetComponent<Mover>();
        _scanner = GetComponent<Scanner>();
        _base = GetComponent<Base>();
    }

    public void Attck(WpnType curWpn, bool auto = true)
    {
        if (auto)   //가까운 몬스터 태크 검색 후 그방향으로 공격
        {
            // 1. 타겟팅 로직 (공통)
            if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
            {
                _scanner.FindTgt();     //플레이어 주변 타겟검색 (몬스터 태그)
                if (_scanner.Tgt != null)
                {
                    Vector3 dir = (_scanner.Tgt.position - transform.position).normalized;
                    _mover.LookAt(dir, 0.1f);
                }
            }

            // 2. 근접 공격 (좌클릭)
            if (Input.GetMouseButtonDown(0))
            {
                if (curWpn == WpnType.Melee) { AtkMelee(); }
                else { AtkRanged(); }
            }

            // 3. 차지 공격 (우클릭) 차징시작 (2초 후 자동발동) 
            if (Input.GetMouseButtonDown(1))
            {
                if (curWpn == WpnType.Melee) { _anim.StartCharge(); } //차지모션
                else { _anim.StartCharge(); } //원거리 차지 모션 (아직 별도로 없어서 우선 같은걸로 )

                Invoke(nameof(HeavyHit), 2.0f); //2초 뒤 차지 데미지 판정 
                
            }
            if (Input.GetMouseButtonUp(1))
            {
                AtkRanged(); // 차지 후 발사하는 방식 
            }
        }
        else  //마우스 커서 방향으로 공격 
        {
            // 마우스 방향 조준 (클릭 시점에 수행) 
            if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
            {
                LookAtMouse();
            }

            // 좌클릭: 장착 무기에 따른 공격 
            if (Input.GetMouseButtonDown(0))
            {
                if (curWpn == WpnType.Melee) { AtkMelee(); }
                else { MAtkRanged(); }
            }

            // 우클릭: 차지 공격 
            if (Input.GetMouseButtonDown(1)) { _anim.StartCharge(); }
            if (Input.GetMouseButtonUp(1))
            {
                _anim.ReleaseCharge();
                Hit(_base.dmg2, 1.8f);
            }
        }
    }

    
    void AtkMelee()     // 근접 공격
    {
        _anim.SetAtk(); // 공격 애니 재생
        Hit(_base.dmg, 1f); // 기본 데미지, 기본 범위
    }

    void AtkRanged()     //  원거리 공격 
    {
        _anim.ReleaseCharge(); // 차지 애니 종료 및 휘두르기(또는 발사) 애니

        if (_scanner.Tgt == null) { return; }

        // 타겟 중심점 계산
        Vector3 tgtPos = _scanner.Tgt.position + Vector3.up * 1f;
        if (_scanner.Tgt.TryGetComponent(out Collider col)) tgtPos = col.bounds.center;

        Vector3 dir = (tgtPos - pfbPos.position).normalized;

        // 화살 생성 및 초기화
        GameObject b = Instantiate(arrowPfb, pfbPos.position, Quaternion.LookRotation(dir));
        if (b.TryGetComponent(out Arrow a)) a.Init(dir);
    }

    void Hit(float dmg, float rangeM)   //히트박스 판정 함수[공통] 데미지, 공격범위 배수
    {
        if (hitBoxObj == null) { return; }

        //  오브젝트의 실제 위치와 회전, 스케일을 가져옴
        Vector3 pos = hitBoxObj.position;
        Quaternion rot = hitBoxObj.rotation;
        
        Vector3 size = hitBoxObj.lossyScale; // 기본 크기 가져오기 

        if (rangeM > 1.0f)  //차지 공격(rangeM > 1)일 때 Z축(앞방향)만 늘리고 중심점 이동
        {
            float addDist = size.z * (rangeM - 1.0f); // 늘어날 거리 계산
            size.z *= rangeM; // Z축 길이 확장

            // 중심점을 앞방향(forward)으로 늘어난 거리의 절반만큼 이동
            pos += hitBoxObj.forward * (addDist * 0.5f);
        }
        // 물리 판정 (OverlapBox의 halfExtents는 절반 크기이므로 0.5f 곱함)
        Collider[] cols = Physics.OverlapBox(pos, size * 0.5f, rot, mstLayer);

        foreach (var c in cols)
        {
            if (c.TryGetComponent(out Base tgt))
            {
                tgt.TakeDmg(dmg);
                Debug.Log($"{c.name}에게 {dmg} 데미지!");
            }
        }
    }
    void HeavyHit()
    {
        // 강공격 판정 실행
        Hit(_base.dmg2, 1.8f);
    }


    void LookAtMouse()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit, 100f, groundLayer))
        {
            Vector3 dir = (hit.point - transform.position).normalized;
            _mover.LookAt(dir, 0.1f); // Mover를 통해 즉시 회전
        }
    }
    void MAtkRanged()
    {
        _anim.SetAtk();
        // 타겟팅 없이 마우스 방향(정면)으로 발사 ***
        Vector3 dir = transform.forward;
        GameObject b = Instantiate(arrowPfb, pfbPos.position, Quaternion.LookRotation(dir));
        if (b.TryGetComponent(out Arrow a)) { a.Init(dir); }
    }
}
