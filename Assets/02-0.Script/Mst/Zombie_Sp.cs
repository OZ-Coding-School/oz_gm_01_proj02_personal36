/*using Cysharp.Threading.Tasks;
using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;


public class ZombieSp : MonoBehaviour
{
    public GameObject groupPfb;    // 소환할 Jombie_Group 프리팹
    public GameObject leaderPfb;   // 대장 좀비 프리팹
    public GameObject followerPfb; // 일반 좀비 프리팹

    [Header("소환 지점")]
    public Transform[] spawnPoints;   // 맵의 소환 위치들

    public float startDelay = 2f;     // 첫 소환 대기
    public float minInterval = 1f;    // 최소 소환 주기

    [Header("난이도 설정")]
    public float curInterval = 5f;    // 현재 소환 주기 (점점 줄어듦)
    public int startGroupSize = 1;    // 초기 그룹 내 좀비 수
    public int maxGroupSize = 15;     // 최대 그룹 내 좀비 수

    bool isSpawning = true;
    //float timer = 0f;

    void Start()
    {
        SpawnLoop().Forget();
    }

    private async UniTaskVoid SpawnLoop()
    {
        var ct = this.GetCancellationTokenOnDestroy();
        //await UniTask.Delay(TimeSpan.FromSeconds(startDelay), cancellationToken: ct);

        while (isSpawning)
        {
            // 1. 적절한 소환 위치 찾기
            Transform targetPt = GetRandSpPoint();

            if (targetPt != null && groupPfb != null)
            {
                // 1. 소환 지점의 Y값을 무시하고 바닥 높이(0)로 강제 고정
                // targetPt.position.y를 쓰지 말고 0 또는 0.5f처럼 숫자를 직접 박으세요.
                float fixedY = 0f;

                float rX = UnityEngine.Random.Range(-0.5f, 0.5f);
                float rZ = UnityEngine.Random.Range(-0.5f, 0.5f);

                // 소환 지점의 좌표를 가져오되, Y값(높이)은 지면 높이(예: 0)로 고정
                Vector3 spawnPos = new Vector3(targetPt.position.x + rX, fixedY, targetPt.position.z + rZ);

                // 1. 그룹 부모 생성 (Z값 확인 위해 Vector3 재설정 가능)  
                GameObject groupObj = Instantiate(groupPfb, spawnPos, Quaternion.identity);

                // 2. 대장 생성 (부모의 위치에서 생성되도록 강제)
                GameObject leader = Instantiate(leaderPfb, groupObj.transform);
                leader.transform.localPosition = Vector3.zero;  //부모의 정중앙 

                for (int i = 0; i < startGroupSize; i++)    //부하생성
                {
                    GameObject follower = Instantiate(followerPfb, groupObj.transform);
                    follower.transform.localPosition = Vector3.zero; // 등장 시엔 뭉쳐있음
                }

                Vector3 escapeDir = GetEscapeDir(spawnPos); //3. 벽없는 방향 찾기

                //  돌진 시작 전 모든 좀비를 'Run' 상태로 변경 
                var brains = groupObj.GetComponentsInChildren<Zombie_Brain>();
                foreach (var brain in brains)
                {
                    brain.SetState(MstState.Run);
                }

                // 4. 등장 연출: 뭉쳐서 한 방향으로 돌진 (예: 1초 동안)
                // DOTween을 사용하면 매우 깔끔합니다.
                groupObj.transform.DOMove(groupObj.transform.position + escapeDir * 4f, 1.2f)
                    .SetEase(Ease.OutSine)
                    .SetLink(gameObject)
                    .OnComplete(() =>
                    {
                        // 4. 돌진이 끝나면 부하들이 각자의 위치로 흩어짐
                        if (groupObj != null)
                        {
                            ScatterFollowers(groupObj.transform);
                        }
                    });
            }

            // 4. 난이도 조절: 소환 주기 단축
            if (curInterval > minInterval) curInterval -= 0.05f;

            await UniTask.Delay(TimeSpan.FromSeconds(curInterval), cancellationToken: ct);
        }
    }

    // 주변 대장좀비를 서치해서 겹치지 않는 위치 반환 
    private Transform GetSpPointz()
    {
        List<Transform> validPts = new List<Transform>();

        foreach (var pt in spawnPoints)
        {
            // 주변 2m 반경에 'Leader' 레이어를 가진 물체가 있는지 체크
            Collider2D hit = Physics2D.OverlapCircle(pt.position, 2f, LayerMask.GetMask("Leader"));

            if (hit == null)
            {
                validPts.Add(pt);
            }
            else
            {
                // 소환이 안 된다면 콘솔에 "무엇" 때문에 안 되는지 뜰 겁니다.
                Debug.Log($"{pt.name} 지점 근처에 {hit.name}이(가) 있어서 소환 불가");
            }
        }

        if (validPts.Count > 0)
        {
            return validPts[UnityEngine.Random.Range(0, validPts.Count)];
        }

        return null; // 모든 소환지가 꽉 찼다면 이번엔 스킵
    }

    // 부하들 흩어지게 
    Transform GetRandSpPoint()
    {
        if (spawnPoints == null || spawnPoints.Length == 0) { return null; }

        // 그냥 리스트 중 랜덤으로 하나 반환
        int randomIndex = UnityEngine.Random.Range(0, spawnPoints.Length);
        return spawnPoints[randomIndex];
    }

    //(리더가 벽 없는 방향으로 돌진하며 등장)
    private Vector3 GetEscapeDir(Vector3 startPos)
    {
        Vector3 bestDir = Vector3.forward;
        float maxDist = 0;

        // 8방향으로 레이를 쏴서 가장 멀리 뚫려있는 방향을 선택
        for (int i = 0; i < 8; i++)
        {
            float angle = i * 45f;
            Vector3 dir = Quaternion.Euler(0, angle, 0) * Vector3.forward;

            // 3D 환경이므로 Raycast 사용 (지면에서 약간 띄운 0.5f 높이에서 발사)
            if (Physics.Raycast(startPos + Vector3.up * 0.5f, dir, out RaycastHit hit, 10f))
            {
                if (hit.distance > maxDist)
                {
                    maxDist = hit.distance;
                    bestDir = dir;
                }
            }
            else // 10m 이내에 아무것도 없다면 그 방향이 최고!
            {
                return dir;
            }
        }
        return bestDir;
    }

    // 부하들 흩어지게 하는 함수 추가
    void ScatterFollowers(Transform groupTrm)
    {
        foreach (var brain in groupTrm.GetComponentsInChildren<Zombie_Brain>())
        {
            // 리더가 아닌 부하들만 각자의 myOffset 지점으로 이동
            if (!brain.isLeader)
            {
                // 0.5~1초 동안 스르륵 자기 자리로 퍼지는 연출
                brain.transform.DOLocalMove(brain.myOffset, 0.8f)
                    .SetEase(Ease.OutBack);

                brain.SetState(MstState.Walk1); ;    // 흩어지면서 걷기 모드로 변경
            }
            else
            {
                // 리더도 걷기로 변경
                brain.SetState(MstState.Walk1);
            }
        }
    }
}
*/