using Cysharp.Threading.Tasks;
using UnityEngine;
using UniRx;
using System.Threading;
using System.Linq;

public class MobCtrler : MonoBehaviour
{
    public MobContext context {  get; protected set; }

    Transform body;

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

    class ActionControl
    {
        // 本当はActionBase自体を持つのではなく、それの元となる情報を保持し、それを元にAction関数内でインスタンスを作成したい
        public ActionData actionData;

        // 再発動までのクールタイム
        // UniTaskで管理する方法も考えたが、他の場所から干渉できるようにUpDate内で管理してる
        // UniTaskでも「while(cooltime <= 0)」みたいにすればイケるっちゃいけるか
        public float cooltime;

        // 現在のコンボ数の状態
        public int comboCount;

        // コンボ受付時間かのフラグ
        public bool onComboTime;

        // 2種の変数を合成した、現在コンボ可能かのプロパティ
        public bool combable => onComboTime && comboCount < actionData.ActClassInfo.Combo;

        CancellationTokenSource cts = new CancellationTokenSource();
        CancellationToken token;

        // この時間以内であればコンボで技を連続して使用できる
        // コンボタイマーは外部からいじられない想定なのでUniTaksで実装
        public async UniTask ComboTimer()
        {
            // ctsをリセット
            cts.Cancel();
            cts.Dispose();
            cts = new CancellationTokenSource();
            token = cts.Token;

            onComboTime = true;

            await UniTask.Delay((int)(1000 * 0.8f), cancellationToken: token);

            onComboTime = false;
            comboCount = 0;
        }

        public void ResetCoolTime()
        {
            cooltime = actionData.CoolTime;
        }

        // コンストラクタ
        public ActionControl(ActionData d)
        {
            actionData = d;

            cooltime = 0;

            comboCount = 0;

            onComboTime = false;
        }
    }

    // 自分が扱う各技とクールタイムなどの情報
    ActionControl[] actions = new ActionControl[4];

    // 現在のチャージ対象の技
    ActionData chargeTarget = null;

    // 現在のチャージ量、割合
    float chargeValue = 0;

    // 現在チャージ中かのフラグ
    bool isCharging => chargeTarget != null;

    // ターゲット探索用
    Collider[] searchResults = new Collider[10]; // 最大10体まで取得できるバッファ（使い回すことでGCゼロ）

    // 初期化処理
    public virtual void Initialize(MobContext _context)
    {
        context = _context;

        body = _context._body;

        context._animEventer.onAction.Subscribe(x => ActAction()).AddTo(this);
        context._animEventer.onRelease.Subscribe(x => ActRelease()).AddTo(this);

        context._status.onKnockBack.Subscribe(x => KnockBack()).AddTo(this);
        context._status.onDie.Subscribe(x => Die()).AddTo(this);

        actions[0] = new ActionControl(_context.charaData.Action_A);
        actions[1] = new ActionControl(_context.charaData.Action_B);
        actions[2] = new ActionControl(_context.charaData.Action_X);
        actions[3] = new ActionControl(_context.charaData.Action_Y);

        SearchTargetTask().Forget();
    }

    protected virtual void Update()
    {
        // 各技のクールタイムを経過させる
        foreach(var a in actions)
        {
            if(a.cooltime >= 0)
            {
                a.cooltime -= Time.deltaTime;
                if(a.cooltime < 0) a.cooltime = 0; 
            }
        }

        // 以降の処理は死んでたらスキップ
        if(! context._status.isAlive) return;

        // 下向きのMove　落下処理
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

        // アニメーターに移動量を渡す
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

    // ターゲット探索
    async UniTaskVoid SearchTargetTask()
    {
        while (context._status.isAlive)
        {
            await UniTask.Delay(100);

            if(! context._status.isAlive) return;

            if (context.targetEnemy != null) continue;

            Vector3 size = new Vector3(4, 0.8f, 4);

            LayerMask targetLayer = context.isPlayerSide ? LayerMask.GetMask("EnemyChara"): LayerMask.GetMask("PlayerChara");

            int count = Physics.OverlapBoxNonAlloc
            (
                transform.position, size, searchResults, Quaternion.LookRotation(currentDir, Vector3.up), targetLayer
            );

            if (count <= 0) continue;

            float clothset = float.MaxValue;
            GameObject closestEnemy = null;

            for (int i = 0; i < count; i++)
            {
                if (searchResults[i] != null)
                {
                    float dist = Vector3.Distance(transform.position, searchResults[i].transform.position);

                    if(dist < clothset) closestEnemy = searchResults[i].gameObject;
                }
            }

            if(closestEnemy.TryGetComponent(out MobContext cxt)) context.targetEnemy = cxt;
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
    public void Action(int id, Vector3 dir)
    {
        ActionControl target_A = actions[id];

        // idの値が４以上なら無視（技は0~3までの4つのみの想定なので）
        if (id >= 4) return;

        // 行動不能ならリターン
        if(! actable) return;

        // 既にアクション中の場合もリターン
        if(currentAction != null) return;

        // 指定の技のクールタイムが残ってるかつそれ以上コンボ不可ならリターン
        if (! target_A.combable && target_A.cooltime > 0f)
        {
            return;
        }

        //現在チャージ中の場合、
        if (isCharging)
        {
            // 入力された技がキャンセルを中断して実行できるものなら、
            if (target_A.actionData.ActClassInfo.ChargeCancellable)
            {
                // チャージをキャンセル
            }
            else // そうでないなら、リターン
            {
                return;
            }
        }


        // 対象の技のコンボタイマーを起動
        // 
        target_A.ComboTimer().Forget();


        // actions[id]をもとにインスタンス新規作成
        // それを通知で渡して～みたいのをしたい
        currentAction = ActionFactory.CreateAction(target_A.actionData);

        // クールタイムリセット
        target_A.ResetCoolTime();

        // コンボ加算
        target_A.comboCount++;

        // アクションを実行
        currentAction.Execute(context, currentDir, target_A.comboCount);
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

    void StartActionCharge(int id)
    {
        ActionControl target_A = actions[id];

        // idの値が４以上なら無視（技は0~3までの4つのみの想定なので）
        if (id >= 4) return;

        // 行動不能ならリターン
        if (!actable) return;

        // 既にアクション中の場合もリターン
        if (currentAction != null) return;

        // 既に他のものをチャージ中ならリターン
        if (isCharging) return;

        // 指定の技のクールタイムが残ってるならリターン
        if (target_A.cooltime > 0f) return;

        // 指定の技がチャージできるタイプのものでなければリターン
        if(target_A.actionData.ActClassInfo.UsageType != ActionUsageType.Charge) return;


    }

    void ChargeCancel()
    {
        if(! isCharging) return;

        chargeTarget = null;
        chargeValue = 0;
    }

    protected virtual void Die()
    {
        // 死亡時の処理
        // 敵モブか自キャラかによって異なりそうなため継承先に記述してもらう
    }
}
