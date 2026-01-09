using UnityEngine;
using System.Collections.Generic;
public class PathFinder : MonoBehaviour //그리드 시스템에서 목적지까지 찾기 위한 두가지 대표 알고리즘 1.DFS(깊이 우선 탐색), 2.BFS(너비 우선 탐색)
                                        // 간단한 길찾기는 에이스타? 휴리스틱
{

    GridM gridManager;    //맵데이터 있는곳
    public Vector2Int start = new Vector2Int(0, 0); //시작 좌표
    public Vector2Int end = new Vector2Int(9, 9);   //목표 좌표

    private void Awake()
    {
        gridManager =  GetComponent<GridM>();
    }
    #region DFS
    //-  start에서 end까지의 경로를 반환
    public List<Vector2Int> GetDFSPath()
    {
        HashSet<Vector2Int> visited =  new HashSet<Vector2Int>();   //중복 방문을 방지 하기 위한 집합(HashSet = 방문 기록용) 생성
        
        return DFS(start, end, visited);    //start위치에서 DFS(실제 탐색을 수행하는 재귀 함수)를 시작해서 end까지의 경로를 찾아서 결과(경로 리스트)를 반환
    }
    //DFS
    List<Vector2Int> DFS(Vector2Int current, Vector2Int end, HashSet<Vector2Int>visited)
    {
        //current가 맵 밖, 벽이거나 이미 방문한 칸이면 널 반환(탐색 종료) <유효성 검사>
        if(!IsValid(current)|| visited.Contains(current))
        {
            return null;
        }
        
        visited.Add(current);   //현재 좌표을 방문했다고 방문목록에 추가

        
        if (current==end)   //목적지 도착 확인 
        {
            return new List<Vector2Int> { current };    //현재 좌표만 들어있는 새로운 리스트를 생성 후 반환 (역추적의 시작???)
        }

        //탐색할 방향 정의 (아래, 위, 좌, 우)
        Vector2Int[] dirs = { Vector2Int.down, Vector2Int.up, Vector2Int.left, Vector2Int.right };
        //각 방향으로 한칸씩 이동하면서 재귀호출??

        foreach (var dir in dirs)   //인접한 칸 선택
        {
            var next = current + dir;   //다음 이동할 칸(좌표) 위치 계산
            
            var path = DFS(next, end, visited); //next에서 end까지 DPS 경로를 재귀(자기자신을 다시 호출)적으로 탐색
            if (path!=null)     // 목적지를 찾아 경로가 존재한다면
            {
                path.Insert(0, current);    //현재 좌표를 경로 맨 앞에 삽입

                return path;    //완성된 경로를 반환 
            }
        }
        return null;    //모든 방향에서 목적지를 찾지 못했다면 널 반환 
    }
   
    bool IsValid(Vector2Int pos)     //해당 좌표가 이동 가능한 칸인지 검사
    {
        var grid = gridManager.gridData;    //그리드 매니저에서 2차원 배열 형태의 맵 데이터를 가져온다.
        int width = grid.GetLength(0);      //배열의 가로 크기
        int height = grid.GetLength(1);     //배열의 세로 크기 

        return pos.x >= 0 &&    //맵 범위안인지 확인, 해당칸이 길(0)인지 확인, 벽이면 false
               pos.x < width &&
               pos.y >= 0 &&
               pos.y < height &&
               grid[pos.y, pos.x] == 0;
    }
    bool IsValid(Vector2Int pos, int[,] testGrid)     //(오버로딩 가두리 예방전용 격자검사)
    {
        int width = testGrid.GetLength(1);      //x축
        int height = testGrid.GetLength(0);     //y축

        return pos.x >= 0 &&    //맵 범위안인지 확인, 해당칸이 길(0)인지 확인, 벽이면 false
               pos.x < width &&
               pos.y >= 0 &&
               pos.y < height &&
               testGrid[pos.y, pos.x] == 0;
    }
    #endregion
    #region BFS 
    public List<Vector2Int> GetBFSPath()
    {
        var visited = new HashSet<Vector2Int>();     //이미 방문한 칸을 기록
        var cameFrom = new Dictionary<Vector2Int, Vector2Int>();    //key:다음칸, Value:이전칸 (경로 역추적을 위해 어디서 왔는지 기록)
        var queue = new Queue<Vector2Int>();    //BFS에서 사용할 큐(먼저 찾은 칸을 먼저 처리하기 위한 대기열)

        queue.Enqueue(start);    //시작 지점을 큐(대기열)에 넣고 
        visited.Add(start);     //방문 처리 

        Vector2Int[] dirs = { Vector2Int.down, Vector2Int.up, Vector2Int.left, Vector2Int.right };

        while (queue.Count>0)   //큐(대기열)에서 확인할 칸이 없을 때까지 반복 
        {
            var current = queue.Dequeue();  //큐에서 가장 먼저 들어온(맨 앞) 칸을 꺼냄

            if (current==end)   //목표 위치에 도달했다면 탐색 성공
            {
                return ReconstructPath(cameFrom, end);  //cameFrom(기록된 장부)을 이용해 경로를 역추적해서 반환
            }
            
            foreach (var dir in dirs)   //아직 목표가 아니라면 이웃 네칸을 확인 (사방 탐색)
            {
                var next = current + dir;

                //맵 밖이거나 이미 방문했던 칸이면 무시(건너뜀)
                if (!IsValid(next)|| visited.Contains(next)) { continue; }

                
                queue.Enqueue(next);    //다음 방문 예정으로 큐에 넣고
                visited.Add(next);  //방문 예정이므로 방문 처리
                
                cameFrom[next] = current;   //next 칸에 오기 직전 칸은 current라고 기록
            }
        }
        
        return null;    //큐가 빌때까지 end를 찾지 못했다면 경로가 없음.


    }
    public List<Vector2Int> GetBFSPath(Vector2Int start, Vector2Int end, int[,] testGrid)   //가두리 방지용 (외부 데이터를 사용할 수 있는 버전) 
    {
        var visited = new HashSet<Vector2Int>();     //이미 방문한 칸을 기록
        var cameFrom = new Dictionary<Vector2Int, Vector2Int>();    //key:다음칸, Value:이전칸 (경로 역추적을 위해 어디서 왔는지 기록)
        var queue = new Queue<Vector2Int>();    //BFS에서 사용할 큐(먼저 찾은 칸을 먼저 처리하기 위한 대기열)

        queue.Enqueue(start);    //시작 지점을 큐(대기열)에 넣고 
        visited.Add(start);     //방문 처리 

        Vector2Int[] dirs = { Vector2Int.down, Vector2Int.up, Vector2Int.left, Vector2Int.right };

        while (queue.Count > 0)   //큐(대기열)에서 확인할 칸이 없을 때까지 반복 
        {
            var current = queue.Dequeue();  //큐에서 가장 먼저 들어온(맨 앞) 칸을 꺼냄

            if (current==end)   //목표 위치에 도달했다면 탐색 성공
            {
                return ReconstructPath(cameFrom, end);  //cameFrom(기록된 장부)을 이용해 경로를 역추적해서 반환
            }
            
            foreach (var dir in dirs)   //아직 목표가 아니라면 이웃 네칸을 확인 (사방 탐색)
            {
                var next = current + dir;

                //맵 밖이거나 이미 방문했던 칸이면 무시(건너뜀)
                if (!IsValid(next, testGrid) ||  visited.Contains(next)) { continue; }

                
                queue.Enqueue(next);    //다음 방문 예정으로 큐에 넣고
                visited.Add(next);  //방문 예정이므로 방문 처리
                
                cameFrom[next] = current;   //next 칸에 오기 직전 칸은 current라고 기록
            }
        }
        
        return null;    //큐가 빌때까지 end를 찾지 못했다면 경로가 없음.


    }
    //경로를 재구성 하는 보조메서드
    //cameFrom정보와 end위치를 가지고
    //start -> end로 이어지는 실제 경로 리스트를 만든다.
    List<Vector2Int> ReconstructPath(Dictionary<Vector2Int, Vector2Int> cameFrom, Vector2Int end)
    {
        //최종 경로를 담을 리스트
        List<Vector2Int> path = new List<Vector2Int>();

        var current = end;  //end에서 시작해서 역으로 거꾸로 start까지 올라감

        while (cameFrom.ContainsKey(current))   //cameFrom(장부)에 이전 기록이 있는 동안(시작점에 도달할때까지) 반복
        {
            path.Add(current);  //현재 위치를 경로에 추가
            
            current = cameFrom[current];    //한 단계 이전 칸로 이동
        }
        
        path.Add(current);  //마지막으로 시작위치 경로에 포함

        path.Reverse(); //목적지 -> 시작점 순서를 시작점 -> 목적지로 뒤집기

        return path;
    }
    #endregion
    void Update()
    {
        
    }
}
