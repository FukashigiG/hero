using Cysharp.Threading.Tasks;
using UnityEngine;
using UniRx;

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

    // 移動方向の入力ベクトル
    Vector3 inputVec;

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

        context._animEventer.onAction.Subscribe(x =>ActAction()).AddTo(this);
        context._animEventer.onRelease.Subscribe(x =>ActRelease()).AddTo(this);
    }

    protected virtual void Update()
    {
        context._characterController.Move(Vector3.down * 9.8f * Time.deltaTime);

        // アクション中は入力を0として扱う（移動しない）
        if (!actable || currentAction != null) inputVec = Vector3.zero;

        // 
        if (inputVec != Vector3.zero)
        {
            context._characterController.Move(inputVec * context._status.MoveSpeed * Time.deltaTime);

            // ボディの回転
            Quaternion targetRotation = Quaternion.LookRotation(inputVec, Vector3.up);

            body.rotation = Quaternion.RotateTowards(
                body.rotation, //現在の角度
                targetRotation, // 目的の角度
                1000f * Time.deltaTime // 1フレあたりの最大回転角
            );

            // 現在の向きを更新
            currentDir = inputVec;
        }

        context._animator.SetFloat("Move", inputVec.magnitude);
    }

    public void SetInputVector(Vector3 v)
    {
        // y成分を消す
        v.y = 0f;

        // 正規化したものをinputVecに代入
        inputVec = v.normalized;
    }

    /// <summary>
    /// 通常の移動とは異なる、一定時間指定の方向に移動する処理
    /// </summary>
    /// <param name="dir">方向</param>
    /// <param name="range">最終的な移動量</param>
    /// <param name="time">移動にかける時間</param>
    /// <returns></returns>
    public async UniTask MoveTask(Vector3 dir, float range = 2, float time = 0.1f)
    {
        dir = dir.normalized;

        float sec = 0;

        while (sec < time)
        {
            context._characterController.Move(dir * range / time * Time.deltaTime);

            sec += Time.deltaTime;

            await UniTask.Yield(PlayerLoopTiming.Update);
        }
    }

    // 技実行関数
    // 引数stringなのは実装雑過ぎかも
    // 将来的には技データを引数にしたほうがええかも？
    public void Action(string X, Vector3 dir)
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
    }

    // アニメーションイベント:アクションの購読で呼ばれる関数
    void ActAction()
    {
        if (currentAction == null) return;

        // targetDirの扱いどうにかしないと絶対バグる
        currentAction.Action(context, currentDir);

        Debug.Log("Action");
    }

    // アニメーションイベント:リリースの購読で呼ばれる関数
    void ActRelease()
    {
        if (currentAction == null) return;

        currentAction = null;

        Debug.Log("Release");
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
