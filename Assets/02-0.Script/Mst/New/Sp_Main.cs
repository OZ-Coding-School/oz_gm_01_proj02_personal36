using Cysharp.Threading.Tasks;
using System;
using UnityEngine;

// 감독 : 소환 주기 및 타이밍 관리 (Spawn Main)
public class Sp_Main : MonoBehaviour
{
    public GameObject gPfb;  // 소환할 그룹 프리팹 (Group Prefab)
    public GameObject mbPfb; // 일반 좀비 프리팹 (Member Prefab)
    public Transform[] pts;  // 소환 지점들 (Points)

    public float gap = 5f;   // 소환 주기 (Interval Gap)
    public int size = 5;     // 그룹 내 좀비 수 (Group Size)

    private Sp_Origin ori;   // 로직 오리진 참조 (Origin)

    void Awake() => ori = GetComponent<Sp_Origin>();

    void Start() => SpLoop().Forget(); // 소환 루프 시작

    private async UniTaskVoid SpLoop()
    {
        var ct = this.GetCancellationTokenOnDestroy();

        while (true)
        {
            Transform pt = GetPt(); // 적절한 소환 위치 찾기

            // 메인에서는 오직 메서드 호출만 수행
            if (pt != null) ori.SpGroup(gPfb, mbPfb, pt, size);

            await UniTask.Delay(TimeSpan.FromSeconds(gap), cancellationToken: ct);
        }
    }

    // 랜덤 소환 지점 반환 (Get Point)
    private Transform GetPt()
    {
        if (pts == null || pts.Length == 0) return null;
        return pts[UnityEngine.Random.Range(0, pts.Length)];
    }
}