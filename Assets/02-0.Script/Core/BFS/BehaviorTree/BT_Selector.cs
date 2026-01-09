using System.Collections.Generic;
using UnityEngine;

//자식노드들을 위에서부터 차례대로 실행해보면서 할수 있는 행동을 고르는 역할

//원리
//1.첫번째 자식부터 Evaluate()실행
//2.만약 자식 중 하나라도 Success->즉시 Success반환
//3.만약 자식이 Running->아직 행동중이므로 Running을 반환
//4.모든 자식이 Failure일때만 ->Selector전체도 Failure를 반환
public class BT_Selector : BT_Node      //OR(하나라도 성공하면 됨) , 우선순위 판단( 공격, 추격, 대기 중 공격이 가능하면 공격만 하고 끝남)
{
    private List<BT_Node> children;

    public BT_Selector(List<BT_Node>children)
    {
        this.children = children;
    }
    public override BT_NodeStatus Evaluate()
    {
        foreach (var node in children)
        {
            var status = node.Evaluate();

            if(status==BT_NodeStatus.Success)   //하나라도 성공하면
            {
                return BT_NodeStatus.Success;   //즉시 성공 보고 후 종료 
            }
            else if(status==BT_NodeStatus.Running)
            {
                return BT_NodeStatus.Running;
            }
        }
        return BT_NodeStatus.Failure;
    }
}
