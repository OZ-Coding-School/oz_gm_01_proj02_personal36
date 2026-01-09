using UnityEngine;
using DG.Tweening;

using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;

public abstract class UI_Base : MonoBehaviour
{
    //  모든 UI 요소를 타입별로 담아둘 딕셔너리
    private Dictionary<System.Type, Dictionary<string, Object>> _map = new Dictionary<System.Type, Dictionary<string, Object>>();

    //  자식 오브젝트에서 특정 타입의 UI를 찾아 바인딩 (Init 시 1회 호출)
    protected void Bind<T>() where T : Object
    {
        if (!_map.ContainsKey(typeof(T))) _map.Add(typeof(T), new Dictionary<string, Object>());

        T[] objs = GetComponentsInChildren<T>(true);
        foreach (T obj in objs)
        {
            if (!_map[typeof(T)].ContainsKey(obj.name))
                _map[typeof(T)].Add(obj.name, obj);
        }
    }

    // 이름만으로 UI 컴포넌트 가져오기
    protected T Get<T>(string n /*Name*/) where T : Object
    {
        if (_map.TryGetValue(typeof(T), out var dict) && dict.TryGetValue(n, out var obj))
            return obj as T;
        return null;
    }

    // 단축 호출 메서드들
    protected void SetBar(string n, float c, float m)
    {
        var img = Get<Image>(n);
        if (img != null) { UI_Ext.SetBar(img, c, m); }
    }


    protected void SetBtn(string n, System.Action a)
    {
        var btn = Get<Button>(n);
        if (btn != null) UI_Ext.SetBtn(btn, a);
    }
    protected void SetTxt(string n, string s) => Get<TextMeshProUGUI>(n).text = s;

}

/* 사용예시
        Bind<Button>();
        Bind<Image>();

        // 이제 이름과 매개변수만으로 동작합니다.
        SetBar("HpBar", 50, 100);
        SetBtn("ResetBtn", () => Debug.Log("Reset")); 


  
 */