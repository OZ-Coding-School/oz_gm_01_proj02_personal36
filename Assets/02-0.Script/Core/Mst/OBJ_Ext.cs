using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;

public static class OBJ_ext
{
    // 수명: 시간 지나면 파괴
    public static void SetLife(this GameObject g, float l)  {  Object.Destroy(g, l);  }

    // 물리 발사: 리지드바디 속도 설정
    public static void SetShot(this Rigidbody r, Vector3 d, float s)
    {
        if (r != null) r.velocity = d * s;
    }

    // 트랜스폼 이동: 매 프레임 좌표 이동
    public static void SetMove(this Transform t, Vector3 d, float s)
    {
        t.position += d * s * Time.deltaTime;
    }

    // 피격: 타겟 체크 + 데미지 + 연출 + 파괴
    //public static void SetHit(this GameObject g, Collider o, int d, System.Action<PlayerCon> act = null)
    //{
    //    if (o.CompareTag("Player"))
    //    {
    //        if (o.TryGetComponent(out PlayerCon p))
    //        {
    //            p.TakeDmg(d);
    //            act?.Invoke(p); // 추가 동작(예: Die) 필요 시 실행
    //            g.transform.DOScale(Vector3.zero, 0.1f).OnComplete(() => Object.Destroy(g));
    //        }
    //    }
    //    if (o.CompareTag("Wall")) Object.Destroy(g);
    //}

    // 부채꼴 발사: 각도 계산 + 생성 + 데이터 전달
    public static void SetFan(this Transform p, GameObject pfb, Vector3 d, int c, float a, System.Action<GameObject, Vector3> act)
    {
        for (int i = 0; i < c; i++)
        {
            float offset = (c > 1) ? (a / (c - 1)) * i - (a / 2f) : 0;
            Vector3 finalD = Quaternion.Euler(0, offset, 0) * d;
            GameObject b = Object.Instantiate(pfb, p.position, Quaternion.identity);
            act?.Invoke(b, finalD);
        }
    }

    // [***] 외부 참조를 내부로 숨김 (MstMove는 이제 gm, path 등을 몰라도 됨)
    public static List<Vector2Int> GetPath(this Transform t, string tag)
    {
        var gm = Object.FindAnyObjectByType<GridM>();
        var pf = gm?.GetComponent<PathFinder>();
        var tgt = GameObject.FindWithTag(tag);

        if (gm == null || pf == null || tgt == null) return null;

        // 좌표 변환 및 경로 계산을 내부에서 처리
        Vector2Int start = t.position.ToGrid(gm.mapOrigin, gm.tileOffset);
        Vector2Int end = tgt.transform.position.ToGrid(gm.mapOrigin, gm.tileOffset);

        return pf.GetBFSPath(start, end, gm.gridData);
    }

    private static Vector2Int ToGrid(this Vector3 wp, Vector3 o, float f) =>
        new Vector2Int(Mathf.RoundToInt((wp.x - o.x) / f), Mathf.RoundToInt((wp.z - o.z) / f));

    // 월드 좌표 변환 및 이동 연출 (한 줄로 통합)
    public static Tween SetStep(this Transform t, Vector2Int nextGrid, float dur)
    {
        var gm = Object.FindAnyObjectByType<GridM>();
        if (gm == null) return null;

        float x = gm.mapOrigin.x + (nextGrid.x * gm.tileOffset);
        float z = gm.mapOrigin.z + (nextGrid.y * gm.tileOffset);
        Vector3 target = new Vector3(x, t.position.y, z);

        t.DOKill();
        t.DOLookAt(target, 0.2f).SetLink(t.gameObject);
        if (t.name.ToLower().Contains("bat")) // 비행 유닛 연출 포함
        {
            t.DOMoveY(t.position.y + 0.8f, dur / 2).SetEase(Ease.OutQuad).SetLoops(2, LoopType.Yoyo);
        }
        return t.DOMove(target, dur).SetEase(Ease.Linear).SetLink(t.gameObject);
    }
}