using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using DG.Tweening;

public class Mover : MonoBehaviour
{

    [SerializeField, Tooltip("스탯 데이터")] StatData_Sc data;
    private Tween moveTw, rotateTw;
    Rigidbody _rb;
    Anim _anim;

    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _anim = GetComponent<Anim>();
    }
    // 입력 값과 이동 속도를 받아 플레이어를 이동 (0.05초 부드러운 움직임 보간)
    public void Move()
    {
        // 공격 중 이동 방지 안전장치
        if (_anim.curState == Anim.State.Atk || _anim.curState == Anim.State.Charge)
        {
            Stop();
            return;
        }

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        bool isRun = Input.GetKey(KeyCode.LeftShift);   //왼쪽 시프트키-> 달리기on

        Vector3 dir = new Vector3(h, 0, v).normalized;  //이동방향 
        float moveAmount = dir.magnitude; // 0 또는 1

        _anim.SetMove(moveAmount, isRun);   //0이면 idle 상태로 돌아감 

        if (dir.magnitude > 0.1f)   //입력이 있다면 
        {
            float moveSpd = isRun ? data.moveSpd * data.runM : data.moveSpd; //달리면 무브스피드*달리기배율

            LookAt(dir); // 바라보는 트윈시간 기본 0.2초 

            // 애니메이션 연동 (움직임 값과 달리기 여부 전달)
            if (_anim != null) { _anim.SetMove(moveAmount, isRun); }
                  
            Vector3 tgtPos = transform.position + dir * moveSpd * Time.deltaTime;

            moveTw?.Kill(); // 멈춘 트윈이 있다면 확실히 Kill
            moveTw = transform.DOMove(tgtPos, 0.05f)
                .SetEase(Ease.Linear);


            //return isRun;
        }
        else 
        {
            if (_anim != null) { _anim.SetMove(0, false); } //입력이 없을때 0을 전달해 Idl
            Stop();     //리지드바디와 두트윈 모두 정지 
            //return false;
        }
    }

    public void LookAt(Vector3 dir, float rotTime = 0.2f) // 적 또는 이동 방향 바라보기 로직
    {
        if (dir == Vector3.zero) return;
        dir.y = 0; // 수직값 제거

        rotateTw?.Kill();
        rotateTw = transform.DORotateQuaternion(Quaternion.LookRotation(dir), rotTime)
                            .SetEase(Ease.Linear);
    }

    public void Stop()
    {
        moveTw?.Kill();

        if (_rb != null)
        {
            _rb.velocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }
    }

}
