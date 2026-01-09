using UnityEngine;
using System.Collections.Generic;
using DG.Tweening;

public class MstSp : MonoBehaviour
{
    private GridM gridM;

    [Header("몬스터 설정")]
    [SerializeField, Tooltip("몬스터 프리팹 리스트")] GameObject[] mstPfb;

    public void Init(GridM m)
    {
        gridM = m;
    }

    // [핵심] 라운드 매니저의 요청을 받아 몬스터를 웨이브 형식으로 소환
    public void SpMstWave(List<Vector2Int> roadPos, int count)
    {
        // 1. 소환할 수 있는 길(0) 좌표 리스트를 무작위로 섞음 (중복 소환 방지)
        List<Vector2Int> shuffleList = new List<Vector2Int>(roadPos);
        for (int i = 0; i < shuffleList.Count; i++)
        {
            int rnd = Random.Range(i, shuffleList.Count);
            Vector2Int temp = shuffleList[i];
            shuffleList[i] = shuffleList[rnd];
            shuffleList[rnd] = temp;
        }

        // 2. 섞인 리스트에서 정해진 숫자만큼 몬스터 생성
        int spawnCount = Mathf.Min(count, shuffleList.Count);
        for (int i = 0; i < spawnCount; i++)
        {
            Vector2Int pos = shuffleList[i];
            SpMstOne(pos);
        }
    }

    private void SpMstOne(Vector2Int gridPos)
    {
        if (mstPfb.Length == 0) return;

        // 소환 위치 계산 (Y축 20에서 떨어지는 연출을 위해 높게 설정)
        float posX = gridM.mapOrigin.x + (gridPos.x * gridM.tileOffset);
        float posZ = gridM.mapOrigin.z + (gridPos.y * gridM.tileOffset);
        Vector3 spawnPos = new Vector3(posX, 20f, posZ);
        Vector3 landPos = new Vector3(posX, 0f, posZ);

        // 랜덤 몬스터 선택 후 생성
        GameObject pfb = mstPfb[Random.Range(0, mstPfb.Length)];
        GameObject mst = Instantiate(pfb, spawnPos, Quaternion.identity);

        // [사용자 주석 스타일] 몬스터가 하늘에서 바닥으로 뚝 떨어지는 연출
        mst.transform.DOMove(landPos, 0.5f)
            .SetEase(Ease.InQuad) // 중력 가속도 느낌
            .SetLink(mst);
    }
}