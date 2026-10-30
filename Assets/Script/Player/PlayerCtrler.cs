using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UniRx;

public class PlayerCtrler : MonoBehaviour
{
    [SerializeField] PlayerContext playerContext;

    [SerializeField] PlayerInput playerInput;

    // 現在向いてる方向
    Vector3 _dir;


    public IReadOnlyReactiveProperty<bool> GadgedMode => gadgetMode;
    ReactiveProperty<bool> gadgetMode = new ReactiveProperty<bool>(false);

    void Initialize()
    {
        // 敵モブの攻撃通知を購読して、予告を表示させる
    }

    private void Update()
    {
        Vector3 inputDir = GetInput();

        playerContext.controlTarget.SetInputVector(inputDir);

        if(true)
        {
            // ターゲット敵探索、どこで処理しようね
            // 操作対象のmobContextのターゲットを上書きしようとする感じか、一旦
        }
    }

    void OnAction_A()
    {
        if(gadgetMode.Value == true)
        {
            playerContext.playerGadget.UseGadget();
        }
        else
        {
            playerContext.controlTarget.Action(0, GetInput());
        }
    }

    void OnAction_B()
    {
        playerContext.controlTarget.Action(1, GetInput());
    }

    void OnAction_X()
    {
        playerContext.controlTarget.Action(2, GetInput());
    }

    void OnAction_Y()
    {
        playerContext.controlTarget.Action(3, GetInput());
    }

    void OnAction_A_Release()
    {
        playerContext.controlTarget.Actioff(0, GetInput());
    }

    void OnAction_B_Release()
    {
        playerContext.controlTarget.Actioff(1, GetInput());
    }

    void OnAction_X_Release()
    {
        playerContext.controlTarget.Actioff(2, GetInput());
    }

    void OnAction_Y_Release()
    {
        playerContext.controlTarget.Actioff(3, GetInput());
    }

    void OnChangeMember()
    {
        playerContext.ChangeCtrlTarget();
    }

    void OnGadgetModeON()
    {
        gadgetMode.Value = true;
    }

    void OnGadgetModeOFF()
    {
        gadgetMode.Value = false;
    }

    void EnemyAtackDetect()
    {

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
