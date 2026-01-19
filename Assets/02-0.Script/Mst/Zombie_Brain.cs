/*using CW.Common;
using Cysharp.Threading.Tasks;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;

//선수 : 개별행동, 감독 명령에 따라 아틀라스 교체, 실제 스프라이트 출력, 8방향 시선 처리 
public class Zombie_Brain : MonoBehaviour
{
    [Header("아틀라스")]
    public List<StateModule> stateModules;
    Dictionary<MstState, StateModule> moduleDic;

    [HideInInspector] public SpriteAtlas curAtlas;  // 현재 사용 중인 아틀라스 (Cur Atlas)
    public MstState curState = MstState.Idle;   //현재 상태를 열거형으로 저장

    //public SpriteAtlas idleAtlas;  // Idle 아틀라스
    //public SpriteAtlas walkAtlas;  // Walk 아틀라스
    //public SpriteAtlas walk2Atlas;  // Walk2 아틀라스
    //public SpriteAtlas runAtlas;   // Run 아틀라스
    //public SpriteAtlas atkAtlas;  // atk 아틀라스
    //public SpriteAtlas back_DieAtlas;  // 뒤로 사망 아틀라스
    //public SpriteAtlas Fow_DieAtlas;  // 앞으로 사망 아틀라스

    public bool isLeader = false;    //해당 좀비가 리더인지 확인하는 변수 

    //[SerializeField, Tooltip("스탯 데이터")] StatData_Mst data;
    
    
    public string actName = "Idle"; // 현재 상태 이름 (Action Name)

    MstStat _stat;          // 스탯 데이터 참조 (Stat)
    SpriteRenderer sr;     // 스프라이트 렌더러 (SR)

    string curAct = "";    // 현재 내부 액션 체크용 (Current Act)
    int curDir = 0;        // 방향 (0~7)
    int curFrame = 0;      // 프레임
    bool isLive = true;

    // 각 멤버만의 고유 위치 (뭉침 방지용) 
    public Vector3 myOffset;   
    Transform myTrm; // 캐싱용 (Trm) 캐싱 = 자주 사용하는 데이터를 미리 복사해두고 꺼내씀 

    void Awake()
    {
        myTrm = transform;  //성능에도 좋음 (트랜스폼 캐싱)
        sr = GetComponentInChildren<SpriteRenderer>();
        _stat = GetComponent<MstStat>();

        // 리더면 정중앙(0,0), 일반 좀비면 주변에 랜덤하게 배치
        if (isLeader)  
        {
            myTrm.localPosition = Vector3.zero; // 부모의 정중앙 (0,0,0
            myOffset = Vector3.zero;  
        }
        else   // 리더 주변 2m 반경 안으로 랜덤 오프셋 설정
        {      
            myOffset = new Vector3(UnityEngine.Random.Range(-5f, 5f),
                0,
                UnityEngine.Random.Range(-5f, 5f));

            myTrm.localPosition = myOffset; // 즉시 위치 적용
        }

        InitModules();
    }

    void Start()
    {
        PlayAnim().Forget();    //유니태스크 (이 작업이 끝날때까지 기다리않고 잊어먹는다) 오류방지
    }

    
    void Update()
    { 
        if (!isLive || transform.parent == null) { return; }
        // 부모(Group)가 이동할 때 자식도 부드럽게 자신의 위치로 따라감 

        // 리더와 부하의 역할 분리 
        if (isLeader)
        {
            // 1. 리더는 스스로 플레이어를 찾아 부모(Group)를 끌고 이동함
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                // 부모와 플레이어의 거리 체크 
                float dist = Vector3.Distance(transform.parent.position, player.transform.position);

                // 사거리(1.5m)보다 멀면 이동
                if (dist > 1.5f)
                {
                    // [속도 기반 애니메이션 결정] 값에 따라 다른 액션을 호출
                    MstState tgtState = MstState.Idle;;

                    if (_stat.spd > 0.1f && _stat.spd <= 1.0f) tgtState = MstState.Walk1;
                    else if (_stat.spd > 1.1f && _stat.spd < 3f) tgtState = MstState.Walk2;
                    else if (_stat.spd >= 3.0f) tgtState = MstState.Run;

                    SetState(tgtState);

                    // 이동 로직 (Y축 고정)
                    Vector3 dir = (player.transform.position - transform.parent.position).normalized;
                    Vector3 nextPos = transform.parent.position + (dir * _stat.spd * Time.deltaTime);
                    nextPos.y = 0.5f;
                    transform.parent.position = nextPos;
                }
                else
                {
                    // 사거리 안이면 공격
                    SetState(MstState.Atk);
                }
            }
        }
        else
        {
            // 부하는 기존처럼 부모 + 오프셋 위치로 고정
            myTrm.position = transform.parent.position + myOffset;
        }


    }
    
    private async UniTaskVoid PlayAnim()
    {
        var ct = this.GetCancellationTokenOnDestroy();  //이 객체가 파괴되면 알아서 멈추게 하는 토큰

        while (isLive)
        {
            UpSprite();
            curFrame++;

            // 실제 한 동작당 프레임 수 (예: 10장) 
            if (curFrame >= 10) curFrame = 0;

            // 기본 FPS 0.1초 대기
            await UniTask.Delay(TimeSpan.FromSeconds(0.1f), cancellationToken: ct);
        }
    }

    private void UpSprite()
    {
        // 좌우 반전 로직 (6번 방향 삭제했을 때 2번 뒤집기) - Idle만 지움 
        int renderDir = curDir;
        bool isFlip = false;
        if (curDir == 6) { renderDir = 2; isFlip = true; }

        sr.flipX = isFlip;

        // 규칙: "동작_방향_프레임" (예: Idle_0_5)
        //string spriteName = $"{actName}_{renderDir}_{curFrame}";
        // 확인된 이름 규칙: BakedSprite_Dir0_Frame0 
        string spriteName = $"BakedSprite_Dir{renderDir}_Frame{curFrame}";

        if (curAtlas != null) 
        {
            Sprite tgtSpr = curAtlas.GetSprite(spriteName);

            if (tgtSpr == null)
            {
                // *** [중요] 이 로그가 뜨면 이름이 틀린 겁니다 ***
                Debug.LogWarning($"<b>[Atlas Error]</b> {curAtlas.name}에서 <b>'{spriteName}'</b>를 못 찾음!");
            }
            else
            {
                sr.sprite = tgtSpr;
            }
        }
            
    }

    void InitModules()
    {
        moduleDic = new Dictionary<MstState, StateModule>();
        foreach (var m in stateModules)
        {
            if (!moduleDic.ContainsKey(m.stateType))
                moduleDic.Add(m.stateType, m);
        }
    }

    public void SetState(MstState newState) //상태를 변경하면 아틀라스도 알아서 바뀜
    {
        if (curState == newState && curAtlas != null) { return; }
        curState = newState;

        if (moduleDic.TryGetValue(newState, out StateModule m))
        {
            curAtlas = m.stateAt; // 모듈에 설정된 아틀라스로 교체
            curFrame = 0;

            actName = newState.ToString();
        }
    }
    public void SetDirection(int newDir) { curDir = newDir; }

}


//public void ChangeAction(string newAct) // 부모(Group)가 호출해주는 함수
//{
//    if (curAct == newAct) return;

//    curAct = newAct;
//    actName = newAct;   //actName도 같이 바꿔줘야 스프라이트 이름이 바뀜
//    curFrame = 0;

//    // 아틀라스 교체 로직
//    if (newAct == "Idle") { curAtlas = idleAtlas; }
//    else if (newAct == "Walk1") { curAtlas = walkAtlas; }
//    else if (newAct == "Walk2") { curAtlas = walk2Atlas; }
//    else if (newAct == "Run") { curAtlas = runAtlas; }
//    else if (newAct == "Atk") { curAtlas = atkAtlas; }
//}

*/