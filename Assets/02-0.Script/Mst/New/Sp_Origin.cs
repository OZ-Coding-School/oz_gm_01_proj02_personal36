using Cysharp.Threading.Tasks;
using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;

// 감독 : 소환 로직 전담 (Spawn Origin)
public class Sp_Origin : MonoBehaviour
{
    // 그룹 소환 (Spawn Group)
    public void SpGroup(GameObject gPfb, GameObject mbPfb, Transform pt, int size)
    {
        if (pt == null || gPfb == null) return;

        // 1. 소환 지점의 Y값을 지면 높이(0)로 고정 (Position)
        Vector3 pos = new Vector3(pt.position.x + Random.Range(-0.5f, 0.5f), 0f, pt.position.z + Random.Range(-0.5f, 0.5f));

        // 2. 그룹 부모 생성 (Group Object)
        GameObject obj = Instantiate(gPfb, pos, Quaternion.identity);

        // 3. 구성원 생성 (Create Members)
        CreateMbs(obj.transform, mbPfb, size);

        // 4. 벽없는 방향 찾기 및 등장 연출 실행 (Direction)
        Vector3 dir = GetEscDir(pos);
        EntrySeq(obj, dir);
    }

    // 내부 멤버 생성 (Create Members)
    private void CreateMbs(Transform trm, GameObject pfb, int count)
    {
        for (int i = 0; i < count; i++)
        {
            GameObject mb = Instantiate(pfb, trm); // Member
            mb.transform.localPosition = Vector3.zero; // 등장 시엔 뭉쳐있음
        }
    }

    // 8방향으로 레이를 쏴서 가장 멀리 뚫려있는 방향 선택 (Get Escape Direction)
    private Vector3 GetEscDir(Vector3 pos)
    {
        Vector3 bestD = Vector3.forward; // Best Direction
        float maxD = 0; // Max Distance

        for (int i = 0; i < 8; i++)
        {
            float ang = i * 45f; // Angle
            Vector3 dir = Quaternion.Euler(0, ang, 0) * Vector3.forward;

            if (Physics.Raycast(pos + Vector3.up * 0.5f, dir, out RaycastHit hit, 10f))
            {
                if (hit.distance > maxD) { maxD = hit.distance; bestD = dir; }
            }
            else return dir;
        }
        return bestD;
    }

    // 돌진 연출 (Entry Sequence)
    private void EntrySeq(GameObject obj, Vector3 dir)
    {
        var brs = obj.GetComponentsInChildren<Brain>(); // Brains
        foreach (var b in brs) b.SetState(MstState.Run); // 돌진 시작 전 'Run' 상태로 변경

        // 1.2초 동안 탈출 방향으로 돌진 (DOTween)
        obj.transform.DOMove(obj.transform.position + dir * 4f, 1.2f)
            .SetEase(Ease.OutSine)
            .OnComplete(() => {
                if (obj != null) Scatter(brs); // 돌진이 끝나면 흩어짐
            });
    }

    // 부하들 흩어지게 하는 함수 (Scatter)
    private void Scatter(Brain[] brs)
    {
        foreach (var b in brs)
        {
            // 리더 체크 없이 모든 좀비가 자신의 위치로 이동 (Local Move)
            b.transform.DOLocalMove(b.myOffset, 0.8f).SetEase(Ease.OutBack);
            b.SetState(MstState.Walk1); // 흩어지면서 걷기 모드로 변경
        }
    }
}