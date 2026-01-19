using Cysharp.Threading.Tasks;
using System;
using UnityEngine;

// [Main] 전체 그룹의 AI 실행 타이밍을 결정하는 클래스
public class Main : MonoBehaviour
{
    public Transform playerTgt; // 추격할 대상 (Player Target)
    private Mst_Commander commander; // 실제 로직을 수행할 지휘관 컴포넌트

    [Header("거리 설정")]
    public float runDist = 5f;   // 이 거리 안에 들어오면 '질주' (Run Distance)
    public float traceDist = 15f; // 이 거리 안에 들어오면 '추격' (Trace Distance)

    void Awake()
    {
        commander = GetComponent<Mst_Commander>();
        commander.Init();   //지휘관 메서드 초기화 
    }

    void Start()
    {
        // 씬 내에서 Player 태그를 가진 오브젝트를 찾아 타겟으로 설정
        if (playerTgt == null) playerTgt = GameObject.FindWithTag("Player")?.transform;

        // AI 로직을 담은 메인 루프 실행 
        MainLoop().Forget();
    }

    private async UniTaskVoid MainLoop()
    {
        // 오브젝트가 파괴될 때 비동기 작업도 안전하게 멈추도록 토큰 생성
        var ct = this.GetCancellationTokenOnDestroy();

        while (true)
        {
            // 지휘관에게 현재 상황을 전달하고 (플레이어와 거리 계산)
            // 매개변수: (타겟 위치, 질주 기준 거리, 추격 기준 거리)
            commander.ExecuteAI(playerTgt, runDist, traceDist);

            // 성능 최적화를 위해 매 프레임이 아닌 0.2초마다 한 번씩 판단하도록 대기
            await UniTask.Delay(TimeSpan.FromSeconds(0.2f), cancellationToken: ct);
        }
    }
}