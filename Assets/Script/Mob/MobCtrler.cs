using Cysharp.Threading.Tasks;
using UnityEngine;
using UniRx;

public class MobCtrler : MonoBehaviour
{
    // 仮でSF付けてる
    [SerializeField] protected MobContext context;

    [SerializeField] Transform body;

    // 仮でインスペクタから技データを当てはめてるが、後々自身のキャラクターデータ上の技を参照するようにしたい
    [SerializeField] ActionBase action_A;
    [SerializeField] ActionBase action_B;
    [SerializeField] ActionBase action_X;

    // 移動方向の入力ベクトル
    Vector3 inputVec;

    // 現在キャラの向いてる方向
    // これcontextに持たせるべきじゃない？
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

        context._status.onKnockBack.Subscribe(x => KnockBack()).AddTo(this);
        context._status.onDie.Subscribe(x => KnockBack()).AddTo(this);
    }

    protected virtual void Update()
    {
        context._characterController.Move(Vector3.down * 9.8f * Time.deltaTime);

        // アクション中は入力を0として扱う（移動しない）
        if (!actable || currentAction != null) inputVec = Vector3.zero;

        // 入力があるなら
        if (inputVec != Vector3.zero)
        {
            // 移動
            context._characterController.Move(inputVec * context._status.MoveSpeed * Time.deltaTime);

            // ボディの回転 なめらかモード
            UpdateRotate(inputVec, false);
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
    /// キャラの向いてる方向を更新するための関数
    /// </summary>
    /// <param name="dir">向く方向（ワールド基準）</param>
    /// <param name="immediately">一瞬でその方向を向くか、なめらかに回転するか</param>
    public void UpdateRotate(Vector3 dir, bool immediately)
    {
        currentDir = dir;

        Quaternion rotate = Quaternion.LookRotation(dir, Vector3.up);

        if (immediately)
        {
            body.rotation = rotate;
        }
        else
        {
            body.rotation = Quaternion.RotateTowards(
                body.rotation, //現在の角度
                rotate, // 目的の角度
                1000f * Time.deltaTime // 1フレあたりの最大回転角
            );
        }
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
        if(currentAction != null) return;

        switch (X)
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

        currentAction.Action(context, currentDir);
    }

    // アニメーションイベント:リリースの購読で呼ばれる関数
    void ActRelease()
    {
        if (currentAction != null) currentAction = null;

        if (!actable) actable = true;
    }

    void KnockBack()
    {
        actable = false;

        // ノックバックアニメーションの再生
        // 下２個の引数を付けることで再再生が可能となる
        context._animator.Play("KnockBack", 0, 0);
    }

    protected virtual void Die()
    {
        // 死亡時の処理
        // 敵モブか自キャラかによって異なりそうなため継承先に記述してもらう
    }
}
