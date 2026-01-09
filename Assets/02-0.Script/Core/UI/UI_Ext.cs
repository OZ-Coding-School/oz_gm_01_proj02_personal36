using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
//using UnityEngine.UIElements;
using TMPro;

public static class UI_Ext
{
    // 버튼 클릭 연출 + 기능 연결 
    public static void SetBtn(this Button btn, System.Action action)
    {
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() => {
            // 살짝 눌리는 연출 (짧게 0.1초)
            btn.transform.DOPunchScale(Vector3.one * -0.1f, 0.2f).SetUpdate(true)
                .OnComplete(() => action?.Invoke());

        });
    }
    // 바: 이미지(Image) 수치 계산 및 Fill 연출
    public static void SetBar(this Image i , float c , float m )
    {
        if (i == null) return;
        i.DOKill();
        float r /* Ratio */ = m > 0 ? c / m : 0;
        i.DOFillAmount(r, 0.3f).SetEase(Ease.OutQuad).SetUpdate(true);
    }


    // 게이지바 업데이트 연출 (HP, EXP 공통)
    public static void UpBar(this Image img, float cur, float max, float dur = 0.3f)
    {
        img.DOKill();
        img.DOFillAmount(cur / max, dur).SetEase(Ease.OutQuad).SetUpdate(true);
    }

    //  팝업 뿅 나타나는 연출
    public static void UpPop(this RectTransform rect, float dur = 0.5f)
    {
        rect.localScale = Vector3.zero;
        rect.DOScale(1f, dur).SetEase(Ease.OutBack).SetUpdate(true);
    }

    //  텍스트 펀치 연출 (데미지, 화살수 등)
    public static void UpPunch(this Transform tr, float pwr = 0.1f)
    {
        tr.DOKill();
        tr.localScale = Vector3.one;
        tr.DOPunchScale(Vector3.one * pwr, 0.2f).SetUpdate(true);
    }

}

//궁수의전설에서 쓰던 스킬창 함수가 이런식으로 사용 하면 됨 이제
//public void SkWindow(SkillData.Skill[] randomSks) 
//{
//    skAllPanel.SetActive(true);
//    Time.timeScale = 0;

//    // 팝업 연출 한 줄로 끝
//    skPanel.GetComponent<RectTransform>().UpPop();

//    int limit = Mathf.Min(skillCards.Length, randomSks.Length);
//    for (int i = 0; i < limit; i++)
//    {
//        var card = skillCards[i];
//        var sk = randomSks[i];

//        card.skName.text = sk.name;
//        card.skInfo.text = sk.info;
//        if (card.img != null) card.img.sprite = sk.icon;

//        // [핵심] 버튼 세팅 + 연출 + 리스너가 딱 한 줄!
//        card.skButton.SetBtn(() => OnClickSk(sk));
//    }
//}
//public void UpdateHP(int cur, int max)
//{
//    // 게이지 연출 한 줄로 끝
//    hpBar.UpBar(cur, max);
//}

//public void ShowOverUI()
//{
//    overCanvas.DOFade(1f, 0.5f).SetUpdate(true);

//    // 버튼 연출 + 씬 로드 기능 연결
//    restartBtn.GetComponent<Button>().SetBtn(() => {
//        DOTween.KillAll();
//        Time.timeScale = 1f;
//        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
//    });
//}