using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GridGen : MonoBehaviour
{
    private GridM gridM; // [참고] GridManager 이름도 프로젝트에 맞춰 확인 필요
    private PathFinder pf;

    [Header("장애물 설정")]
    [SerializeField, Tooltip("장애물 소환확률"), Range(0, 100)] int obsChance;
    [SerializeField] GameObject wallPfb;    //벽 프리팹

    // 생성된 벽들을 관리할 리스트 (나중에 리셋할 때 필요)
    private List<GameObject> spWalls = new List<GameObject>();

    public void Init(GridM m)
    {
        gridM = m;
        pf = GetComponent<PathFinder>();
    }


    // [핵심] 반복문을 돌며 타일을 하나씩 생성하도록 명령하는 함수
    public void CreateGrid(int rows, int cols)
    {
        for (int z = 0; z < rows; z++)
        {
            for (int x = 0; x < cols; x++)
            {
                // [변경] 빠졌던 SpTile 함수를 여기서 호출
                SpTile(x, z);
            }
        }
    }

    // [핵심] 실제 바닥 타일 프리팹을 씬에 소환 (Sp 스타일)
    public void SpTile(int x, int z)
    {
        // 타일 좌표 계산 (오프셋 5f 적용)
        Vector3 pos = new Vector3(gridM.mapOrigin.x + (x * gridM.tileOffset), 0, gridM.mapOrigin.z + (z * gridM.tileOffset));
        Instantiate(gridM.tilePfb, pos, Quaternion.identity, transform);
    }

    // [핵심] 맵 데이터에 따라 벽을 랜덤하게 배치 (경로 막힘 체크 포함)
    public void GenWalls(Vector2Int pGridPos, Vector2Int goalPos)
    {
        ClearWalls();

        for (int z = 1; z < gridM.rows - 1; z++)
        {
            for (int x = 1; x < gridM.cols - 1; x++)
            {
                bool isPlayerZone = (Mathf.Abs(x - pGridPos.x) <= 1 && Mathf.Abs(z - pGridPos.y) <= 1);

                if (!isPlayerZone && Random.value < (obsChance / 100f))
                {
                    gridM.gridData[z, x] = 1;

                    if (pf.GetBFSPath(pGridPos, goalPos, gridM.gridData) == null)
                    {
                        gridM.gridData[z, x] = 0;
                    }
                    else
                    {
                        // [***] 실제 벽 생성 함수 호출
                        SpWallObj(x, z);
                    }
                }
            }
        }
    }

    // [핵심] 맵 데이터에 따라 벽 랜덤 배치 (SpWalls)
    public void SpWallObj(int x, int z)
    {
        Vector3 pos = new Vector3(gridM.mapOrigin.x + (x * gridM.tileOffset), 0, gridM.mapOrigin.z + (z * gridM.tileOffset));
        GameObject wall = Instantiate(wallPfb, pos, Quaternion.identity, transform);
        spWalls.Add(wall);
    }

    public void ClearWalls()
    {
        foreach (var wall in spWalls) { if (wall != null) Destroy(wall); }
        spWalls.Clear();
    }
}