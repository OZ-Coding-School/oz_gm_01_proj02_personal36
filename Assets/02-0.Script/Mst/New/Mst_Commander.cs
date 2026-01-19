using System.Collections.Generic;
using Unity.VisualScripting;

//using System.Diagnostics;
using UnityEngine;
using static Animancer.IUpdatable;

// [Logic] 모든 AI 판단과 이동 명령을 담당하는 클래스
public class Mst_Commander : MonoBehaviour
{
    private Stat _stat;                           // _stat: Monster Stat (몬스터 기본 속도 데이터 참조)
    private List<Brain> mbs = new List<Brain>();  // members: Brain List (명령을 받을 자식 좀비 리스트)

    public MstState curState = MstState.Idle;     // (현재 그룹의 상태)
    float _atkCooldown = 1.5f;            // 공격 간격 (Attack Cooldown)
    float _lastAtkTime;                   // 마지막 공격 시점

    // 포위 후 복귀를 위해 초기 대열 위치를 저장할 딕셔너리 추가
    private Dictionary<Brain, Vector3> _orgOffs = new Dictionary<Brain, Vector3>();

    // 유휴 상태에서 방황(배회)하기 위한 변수들 추가
    Vector3 _wanderPos;                   // 방황 목표 지점
    float _wanderTimer;                   // 다음 방황까지의 시간
    //bool _isWandering = false;            // 현재 방황 중인지 여부
    bool _isWaiting = false;              //대기 상태

    [Header("회피 설정")]                 // 주변 그룹 감지
    public float detectRange = 8f;        // detectRange: 주변 그룹 탐색 반경 (Detection Range)
    public LayerMask mstLayer;            // monsterLayer: 커맨더가 속한 레이어 (Monster Layer)

    //  소리/진동 감지 관련 
    private Vector3 _viPos;                // _vibrationPos: 감지된 진동 위치 (Vibration Position)
    private bool _hasVi = false;    // _hasVibration: 진동 감지 여부 (Has Vibration)
    private float _viHoldTime = 5f; // _vibrationHoldTime: 감지 후 유지 시간
    private float _viTimer;

    void Awake()
    {
        _stat = GetComponent<Stat>();
    }

    void Start()
    {
        Init();

        _wanderPos = transform.position;    //소환되자마자 첫 방황 목표를 자기 위치로 설정 
    }

    void Update()
    {
        // Player 태그를 가진 오브젝트를 씬에서 찾아냄
        GameObject player = GameObject.FindWithTag("Player");

        if (player != null && _stat != null)
        {
            // 커멘더와 플레이어 사이의 실제 거리를 계산
            float dist = Vector3.Distance(transform.position, player.transform.position);

            //  12f(추적 거리) 내에 있을 때만 플레이어를 쫓고, 아니면 방황함 
            if (dist <= 12f)
            {
                _isWaiting = false;      // 플레이어 감지 시 방황 중단
                _hasVi = false;         // 직접 발견 시 진동 정보는 초기화
                ExecuteAI(player.transform, 6f, 12f);
            }      
            else if (_hasVi)  // 플레이어는 안 보이지만 진동을 느꼈을 때
            {
                ReactToVi();
            }
            else
            {
                // 거리가 멀면 플레이어 정보를 무시하고 방황 로직만 수행 
                Wander();
            }
        }
    }

    // OnVibration: 플레이어의 Anim 스크립트에서 호출할 진동 수신
    // pos: 진동 발생 좌표 / power: 진동 강도(범위)
    public void OnVi(Vector3 pos, float power)
    {
        // 진동 중심과의 거리를 재서 power(20) 이내일 때만 반응 
        float distToNoise = Vector3.Distance(transform.position, pos);

        if (distToNoise <= power)
        {
            // 진동 위치를 저장하고 추적 모드로 전환 
            _viPos = pos;
            _hasVi = true;
            _viTimer = Time.time + _viHoldTime; // 5초간 해당 지점 조사
            _isWaiting = false;
        }
    }

    // ReactToVibration: 감지된 진동 지점으로 이동하여 조사함
    private void ReactToVi()
    {
        _stat.StateUp(MstState.Walk2);

        // 진동 지점에 도착했거나 시간이 다 되면 진동 감지 해제
        if (Vector3.Distance(transform.position, _viPos) < 1.0f || Time.time > _viTimer)
        {
            _hasVi = false;
            _isWaiting = true;
            _wanderTimer = Time.time + 2f; // 도착 후 잠시 경계
            return;
        }

        Move(_viPos, _stat.baseSpd * 1.5f); // 방황보다 조금 더 빠르게 조사
    }

