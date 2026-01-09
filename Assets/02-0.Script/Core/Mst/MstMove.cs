using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MstMove : MonoBehaviour
{
    [SerializeField] float movSec = 0.5f;
    [SerializeField] int contMove = 1;

    List<Vector2Int> path;
    bool isMov = false;

    void Start()
    {
        InvokeRepeating(nameof(UpdatePath), 0, 1f);
    }

    void UpdatePath()
    {
        if (isMov) return;

        // *** [모듈화] "플레이어"로 가는 경로를 가져와라 (연관성 제거)
        path = transform.GetPath("Player");

        if (path != null && path.Count > 1) StartCoroutine(FollowPath());
    }

    IEnumerator FollowPath()
    {
        isMov = true;
        int soFar = 0;

        while (path != null && path.Count > 1 && soFar < contMove)
        {
            if (this == null) yield break;

            // *** [모듈화] 다음 칸으로 이동해라 (계산은 내부에서 수행)
            yield return transform.SetStep(path[1], movSec).WaitForCompletion();

            path.RemoveAt(0);
            soFar++;
        }

        isMov = false;
    }
}