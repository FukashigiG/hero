using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCtrler : MonoBehaviour
{
    [SerializeField] PlayerContext playerContext;

    // 仮でSF付けてる
    public PlayerCharaCtrler controlTarget;
    int targetID = 0;

    [SerializeField] PlayerInput playerInput;

    // 現在向いてる方向
    Vector3 _dir;

    [SerializeField] ActionBase action_A;
    [SerializeField] ActionBase action_B;
    [SerializeField] ActionBase action_X;
    ActionBase action_Y;

    private void FixedUpdate()
    {
        Vector3 cameraForward = Camera.main.transform.forward;
        Vector3 cameraRight = Camera.main.transform.right;

        // 2. Y軸の傾きを無視して、XZ平面（水平）のベクトルにする
        cameraForward.y = 0f;
        cameraRight.y = 0f;

        // ベクトルの長さを1に再調整
        cameraForward.Normalize();
        cameraRight.Normalize();

        Vector2 inputVec = playerInput.actions["Move"].ReadValue<Vector2>();

        // 最終的な入力を取得
        Vector3 targetDir = (cameraForward * inputVec.y + cameraRight * inputVec.x).normalized;

        // ここをCharaconへの代入に？
        controlTarget.targetDir = targetDir;
    }

    void OnAction_A()
    {
        controlTarget.Action("A").Forget();
    }

    void OnAction_B()
    {
        controlTarget.Action("B").Forget();
    }

    void OnAction_X()
    {
        controlTarget.Action("X").Forget();
    }

    void OnAction_Y()
    {
        Debug.Log("Y");
    }

    void OnChangeMember()
    {
        controlTarget.controledByPlayer = false;

        if(controlTarget == playerContext.partyMember[playerContext.partyMember.Length - 1])
        {
            targetID = 0;
        }
        else
        {
            targetID++;
        }

        controlTarget = playerContext.partyMember[targetID];

        controlTarget.controledByPlayer = true;
    }
}
