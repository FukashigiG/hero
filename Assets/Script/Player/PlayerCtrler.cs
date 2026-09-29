using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCtrler : MonoBehaviour
{
    [SerializeField] PlayerContext playerContext;

    [SerializeField] PlayerInput playerInput;

    // 現在向いてる方向
    Vector3 _dir;

    [SerializeField] ActionBase action_A;
    [SerializeField] ActionBase action_B;
    [SerializeField] ActionBase action_X;
    ActionBase action_Y;

    private void Update()
    {
        Vector3 inputDir = GetInput();

        playerContext.controlTarget.SetInputVector(inputDir);
    }

    void OnAction_A()
    {
        playerContext.controlTarget.Action("A", GetInput());
    }

    void OnAction_B()
    {
        playerContext.controlTarget.Action("B", GetInput());
    }

    void OnAction_X()
    {
        playerContext.controlTarget.Action("X", GetInput());
    }

    void OnAction_Y()
    {
        playerContext.controlTarget.Action("Y", GetInput());
    }

    void OnChangeMember()
    {
        playerContext.ChangeCtrlTarget();
    }

    Vector3 GetInput()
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

        return targetDir;
    }
}