    public void Init()    // 초기 설정: 필요한 컴포넌트와 자식 좀비들을 수집 
    {
        //  만약 Awake에서 실패했을 경우를 대비해 다시 한번 체크함 
        if (_stat == null) _stat = GetComponent<Stat>();

        mbs.Clear();                    //기존 리스트를 비우고 현재 자식으로 등록된 모든 브레인 컴포넌트를 새로 수집 
        _orgOffs.Clear();               // 초기화 시 (대열)딕셔너리도 비움
        GetComponentsInChildren(mbs);   // 자식 오브젝트에 붙은 모든 Brain을 리스트에 저장

        if (mbs.Count == 0)     //만약 자식들이 수집되지 않았다면 위치부여 로직을 실행하지 않고 종료
        {
            Debug.LogWarning($"{gameObject.name}: 자식 좀비(Brain)를 찾을 수 없습니다. 배치를 중단합니다.");
            return; //-------------------------------
        } 

        // 생성된 모든 자식(Brain)들을 순회하며 겹치지 않는 고유 오프셋을 하달함 
        for (int i = 0; i < mbs.Count; i++)
        {
            // 1.5 유닛 반경 내에서 X, Z축 기준 랜덤 좌표 생성 (Y는 0 고정)
            float range = 1.5f;
            Vector3 randomPos = new Vector3(Random.Range(-range, range), 0, Random.Range(-range, range));

            // 계산된 랜덤 좌표를 각 자식의 myOffset 변수에 할당하여 고유 위치 지정
            mbs[i].myOffset = randomPos;

            // 나중에 복귀할 수 있게 초기 랜덤 좌표 저장
            _orgOffs[mbs[i]] = randomPos;
        }
    }

    // [메인 함수] 플레이어와의 거리와 상황에 따라 무리의 행동을 결정 (플레이어위치, 달리기거리, 추적거리) 
    public void ExecuteAI(Transform tgt, float runD, float trcD)
    {
        if (tgt == null || _stat == null) 
        {
            Debug.LogWarning("<커맨더>타겟(플레이어)가 없습니다. 또는 스탯을 찾을수 없습니다. ");
            return; 
        }                                // 타겟 없으면 리턴----------------------------

        // 1. 플레이어와의 거리 계산
        float dist = Vector3.Distance(transform.position, tgt.position);

        float moveSpd = _stat.curSpd;
        //if (dist < 1.2f) { moveSpd = -_stat.curSpd * 0.5f; }// 너무 가까우면 뒷걸음질

        // 새 변경점: 플레이어가 아주 가까울 때 (3m 이내) 대열 무시 로직 작동 
        if (dist <= 3f)
        {
            OrderAtk(tgt);                   // 거리 내 모든 좀비 공격 명령
        }
        else
        {
            if (dist <= runD) _stat.StateUp(MstState.Run);
            else if (dist <= trcD) _stat.StateUp(MstState.Walk2);
        }

        //  파고들기 방지 (1.5m 이상일 때만 추격 이동)
        if (dist > 1.2f)
        {
            Move(tgt.position, _stat.curSpd);
        }
        else
        {
            //  사거리 도달 시 이동을 멈추고 Idle 상태로  전환
            _stat.StateUp(MstState.Idle);
        }
    }

    
    //void SurroundP(Transform tgt)    // SurroundPlayer: 플레이어를 둥글게 포위하도록 대열 수정
    //{
    //    for (int i = 0; i < mbs.Count; i++)
    //    {
    //        if (mbs[i] == null) continue;
            
    //        float angle = i * (Mathf.PI * 2 / mbs.Count);   // 좀비 수에 맞춰 원형 각도 계산
    //        float radius = 1.8f; //  포위 반지름 (공격 사거리에 맞춤)

    //        Vector3 surroundPos = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;

    //        // 플레이어 쪽을 바라보는 방향으로 오프셋을 부드럽게 전환
    //        mbs[i].myOffset = Vector3.Lerp(mbs[i].myOffset, surroundPos, Time.deltaTime * 3f);
    //    }
    //}

    private void ResetFormation()   // ResetFormation: 원래의 랜덤 대열로 복구
    {
        foreach (var m in mbs)
        {
            if (m != null && _orgOffs.ContainsKey(m))
            {
                //  저장해뒀던 원래 오프셋으로 서서히 복귀
                m.myOffset = Vector3.Lerp(m.myOffset, _orgOffs[m], Time.deltaTime * 2f);
            }
        }
    }

    private void OrderAtk(Transform tgt)          // 주변 자식들에게 공격 명령 하달
    {
        if (Time.time < _lastAtkTime + _atkCooldown) { return; }

        bool anyoneAtked = false;

        int attackCount = 0;
        foreach (var m in mbs)
        {
            if (m == null) continue;

            float d = Vector3.Distance(m.transform.position, tgt.position);

            // 거리(2.2m)만 맞으면 인원수 제한(3명) 없이 모두 공격 
            if (d <= 2.2f)
            {
                m.SetAtk();
                anyoneAtked = true;
            }
        }

        if (attackCount > 0) _lastAtkTime = Time.time;
    }

