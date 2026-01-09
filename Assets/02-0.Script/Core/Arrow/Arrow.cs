using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class Arrow : MonoBehaviour, ICollectible
{
    [SerializeField] StatData_Sc data;

    float finalDmg;
    Vector3 dir;
    bool isStuck = false;
    float pDirSpd = 10f;

    void Update()
    {
        if (!isStuck)
        {
            if (dir != Vector3.zero)
            {
                transform.position += dir * pDirSpd * Time.deltaTime;
                transform.rotation = Quaternion.LookRotation(dir);
            }
        }
    }

    public void Init(Vector3 d)
    {
        dir = d.normalized;
        if (data != null) { finalDmg = data.Dmg; }
        else { finalDmg = 10f; }

        isStuck = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isStuck || other.CompareTag("Player") || other.gameObject == gameObject) { return; }

        if (other.gameObject.CompareTag("Monster"))
        {
            // 몬스터에게 박히는 연출만 실행
            StickTget(other.transform);
            //gameObject.tag = "StuckArrow";

            // 핸들러를 찾고 없으면 즉석에서 추가
            var handler = other.GetComponent<ArrowStuck>();
            if (handler == null) handler = other.AddComponent<ArrowStuck>();
            handler.RegArrow(this);

            // 데미지 전달 로직 (인터페이스 사용 권장 혹은 SendMessage 등 활용)
            if (other.TryGetComponent<Base>(out var tgtBase))
            {
                tgtBase.TakeDmg((int)finalDmg);
            }
        }
        else if (other.gameObject.CompareTag("Wall"))
        {
            isStuck = true;
            gameObject.tag = "StuckArrow";
        }
    }

    void StickTget(Transform tget)
    {
        isStuck = true;
        transform.SetParent(tget);
    }

    public void Collect() { Retrieve(); }

    public void Retrieve()
    {
        // 몬스터와의 연결 해제는 몬스터 쪽에서 이벤트를 통해 처리하도록 유도
        Destroy(gameObject);
    }

    public void Drop()
    {
        isStuck = false;
        transform.SetParent(null);
        transform.DOKill();

        float grdY = 0.2f;
        Vector3 jumpPos = transform.position + (transform.forward * -0.5f);
        jumpPos.y = grdY;

        transform.DOJump(jumpPos, 0.5f, 1, 0.8f)
            .SetEase(Ease.OutBounce)
            .SetLink(gameObject, LinkBehaviour.KillOnDestroy)
            .OnComplete(() => {
                if (this != null)
                {
                    isStuck = true;
                    gameObject.tag = "StuckArrow";
                }
            });
    }

    private void OnDestroy() { transform.DOKill(); }
}