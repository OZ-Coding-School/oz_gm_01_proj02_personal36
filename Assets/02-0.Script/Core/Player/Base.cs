using Cysharp.Threading.Tasks;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Base : MonoBehaviour
{
    [SerializeField] StatData_Sc data;
    [SerializeField] protected StatData_Mst data_Mst; // 몬스터 데이터 할당

    [HideInInspector] public float maxHP, curHP, dmg, dmg2;
    [HideInInspector] public bool isDead = false;

    [HideInInspector] public bool isInvincible = false; // 무적 여부 (Invincible State)

    // 받는 데미지 배율 변수 (1.0이면 100%, 0.5면 50%)
    [HideInInspector] public float dmgM = 1f;        // dmgModify

    public System.Action OnDead; //사망 시 발생하는 이벤트 

    // 독립성을 위해 공통 Renderer와 Color 변수 선언
    protected Renderer tgtRen; // 모든 대상의 렌더러
    protected Color originColor; // 원래 색상 복구용
    protected Material tgtMat; // 트윈을 적용할 머티리얼

    protected virtual void Awake()
    {
        if (data != null) 
        { 
            curHP = data.maxHP; 
            maxHP = data.maxHP;

            dmg = data.Dmg;
            dmg2 = data.Dmg2;
        }

        // 자식이나 자신에게서 렌더러를 찾아 초기화 (독립성 부여)
        tgtRen = GetComponentInChildren<Renderer>();
        if (tgtRen != null)
        {
            tgtMat = tgtRen.material;
            originColor = tgtMat.color;
        }
    }

    public virtual void TakeDmg(float dmg)
    {
        if (isDead) { return; }

        float finalDmg = dmg * dmgM;    //받을데미지 * 데미지 배율(차지시 절반) 
        curHP -= finalDmg;

        HitRed();   // 데미지를 입을 때 붉은색 연출 호출

        if (curHP <= 0) { curHP = 0; Die(); }   //사망
    }

    public virtual void Die()
    {
        if (isDead) { return; }
        isDead = true;

        OnDead?.Invoke(); // 구독자들에게 알림(사망했다고 전광판으로 알림)
                          // 다른 스크립트 Awake에서 구독해놓으면 Base.OnDead += GameOver;
                          // 그 스크립트의 게임오버함수가 실행되는 이벤트 
                          // 진행순서,호출순서가 중요한 코드에서는 사용하면 좋지 않다.

    }

    protected virtual void OnTriggerEnter(Collider other)
    {
        if (isDead) return;

        if (other.CompareTag("Mst"))
        {
            OnContactMonster(other.transform.position);
        }
    }

    protected virtual void OnContactMonster(Vector3 mstPos)
    {
        TakeDmg(10);
    }

    // 일반 피격 연출 (빨간색)
    public void HitRed()
    {
        if (tgtMat == null || isDead) return;

        tgtMat.DOKill();
        tgtMat.DOColor(Color.red, 0.1f)
            .SetLoops(2, LoopType.Yoyo)
            .SetLink(gameObject)
            .SetEase(Ease.OutQuad)
            .OnComplete(() => tgtMat.color = originColor);
    }

    // 도트 데미지 연출 (초록색) - DotDmg 스크립트에서 호출됨
    public void DotGreen()
    {
        if (tgtMat == null || isDead) return;

        tgtMat.DOKill();
        tgtMat.DOColor(Color.green, 0.2f)
            .SetLoops(2, LoopType.Yoyo)
            .SetLink(gameObject)
            .SetEase(Ease.InSine)
            .OnComplete(() => tgtMat.color = originColor);
    }
}