    void Wander()
    {
        //  대기 중일 때는 타이머가 다 될 때까지 움직이지 않음 
        if (_isWaiting)
        {
            _stat.StateUp(MstState.Idle); // 상태를 Idle로 변경하여 애니메이션 정지

            if (Time.time > _wanderTimer)
            {
                // 대기 시간이 끝나면 새로운 목적지를 정하고 대기 해제 
                //float range = 4f;
                _wanderPos = GetWanderPos();    //주변 그룹 확인 후 좌표 반환
                _isWaiting = false;
            }
            return; // 대기 중이므로 아래 이동 로직을 타지 않음
        }

        //  걷기 애니메이션을 재생하며 느린 속도로 이동
        _stat.StateUp(MstState.Walk1);
        float wanderSpd = _stat.baseSpd * 0.5f; // 방황은 기본 속도의 절반으로

        // 목적지에 거의 도착했거나 타이머가 다 되면 새로운 목적지 설정 
        if (Vector3.Distance(transform.position, _wanderPos) < 0.5f)
        {
            // 목적지 도착 시 대기 모드로 전환하고 2~4초간 대기하도록 타이머 설
            _isWaiting = true;
            _wanderTimer = Time.time + Random.Range(5f, 9f);
            return;
        }

        // 목적지까지 거리가 남았을 때만 이동, 자식들은 자동으로 따라옴 
        
        Move(_wanderPos, wanderSpd);

    }

    //   주변 그룹이 없는 방향을 우선하여 목적지 계산
    private Vector3 GetWanderPos()
    {
        //  주변의 다른 커맨더들을 감지함 
        Collider[] others = Physics.OverlapSphere(transform.position, detectRange, mstLayer);
        Vector3 avoidDir = Vector3.zero;
        int count = 0;

        foreach (var col in others)
        {
            if (col.gameObject == this.gameObject) continue; //  자기 자신은 제외

            //  타 그룹에서 멀어지는 방향 벡터 합산 
            Vector3 diff = transform.position - col.transform.position;
            avoidDir += diff.normalized;
            count++;
        }

        float range = 5f;
        Vector3 finalPos;

        if (count > 0)
        {
            // 주변에 그룹이 있다면 그 반대 방향으로 랜덤 가중치를 주어 목적지 설정 
            avoidDir = avoidDir.normalized;
            Vector3 randomOffset = new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f));
            finalPos = transform.position + (avoidDir + randomOffset).normalized * range;
        }
        else
        {
            // 주변에 아무도 없다면 완전 랜덤 방향으로 설정
            finalPos = transform.position + new Vector3(Random.Range(-range, range), 0, Random.Range(-range, range));
        }

        return finalPos;
    }

    // 모든 멤버의 애니메이션 상태를 일괄적으로 교체하는 함수
    public void ApplyState(MstState next)
    {
        // 이미 해당 상태라면 중복 호출 방지
        if (curState == next) return;                               // 상태 동일하면 리턴
        curState = next;                                            // 상태 갱신

        // 모든 자식 좀비들의 SetState 함수를 호출하여 아틀라스 교체
        foreach (var m in mbs) m.SetState(next);                // 모든 멤버 상태 변경
    }

    // 그룹의 위치를 실제로 옮기고 시선을 처리하는 함수
    private void Move(Vector3 tgtPos, float spd)
    {
        // 타겟을 향한 방향 벡터 계산 및 정규화
        Vector3 dir = (tgtPos - transform.position).normalized;  // 방향 정규화

        float distToTgt = Vector3.Distance(transform.position, tgtPos);
        if (distToTgt < 0.5f) return;   //이미 충분히 가까우면 이동하지 않음

        //  Scene 뷰에서 이동 방향을 한눈에 보기 위해 노란색 선 출력 (계속 있는게 나은듯)
        Debug.DrawRay(transform.position, dir * 3f, Color.yellow);

        //  이동 전 위치를 기억함 
        Vector3 lastPos = transform.position;
        Vector3 movement = dir * spd * Time.deltaTime;
        transform.position += movement;

        // 좌표를 더했는데도 위치가 변하지 않았다면 물리적 충돌이나 강제 고정 상태임 
        if (transform.position == lastPos)
        {
            //  이 로그가 뜬다면 Rigidbody의 Freeze Position이나 다른 오브젝트와의 충돌 문제임---------
            Debug.LogWarning($"{gameObject.name}: 좌표 이동이 물리적 혹은 설정 문제로 차단되었습니다!");
        }

        // 방향 벡터를 0~7 사이의 8방향 인덱스로 변환
        int dirIdx = CalcDir(dir);                                  // 방향 인덱스 계산
        // 모든 자식 좀비들에게 쳐다볼 방향 하달
        foreach (var m in mbs) m.SetDir(dirIdx);                // 모든 멤버 시선 변경
    }

    // 벡터값을 기반으로 8방향 인덱스(각도)를 계산하는 함수
    private int CalcDir(Vector3 dir)
    {
        // Atan2를 사용하여 x, z 평면상의 각도(Degree)를 구함
        float angle = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;    // 각도 계산

        angle += 180f;   //만약 앞뒤가 뒤집혀 보인다면 주석 해제
        if (angle < 0) angle += 360;                                // angle: 각도를 양수로 보정 (0~360)

        // 45도 단위로 나누어 0~7 사이의 값으로 변환
        return Mathf.RoundToInt(angle / 45f) % 8;                   // 8방향 인덱스 리턴
    }
}