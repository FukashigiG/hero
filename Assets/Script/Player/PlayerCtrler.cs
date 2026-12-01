using UnityEngine;
using UnityEngine.InputSystem;
using UniRx;

public class PlayerCtrler : MonoBehaviour
{
    [SerializeField] PlayerContext playerContext;

    [SerializeField] PlayerInput playerInput;

    // 毎フレーム actions["Move"] を引かないようにキャッシュする
    InputAction moveAction;

    /// <summary>
    /// 人間の操作をコマンドにしたもの。PlayerContext が操作キャラに渡す
    /// </summary>
    public IMobCommandSource CommandSource => commandBuffer;
    // 入力をキャラへ直接渡さず一度コマンドにするのは、AI の入力と同じ形で扱う（ログで比べる）ため
    PlayerCommandBuffer commandBuffer;


    public IReadOnlyReactiveProperty<bool> GadgedMode => gadgetMode;
    ReactiveProperty<bool> gadgetMode = new ReactiveProperty<bool>(false);

    private void Awake()
    {
        moveAction = playerInput.actions["Move"];

        commandBuffer = new PlayerCommandBuffer(GetInput);
    }

    void Initialize()
    {
        // 敵モブの攻撃通知を購読して、予告を表示させる
    }

    // 移動入力は PlayerCommandBuffer が読まれるたびに GetInput で取りに行くため、ここで毎フレーム渡す必要はなくなった
    // TODO（既存のメモ）: ターゲット敵探索、どこで処理しようね
    //   操作対象のmobContextのターゲットを上書きしようとする感じか、一旦

    void OnAction_A()
    {
        if(gadgetMode.Value == true)
        {
            playerContext.playerGadget.UseGadget();
        }
        else
        {
            commandBuffer.Press(0);
        }
    }

    void OnAction_B()
    {
        commandBuffer.Press(1);
    }

    void OnAction_X()
    {
        commandBuffer.Press(2);
    }

    void OnAction_Y()
    {
        commandBuffer.Press(3);
    }

    void OnAction_A_Release()
    {
        commandBuffer.Release(0);
    }

    void OnAction_B_Release()
    {
        commandBuffer.Release(1);
    }

    void OnAction_X_Release()
    {
        commandBuffer.Release(2);
    }

    void OnAction_Y_Release()
    {
        commandBuffer.Release(3);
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

        Vector2 inputVec = moveAction.ReadValue<Vector2>();

        // 最終的な入力を取得
        Vector3 targetDir = (cameraForward * inputVec.y + cameraRight * inputVec.x).normalized;

        return targetDir;
    }
}
