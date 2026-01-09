using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

// [핵심] MonoBehaviour 대신 Base를 상속하여 체력/피격/사망 로직을 물려받음
public class MstStat : Base
{
    [Header("몬스터 전용 데이터")]
    [SerializeField, Tooltip("몬스터 데미지")] int Dmg; // 몬스터가 주는 데미지
    [SerializeField, Tooltip("코인 프리팹")] GameObject coinPfb;
    [SerializeField, Tooltip("코인 드랍 갯수")] int dropCount = 1;

    [Header("컴포넌트")]
    [SerializeField, Tooltip("애니메이터 컴포넌트")] Animation anim;

    // 인스펙터에서 따로 할당하지 않아도 Awake에서 자동으로 찾음
    public GameObject mstObj;

    protected override void Awake()
    {
        // [핵심] 부모(Base)의 Awake를 호출하여 체력(curHP) 및 렌더러 초기화
        base.Awake();

        anim = GetComponent<Animation>();
        if (mstObj == null) { mstObj = gameObject; }

        // 라운드 매니저 등록 로직
        //RoundM rm = Object.FindAnyObjectByType<RoundM>();
        //if (rm != null) { rm.RegMst(this.gameObject); }
    }

    // [참고] TakeDmg()는 부모인 Base에 이미 있으므로 여기서 따로 적지 않아도 작동합니다.

    public override void Die()
    {
        // 이미 사망 처리 중이면 중복 실행 방지
        if (isDead) return;

        // [핵심] 부모의 사망 처리(isDead = true 등) 실행
        base.Die();

        // 1. 코인 드랍
        DropItems();

        // 2. 라운드 매니저에게 사망 알림
        NotifyRoundManager();

        // 3. 도트 데미지 중단 (모듈이 붙어있는 경우에만)
        if (TryGetComponent<DotDmg>(out var dot))
        {
            dot.StopDot();
        }

        // 4. [변경] 독립된 화살 핸들러에게 화살 방출 명령
        if (TryGetComponent<ArrowStuck>(out var handler))
        {
            handler.ReleaseAllArrows();
        }

        // 5. 연출 종료 및 오브젝트 파괴
        transform.DOKill();
        if (tgtMat != null) { tgtMat.DOKill(); }

        // 0.1초의 여유를 주어 화살들이 부모 해제를 안전하게 마치도록 함
        Destroy(gameObject, 0.1f);
    }

    private void DropItems()
    {
        if (coinPfb == null) return;

        // 플레이어 위치를 미리 찾음
        Transform playerTrm = GameObject.FindWithTag("Player")?.transform;

        for (int i = 0; i < dropCount; i++)
        {
            GameObject coinObj = Instantiate(coinPfb, transform.position, Quaternion.Euler(0, 0, 90));

            // 코인 초기화 (플레이어 추적 정보 전달)
            //if (coinObj.TryGetComponent<Coin>(out var coin))
            //{
            //    coin.Init(playerTrm);
            //}
        }
    }

    private void NotifyRoundManager()
    {
        //RoundM rm = Object.FindAnyObjectByType<RoundM>();
        //if (rm != null)
        //{
        //    rm.MstDied(gameObject);
        //}
    }
}