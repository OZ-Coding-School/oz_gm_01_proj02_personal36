using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using UnityEngine.AI;

public class EnemyBT : MonoBehaviour
{
    BT_Node root;   //행동트리의 시작 노드

    [Header("기본 설정")]
    [SerializeField, Tooltip("목표 플레이어")] Transform Tgt;
    [SerializeField, Tooltip("플레이어를 추적하는 거리")] float chaseDist = 5f;
    [SerializeField, Tooltip("공격애니메 사용 사거리")] float atkRange = 2f;
    [SerializeField, Tooltip("몬스터 이동속도")] float moveSpd = 2f;

    [Header("경로 탐색 참조")]
    [SerializeField, Tooltip("경로 탐색 컴포넌트 참조")] PathFinder phFin;    //BFS 알고리즘 실행을 위한
    [SerializeField, Tooltip("그리드 좌표 경로 리스트")] List<Vector2Int> phList; //BFS 알고리즘을 실행하기 위해 
    [SerializeField, Tooltip("현 리스트의 몇번째 좌표를 향해 가는지를 나타내는 인덱스")] int phIdx = 0;

    Animator anim;
    Tween tween;

    private void Awake()
    {
        anim = GetComponent<Animator>();
        phFin = GetComponent<PathFinder>();
    }

    void Start()
    {
        root = new BT_Selector(new List<BT_Node>    //행동 트리 구조
        {
            new BT_Sequence(new List<BT_Node>   //1순위 : 공격 (사거리 체크 -> 공격 실행)
            {
                new BT_Leaf(AtkDistChk), new BT_Leaf(AtkPlayer), 
            }),
            new BT_Sequence(new List<BT_Node>   //2순위 : 추격 (인식거리 체크 -> BFS 경로 이동)
            {
                new BT_Leaf(ChaseDistChk), new BT_Leaf(ChasePlayer), 

            }),

            new BT_Leaf(Idle)   //3순위 : 대기
        });

      

    }

    // Update is called once per frame
    void Update()
    {
        if(Tgt == null) { return; }
        root.Evaluate(); //트리 순회 시작 (적이 어떤 행동을 취할지 결정 = 하위노드들을 훑은 뒤 Success, Failure, Running 중 하나의 값을 반환)
    }

    //람다식 함수(그냥 리턴), 행동트리의 잎은 매개변수가 없는 함수만 받을수 있기 때문에 매개변수를 받는 함수를 가짜함수로 만들어서 호출하는 방식
    BT_NodeStatus AtkDistChk() => RangeChk(atkRange);   // => 오른쪽 결과를 반환(리턴)해라 
    BT_NodeStatus ChaseDistChk() => RangeChk(chaseDist);
    
    BT_NodeStatus Idle()    //대기 행동(적이 아무것도 찾지 못했을때)
    {
        AnimCag("IDLE");    //대기 애니 재생
        return BT_NodeStatus.Success;   //대기를 성공적으로 수행헀다고 부모 노드에게 전달 
    }

    BT_NodeStatus AtkPlayer()
    {
        LookTgt(Tgt.position);  //적을 바라봄
        AnimCag("ATTACK");  //공격 애니 재생

        transform.DOComplete(); //이전 연출 종료
        transform.DOPunchPosition(transform.right * 0.5f, 0.4f, 2, 0.5f) //공격시 뒤로 살짝 물러났다가 앞으로 찌르는듯한 연출
            .SetUpdate(UpdateType.Normal, true);

        return BT_NodeStatus.Success;   //성공 반환
    }

