/*using Cysharp.Threading.Tasks;
using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

// 감독 : 플레이어 거리 계산, 진동감지, 전체 이동방향 결정, 팀멤버들에게 명령
// 진동발생기, 뭉침방지(그룹 중심에서 살짝씩 떨어져서 걷게해야) 필요 
// 공격로직, 몬스터 스폰이 필요 
public class Jombie_Group : MonoBehaviour
{
    //public StatData_Mst groupData; // 공유 데이터 박스 그룹데이터 따로 만들어야되나 
    public Transform tgt;       // 추격 대상 (Player)
    
    [Header("감지 거리 설정")]
    public float detectDist = 30f; // 큰 진동 감지 (Walk1)
    public float detectDist_weak = 15f; // 약한 진동 감지 (Walk1)
                                   // 근데 진동감지는 이벤트를 띄워서 해당이벤트 위치에서 거리를 넣으면 좋을듯 
    public float traceDist = 10f;   // 추격 시작 (Walk2)
    public float runDist = 5f;     // 전력 질주 (Run)

    [Header("방황 설정")]
    public float wanderRadius = 5f;    // 방황 시 이동할 최대 거리
    
    float wanderTimer = 3f;    // 다음 방황까지 남은 시간
    bool hasDetected = false;   //  현재 그룹이 무언가를 감지했는지 여부

    List<Zombie_Brain> members = new List<Zombie_Brain>();
    Zombie_Brain leaderBrain;
    MstStat _stat;          // 스탯 데이터 참조 (Stat)

    Vector3 moveTgt;            // 이동 목표 지점 (Move Target)
    public MstState curGrState = MstState.Idle;
    bool isAILive = true;

    bool ising = true;       // 소환 직후 입구에서 벗어나는 중인가?
    Vector3 entryDir;        // 진입 방향

    void Awake()
    {
        _stat = GetComponent<MstStat>();

        if (members == null) { members = new List<Zombie_Brain>(); }

        GameObject go = GameObject.FindWithTag("Player");
        if (go != null) { tgt = go.transform; }
        else Debug.LogError("태그가 'Player'인 오브젝트를 찾을 수 없습니다!");

        // 자식으로 붙어있는 좀비들의 Brain을 모두 수집
        foreach (Transform child in transform)
        {
            if (child.TryGetComponent<Zombie_Brain>(out var brain))
            {
                members.Add(brain);
                if (brain.isLeader) leaderBrain = brain; // 리더 저장
            }
        }

        // 소환되자마자 맵 안쪽(플레이어 방향 등)으로 나아갈 방향 설정 //이건 랜덤으로 설정
        entryDir = (tgt.position - transform.position).normalized;
    }

    void Start()
    {
        if (tgt == null) { tgt = GameObject.FindWithTag("Player")?.transform; }

        ExitSp().Forget();    // 2초 동안은 소환문에서 벗어나는 로직 실행 

        GrLoop().Forget();
    }

    private async UniTaskVoid ExitSp()  //소환 직후 이동 로직 
    {
        var ct = this.GetCancellationTokenOnDestroy();
        if (_stat == null) _stat = GetComponent<MstStat>();

        if (tgt == null)    //플레이어를 못 찾았다면 기본 방향 설정(에러방지)
        {
            GameObject go = GameObject.FindWithTag("Player");
            if (go != null) tgt = go.transform;
        }

        // 1프레임 대기: 자식 좀비들이 Awake에서 myOffset을 계산할 시간을 줌 
        await UniTask.Yield(PlayerLoopTiming.Update, ct);

        float exitTime = 1.2f; // 2초간 이동
        ChangeGrState(MstState.Walk1);

        while (exitTime > 0)
        {
            // 매 프레임 오브젝트가 살아있는지 체크
            if (this == null || _stat == null) { return; }

            Vector3 moveDir = entryDir == Vector3.zero ? Vector3.forward : entryDir;

            transform.position += entryDir * _stat.spd * Time.deltaTime;
            exitTime -= Time.deltaTime;

            // 토큰을 전달하여 파괴 시 즉시 중단 
            await UniTask.Yield(PlayerLoopTiming.Update, ct);
        }
        ising = false; // 진입 종료 -> 이제 정상 AI 작동
    }

    // 진동 이벤트가 발생했을 때 외부에서 호출해줄 함수
    public void OnVibration(Vector3 pos, float power)
    {
        float dist = Vector3.Distance(transform.position, pos);

        // 강도에 따른 감지 범위 체크
        if (dist <= power)
        {
            hasDetected = true;
            moveTgt = pos; // 소리 난 곳으로 목표 설정
            // 아직 플레이어를 발견 못한 상태라면 소리 난 곳으로 걷기 시작
            Debug.Log($"{gameObject.name}: 진동 감지! 해당 위치로 이동합니다.");
            if (curGrState == MstState.Idle) { ChangeGrState(MstState.Walk1); }
        }
    }

    // 1,000마리를 위해 업데이트 주기를 0.2~0.5초 정도로 조절 (성능 최적화)
    private async UniTaskVoid GrLoop()  //Grpup
    {
        var ct = this.GetCancellationTokenOnDestroy();

        while (isAILive)
        {
            // 진입 중일 때는 거리 계산 AI를 잠시 멈춤
            if (ising) { await UniTask.Delay(TimeSpan.FromSeconds(0.2f), cancellationToken: ct); continue; }

            float dist = Vector3.Distance(transform.position, tgt.position);
            MstState nextState = MstState.Idle;
            float spdM = 0;

            //이미 감지했거나, 플레이어가 아주 가까이(runDist) 왔을 때만 추적 시작
            if (hasDetected || dist <= runDist)
            {
                hasDetected = true; // 한 번 감지하면 계속 추적 모드

                if (dist <= runDist)
                {
                    nextState = MstState.Run;
                    spdM = _stat.spd * 3f;
                    moveTgt = tgt.position;
                }
                else if (dist <= traceDist)
                {
                    nextState = MstState.Walk2;
                    spdM = _stat.spd * 1.5f;
                    moveTgt = tgt.position;
                }
                else 
                {
                    nextState = MstState.Walk1;
                    spdM = _stat.spd;
                }
            }
            else
            {
                //  방황(Wander) 
                nextState = MstState.Walk1;
                spdM = _stat.spd * 0.5f; // 방황할 때는 천천히

                wanderTimer -= 0.2f; // 루프 주기만큼 차감
                if (wanderTimer <= 0)
                {
                    // 랜덤한 주변 지점을 목표로 설정
                    Vector2 randCircle = UnityEngine.Random.insideUnitCircle * wanderRadius;
                    moveTgt = transform.position + new Vector3(randCircle.x, 0, randCircle.y);
                    wanderTimer = UnityEngine.Random.Range(3f, 6f); // 3~6초마다 방향 전환
                }
            }

            ChangeGrState(nextState);


            // [이동 로직] 부모가 직접 이동하면 자식(Brain)들은 Update에서 따라옴
            if (spdM > 0)
            {
                Vector3 dir = (moveTgt - transform.position).normalized;

                
                dir += GetDir();  //다른 대장좀비와의 거리 유지
                dir = dir.normalized;       // 최종 방향 정규화

                // 1,000마리도 대응 가능을 위해 단순 좌표 이동 사용 
                //transform.position += dir * spdM * Time.deltaTime;
                transform.position += dir * spdM * 0.2f;

                int dirIdx = CalcDir(dir);
                foreach (var m in members) m.SetDirection(dirIdx);
            }
            await UniTask.Delay(TimeSpan.FromSeconds(0.2f), cancellationToken: ct);// 0.2초마다 판단
        } 
    
    }

    // 주변 대장좀비(Jombie_Group)들을 서치해서 밀어내는 방향 계산 
    private Vector3 GetDir()
    {
        Vector3 separation = Vector3.zero;

        // 3D 환경이므로 OverlapSphere 사용 (MonsterGroup 레이어 체크) 주변 좀비 대장들 검색 
        Collider[] hits = Physics.OverlapSphere(
            transform.position, 4f, LayerMask.GetMask("Leader"));

        foreach (var other in hits)
        {
            if (other.gameObject == gameObject) continue;

            // 서로의 거리에 반비례해서 밀어내는 힘 계산
            Vector3 diff = transform.position - other.transform.position;

            float distance = diff.magnitude;
            if (distance < 0.1f) distance = 0.1f; // 0나누기 방지

            separation += diff.normalized / distance;   //거리가 멀수록 미는 힘은 약하게 가까울수록 강하게 
        }

        return separation;
    }

    // 상태 변경 시 멤버들에게 일괄 명령
    private void ChangeGrState(MstState next)
    {
        if (curGrState == next) return;
        curGrState = next;
        foreach (var m in members) m.SetState(next);
    }

    // 벡터를 8방향 인덱스(0~7)로 변환
    private int CalcDir(Vector3 dir)
    {
        float angle = Mathf.Atan2(dir.z, dir.x) * Mathf.Rad2Deg;
        if (angle < 0) angle += 360;
        // 0:우, 1:우상, 2:상, 3:좌상, 4:좌... 식의 계산 (사용자 규칙에 맞춰 수정)
        return Mathf.RoundToInt(angle / 45f) % 8;
    }


}
*/