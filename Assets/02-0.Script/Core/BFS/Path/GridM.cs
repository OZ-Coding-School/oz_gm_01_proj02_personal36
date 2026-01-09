using DG.Tweening;
using System.Collections;
using System.Collections.Generic;


using UnityEngine;

public class GridM : MonoBehaviour
{
    [Header("기준 설정")]
    public float tileOffset = 5f;
    [SerializeField] Transform playerTgt;
    public Vector3 mapOrigin;

    public int rows = 13;
    public int cols = 17;
    
    public GameObject tilePfb;  // 타일 프리팹 

    [Header("데이터")]
    public int[,] gridData; // 실제 맵 데이터 저장소
    public List<Vector2Int> roadPos = new List<Vector2Int>(); // 길 좌표 리스트

    // 분리된 부품들 (컴포넌트)
    private GridGen _gen;
    private MstSp _sp;
    private PathFinder _pf;

    void Awake()
    {
        _gen = GetComponent<GridGen>();
        _sp = GetComponent<MstSp>();
        _pf = GetComponent<PathFinder>();

        gridData = new int[rows, cols]; //데이터 배열 초기화 
        _gen.Init(this);        //생성기 초기화
    }

    void Start()
    {
        // 플레이어 위치를 기준으로 맵 시작점 계산
        InitMap();

        // [지휘] 1. 지형 생성해라
        _gen.CreateGrid(rows, cols);

        // [지휘] 2. 첫 라운드 시작해라
        //FindAnyObjectByType<RoundM>()?.StartRound();
    }

    // [핵심] 몬스터 스폰 명령 (RoundM에서 이 매니저의 함수 하나만 호출하면 됨)
    public void RequestSpawn(int count)
    {
        if (_sp != null) { _sp.SpMstWave(roadPos, count); }
    }

    // [핵심] 맵 리셋 명령 (다음 라운드 진입 시)
    public void ResetMap()
    {
        _gen.ClearWalls();
        RePlayerPos();
    }

    private void InitMap()
    {
        if (playerTgt != null)
        {
            // 플레이어 첫 위치를 기준으로 맵 원점 계산 
            mapOrigin = new Vector3(playerTgt.position.x - (cols / 2 * tileOffset), 0, playerTgt.position.z - (rows / 2 * tileOffset));
        }
    }

    public void RePlayerPos()
    {
        // [사용자 주석 스타일 유지] 리지드바디 속도 초기화 및 순간이동 연출
        if (playerTgt == null) return;

        var rb = playerTgt.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.velocity = Vector3.zero;        // 물체가 이동하는 힘 = 0
            rb.angularVelocity = Vector3.zero; // 회전속도 = 0 
        }

        playerTgt.DOKill();
        playerTgt.DOScale(Vector3.zero, 0.2f).OnComplete(() =>
        {
            playerTgt.position = mapOrigin;    // 저장해둔 초기위치로 이동 
            playerTgt.DOScale(Vector3.one, 0.4f).SetEase(Ease.OutBack);
        });
    }
}