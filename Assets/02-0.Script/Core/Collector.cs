using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Collector : MonoBehaviour  //회수할 오브젝트는 이 콜렉터 클래스를 상속받으면 됨 
{
    [SerializeField, Tooltip("아이템 회수 반경")] float reRad = 2f;
    [SerializeField, Tooltip("회수시 그룹 반경")] float groupRad = 1f;

    // 중복 회수 방지를 위한 해시집합 (같은 요소를 두번 저장하지 않음)
    HashSet<ICollectible> reItems = new HashSet<ICollectible>();

    // 회수 성공 시 외부(Inven 등)로 알려줄 이벤트
    public System.Action<int> OnItemCollected;

    // 특정 태그를 가진 아이템들을 주변에서 찾아 회수
    public void TryCollect(string targetTag)
    {
        Collider[] coll = Physics.OverlapSphere(transform.position, reRad); // 주변의 모든 콜라이더 서치

        int totalCount = 0;
        reItems.Clear(); // 시도 할때마다 회수 목록을 초기화

        foreach (Collider c in coll)
        {
            if (c.CompareTag(targetTag))
            {
                // 인터페이스를 사용하여 Arrow뿐만 아니라 다양한 아이템 대응 가능
                ICollectible item = c.GetComponent<ICollectible>();

                if (item != null && !reItems.Contains(item))
                {
                    totalCount += GroupRe(c.transform.position, targetTag);
                }
            }
        }

        if (totalCount > 0)
        {
            OnItemCollected?.Invoke(totalCount); // 회수된 총 갯수 알림
        }
    }

    
    int GroupRe(Vector3 cenPos, string targetTag)   // 특정 위치 주변의 그룹 아이템을 한꺼번에 회수
    {
        int count = 0;
        Collider[] nColl = Physics.OverlapSphere(cenPos, groupRad); // 중심위치 주변의 콜라이더 재검사

        foreach (Collider c in nColl)
        {
            if (c.CompareTag(targetTag))
            {
                ICollectible item = c.GetComponent<ICollectible>();

                if (item != null && !reItems.Contains(item))
                {
                    count++;
                    reItems.Add(item); // 회수된 목록에 추가
                    item.Collect(); // 아이템 자체의 회수 로직(파괴 등) 실행
                }
            }
        }
        return count; // 회수된 숫자 반환
    }
}


public interface ICollectible   // 상속을 받은 스크립트가 붙은 오브젝트는 수집대상 
                                // interface = 규칙.
{
    void Collect(); //먹었을때 실행될 처리 
}