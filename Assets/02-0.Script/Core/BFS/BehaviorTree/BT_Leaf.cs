using System.Collections;
using System.Collections.Generic;

//실제로 행동을 수행하는 노드(특정 함수를 품고 있다가 실행해주는 대리자 역할)
public class BT_Leaf : BT_Node
{
    //매개변수는 없지만 반환 값은 BT_노드스테이터스 (이 노드가 실행할 메서드를 저장하는 변수)
    private System.Func<BT_NodeStatus> action;  

    public BT_Leaf(System.Func<BT_NodeStatus> action)   // 생성자 : 노드를 생성할때 외부에서 실행할 함수를 전달받아 저장
    {
        this.action = action;
    }
    public override BT_NodeStatus Evaluate()    //행동트리가 이 노드에 도달했을떄 호출됨 
    {
        return action();    //저장해두었던 메서드를 실행하고 그 결과 성공, 실패, 진행중을 그대로 반환하여 부모노드나 시퀀스에게 전달 
    }
}
