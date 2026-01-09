using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using DG.Tweening;

public class effect : MonoBehaviour
{
    [SerializeField, Tooltip("벽 레이어")] LayerMask wallLayer;
    private Renderer _renderer;

    private void Awake() => _renderer = GetComponentInChildren<Renderer>();

    // 몬스터와 충돌 체크 시 호출 (넉백 실행)
    public void Play(Vector3 mstPos, float knBackFoc, float KnBackTime)
    {
        Vector3 knDir = (transform.position - mstPos).normalized; // 몬스터 반대방향 (넉백 방향) 계산
        knDir.y = 0; // 위아래로 튀는것 방지

        transform.DOKill();

        // (레이저를 쏘는시점, 쏘는방향, 쏘는 길이, 검사대상 wall레이어로 설정된 오브젝트만) = 넉백방향으로 1거리안에 벽이 없다면 실행
        if (!Physics.Raycast(transform.position, knDir, 1f, wallLayer))
        {
            transform.DOMove(transform.position + knDir * knBackFoc, KnBackTime)
                     .SetEase(Ease.OutQuad) // 부드러운 움직임 Out = 종료지점 속도 조절
                     .SetLink(gameObject);
        }
    }

    // 오브젝트 본인 또는 자식에 붙어있는 랜더러를 찾아 빨간색으로 변경
    public void FlashRed(float duration = 0.1f)
    {
        if (_renderer == null) return;

        _renderer.material.DOKill();
        _renderer.material.DOColor(Color.red, duration)
                 .SetLoops(2, LoopType.Yoyo); // 0.1초동안 빨간색으로 왔다갔다 = yoyo
    }

    public void DieEffect(System.Action onCompleteCallback)
    {
        // 사망 시 슬로우 모션 연출 (0.2배속으로 1초동안 변화)
        DOTween.To(() => Time.timeScale, x => Time.timeScale = x, 0.2f, 1f).SetUpdate(true);

        // 캐릭터가 바닥으로 서서히 이동 (가라앉는 연출)
        transform.DOMoveY(transform.position.y - 1f, 1.5f)
                 .SetEase(Ease.InQuad)
                 .SetUpdate(true);

        // 3초 기다린 후 콜백(게임종료 등) 호출
        DOVirtual.DelayedCall(3f, () => {
            Time.timeScale = 1f;
            onCompleteCallback?.Invoke(); // 전달받은 GM.EndGame 등 실행
        }).SetUpdate(true);
    }
}
