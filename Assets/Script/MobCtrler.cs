using Cysharp.Threading.Tasks;
using UnityEngine;

public class MobCtrler : MonoBehaviour
{
    // 仮でSF付けてる
    [SerializeField] protected MobContext context;

    [SerializeField] Transform body;

    [SerializeField] float moveForceMultiplier = 20;

    // 仮でインスペクタから技データを当てはめてるが、後々自身のキャラクターデータ上の技を参照するようにしたい
    [SerializeField] ActionBase action_A;
    [SerializeField] ActionBase action_B;
    [SerializeField] ActionBase action_X;

    // 現在キャラの向いてる方向
    Vector3 currentDir = Vector3.forward;

    // 再生中のアクションがあるかとは別
    bool actable = true;

    // 使用中のアクションを保持させる　これならキャンセルしやすそう
    // actableの代わりにこれがnullならとかで判定させんのもアリでは
    ActionBase currentAction;

    private void Start()
    {
        // AnimEventorのサブジェクトを購読して、currentActionのAction()を呼ぶ
    }

    protected virtual void Update()
    {
        context._characterController.Move(Vector3.down * 9.8f * Time.deltaTime);
    }

    public void Move(Vector3 targetDir)
    {
        // アクション中は移動しない
        if(! actable) return;
        if (currentAction != null) return;

        if (targetDir != Vector3.zero) currentDir = targetDir;

        context._characterController.Move(targetDir * context._status.MoveSpeed * Time.deltaTime);

        if (targetDir != Vector3.zero)
        {
            // ボディの回転
            Quaternion targetRotation = Quaternion.LookRotation(targetDir, Vector3.up);

            body.rotation = Quaternion.RotateTowards(
                body.rotation, //現在の角度
                targetRotation, // 目的の角度
                1000f * Time.deltaTime // 1フレあたりの最大回転角
            );
        }

        context._animator.SetFloat("Move", targetDir.magnitude);
    }

    public async UniTask MoveTask(Vector3 dir)
    {
        float sec = 0;

        while (sec < 0.1f)
        {
            context._characterController.Move(dir * 20 * Time.deltaTime);

            sec += Time.deltaTime;

            await UniTask.Yield(PlayerLoopTiming.Update);
        }
    }

    // 技実行関数
    // 引数stringなのは実装雑過ぎかも
    // 将来的には技データを引数にしたほうがええかも？
    public async UniTask Action(string X)
    {
        // 行動不能ならリターン
        if(! actable) return;

        // 既にアクション中の場合、
        if(currentAction != null)
        {
            if (currentAction.Released)
            {
                // そのアクションがリリース可能ならそれを即座にキャンセル
                currentAction.Cancel();
            }
            else
            {
                // リリース可能でないならリターン
                return;
            }
        }

        switch(X)
        {
            case "A":
                currentAction = Instantiate(action_A);
                break;

            case "B":
                currentAction = Instantiate(action_B);
                break;

            case "X":
                currentAction = Instantiate(action_X);
                break;

            default:
                currentAction = Instantiate(action_A);
                break;
        }

        // アクションを待機
        // Exceute関数をUniTask型からVoid型にしたので、他の方法で待機する必要がある
        currentAction.Execute(context, currentDir);

        // 1フレーム待機
        await UniTask.Yield();

        // 再生中のアニメーションの時間を取得
        float animationTime = context._animator.GetCurrentAnimatorStateInfo(0).length;
        // その時間分待機
        await UniTask.Delay((int)(animationTime * 1000));

        // アクション終了後、currentActionを空に
        currentAction = null;

        Debug.Log("Fin");
    }

    // アニメーションイベントの購読で呼ばれる関数
    void XXX()
    {
        if (currentAction == null) return;

        // targetDirの扱いどうにかしないと絶対バグる
        currentAction.Action(context, currentDir);
    }

    public async UniTaskVoid KnockBack()
    {
        if(! actable) return;

        actable = false;

        // 現在再生中のアクションを中断（キャンセル）
        // 中断させんならアニメーションイベント仕込む方がええか？
        // んでもそれだと同じモーションで違う技とかの場合色々めんどくさくない？　技の威力とかどこに持たせて置いておくみたいな
        if(currentAction != null) currentAction.Cancel();

        // ノックバックアニメーションの再生
        context._animator.Play("KnockBack");

        // アニメーション中は無敵（後でもいいかも）

        await UniTask.Delay(1000);

        actable = true;
    }
}
