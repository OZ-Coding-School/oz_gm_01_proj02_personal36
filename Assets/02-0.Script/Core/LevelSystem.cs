using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

using DG.Tweening;
using System;

public class LevelSystem : MonoBehaviour
{
    // 실제 수치가 저장된 데이터 박스 (인스펙터에서 .asset 파일 드래그)
    [SerializeField] private StatData_Sc _data;

    // 외부(UI 등)에서 이 이벤트를 구독해서 화면을 갱신함
    // 매개변수: (현재 레벨, 현재 경험치, 총 경험치)
    public Action<int, int, int> OnExpChanged;
    public Action OnLevelUp; // 레벨업 연출용 신호

    private void Start()
    {
        if (_data != null)
        {
            //_data.UpdateTotalStats();  // 시작 시 총합 스탯 계산
        }
    }

    // 경험치를 추가하는 핵심 함수 (코인 등에서 호출)
    public void AddExp(int amount)
    {
        if (_data == null) return;

        _data.curExp += amount;

        // 획득 피드백 (플레이어가 살짝 커졌다 작아짐)
        transform.DOKill();
        transform.DOScale(1.2f, 0.15f)
            .SetLoops(2, LoopType.Yoyo)
            .SetLink(gameObject);

        // 경험치 체크 및 연속 레벨업 처리
        while (_data.curExp >= _data.maxExp)
        {
            LevelUp();
        }

        // UI에 알림: "값 변했으니까 알아서 그려라!"
        OnExpChanged?.Invoke(_data.level, _data.curExp, _data.maxExp);
    }

    private void LevelUp()
    {
        _data.level++;
        _data.curExp -= _data.maxExp;

        // 레벨업 시 최대 경험치 공식 (1.2배 + 10)
        _data.maxExp = (int)((_data.maxExp * 1.2f) + 10);

        // 레벨업 연출 (한 바퀴 회전)
        transform.DORotate(new Vector3(0, 360, 0), 0.6f, RotateMode.LocalAxisAdd)
            .SetEase(Ease.OutBack)
            .SetLink(gameObject);

        // "레벨업 했으니 스킬창 띄워라"라는 신호 발생
        OnLevelUp?.Invoke();
    }
}