    BT_NodeStatus ChasePlayer()
    {
        AnimCag("MOVE");    //이동 애니 재생

        //현재 위치와 타겟 위치를 그리드 좌표로 계산 (월드좌표를 그리드매니저가 인식할수 있는 정수형 그리드 좌표(벡터2인트)로 바꾸는 역할)
        //현재 x위치를 반올림, mathf.Abs = 그리드매니저에서 타일을 생성할때 Y축을 음수로 배치했으므로 다시 양수 인덱스로 바꿈(절대값)
        //2D에서는 x,y, 3D에서는 x,z
        Vector2Int GridPos = new Vector2Int(Mathf.RoundToInt(transform.position.x), Mathf.Abs(Mathf.RoundToInt(transform.position.z)));
        Vector2Int tgtGridPos = new Vector2Int(Mathf.RoundToInt(Tgt.position.x), Mathf.Abs(Mathf.RoundToInt(Tgt.position.z)));

        //경로가 비었거나 플레이어가 이동해서 목표지점이 바뀌었을때만 경로 다시 계산
        if (phList == null || phList.Count == 0 || phList[phList.Count - 1] != tgtGridPos)
        {
            phFin.start = GridPos;
            phFin.end = tgtGridPos;
            phList = phFin.GetBFSPath();    //패스파인더 스크립트의 BFS 알고리즘으로 길 찾기
            phIdx = 0;  //새로운 경로, 경로의 첫번째 칸부터 다시 시작
        }

        if (phList != null && phIdx < phList.Count) //경로 유효성 검사(따라갈 경로 존재 && 목적지 도착하지 않았는지)
        {
            Vector3 worldGoal = new Vector3(phList[phIdx].x, transform.position.y, -phList[phIdx].y);  //좌표변환 = 그리드좌표 -> 유니티 월드좌표로

            //목표타일에 가까워지면 다음 타일 인덱스 증가시켜 다음 목적지 타일로 타겟 변경
            if(Vector3.Distance(transform.position, worldGoal) < 0.1f) { phIdx++; }

            //이동(MoveTowards)과 회전 처리
            //transform.position = Vector3.MoveTowards(transform.position, worldGoal, moveSpd * Time.deltaTime);
            transform.DOMove(Vector3.MoveTowards(transform.position, worldGoal, moveSpd * Time.deltaTime), 0.05f)
                .SetEase(Ease.Linear);
            LookTgt(worldGoal);

            return BT_NodeStatus.Running;   //이동중을 반환하여 행동트리가 이 행동을 계속 유지시킴 
        }

        return BT_NodeStatus.Failure;   //경로가 없거나 모든지점을 통과하면 시퀀스를 종료 
    }

    public void LookTgt(Vector3 goal)
    {
        //현재위치에서 목표지점을 향하는 벡터 계산, 노말라이즈 = 거리와 상관없이 방향만을 나타내도록 백터의 길이를 1로 만듬(정규화)
        Vector3 dir = (goal - transform.position).normalized;   
        dir.y = 0;  //y축 고정, 2D는 z축 고정

        //현재 위치와 목표위치가 같지 않을 경우 {앞방향을 기준으로 dir방향을 바라보게, (기본방향이 우측을 향하고 있는 경우 등 축이 맞지 않을때 90도 보정) 회전 0.1초동안 부드럽게
        if (dir != Vector3.zero) 
        {
            Quaternion tgtRot = Quaternion.LookRotation(dir);
            transform.DORotateQuaternion(tgtRot, 0.2f); 
        }
    }

    void AnimCag(string name)   //애니메이터 (변경하고 싶은 상태 이름)
    {
        if(anim == null) { return; }
        anim.SetBool("IDLE", name == "IDLE");   // ("파라미터명", 조건식) = 가져온것만 트루 나머진 자동 false
        anim.SetBool("MOVE", name == "MOVE");
        anim.SetBool("ATK", name == "ATK");
    }

    BT_NodeStatus RangeChk(float range)  //거리체크(기준 사거리)
    {
        if(Tgt = null) { return BT_NodeStatus.Failure; }

        float dist = Vector3.Distance(transform.position, Tgt.position);    //dist = 현재몬스터와 플레이어(타겟) 거리
        return dist < range ? BT_NodeStatus.Success : BT_NodeStatus.Failure;    //삼항연산자, 기준 사거리보다 작으면 성공반환(공격 or 추적할수있다.)
                                                                                //기준보다 멀면 실패반환 (시퀸스를 중단시키거나 셀렉터가 다음행동을 찾습니다.
    }
}
