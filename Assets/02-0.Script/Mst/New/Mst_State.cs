using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum MstState { Idle, Walk1, Walk2, Run, Atk, Die }

[Serializable]
public class StateModule
{
    public MstState stateType;
    public UnityEngine.U2D.SpriteAtlas stateAt; // 이 상태에서 사용할 아틀라스 
    //public float moveSpdM = 1f;           // 상태별 속도 배율 Multiplier
}
