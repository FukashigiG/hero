using Cysharp.Threading.Tasks;
using System;
using System.Linq;
using System.Threading;
using UniRx;
using UnityEngine;

public class MobCtrler : MonoBehaviour, IAttackReleasable
{
    public MobContext context {  get; protected set; }

    Transform body;

    // 移動方向の入力ベクトル
    Vector3 inputVec;

    // 現在キャラの向いてる方向
    // これcontextに持たせるべきじゃない？
    protected Vector3 currentDir = Vector3.forward;

    // 自分が扱う各技とクールタイムなどの情報
    // 数はキャラごとに異なる（charaData.Actions の数に合わせて Initialize で作成）
    public ActionControl[] actions { get; private set; } = Array.Empty<ActionControl>();

    // 再生中のアクションがあるかとは別
    bool actable = true;
    // 派生クラス（AI）や状況の観測（BattleSituationObserver）が「ノックバック中か」を判断できるように読み取りだけ公開する
    public bool isActable => actable;

    // 使用中のアクションを保持
    protected ActionBase currentAction = null;

    // 状況の観測（BattleSituationObserver）が技の最中かを判断できるように読み取りだけ公開する
    public bool isActing => currentAction != null;

    /// <summary>
    /// 使用中（チャージ中を含む）の技の actions インデックス。何も使っていなければ -1
    /// </summary>
    // monitoredTargetActionID は初期値 0 のまま残ることがあるため、実際に技を使っているときだけ返す
    public int currentActionIndex => (isActing || isCharging) ? monitoredTargetActionID : -1;

    // 現在監視対象のアクション制御のID（actions のインデックス）
    int monitoredTargetActionID;
    // 現在何かしらを監視中であるかのフラグ
    bool isMonitoring => (0 <= monitoredTargetActionID && monitoredTargetActionID < actions.Length);

    // 現在のチャージ量、割合
    float chargeValue = -1;
    // 現在チャージ中かのフラグ
    // 状況の観測（BattleSituationObserver）が読めるように公開する
    public bool isCharging => chargeValue >= 0;

    // ターゲット探索用
    Collider[] searchResults = new Collider[10]; // 最大10体まで取得できるバッファ（使い回すことでGCゼロ）


    public IObservable<Unit> onAttackRelease => subject_OnAttackRelease;
    Subject<Unit> subject_OnAttackRelease = new();

    /// <summary>
    /// 技が実際に発動したときに、その技の actions インデックスを通知する。
    /// チャージ技はチャージ開始ではなく、離して発動したときに通知する
    /// </summary>
    // ボタンを押してもクールタイム中などは何も起きないため、ログで「押した」と「出た」を区別するのに使う
    public IObservable<int> onActionStarted => subject_OnActionStarted;
    Subject<int> subject_OnActionStarted = new();



    // 初期化処理
    public virtual void Initialize(MobContext _context)
    {
        context = _context;

        body = _context._body;

        context._animEventer.onAction.Subscribe(x => ActAction()).AddTo(this);
        context._animEventer.onRelease.Subscribe(x => ActRelease()).AddTo(this);

        context._status.onKnockBack.Subscribe(x => KnockBack()).AddTo(this);
        context._status.onDie.Subscribe(x => Die()).AddTo(this);

        var actionDatas = _context.charaData.Actions;
        actions = new ActionControl[actionDatas.Count];
        for (int i = 0; i < actionDatas.Count; i++)
        {
            actions[i] = new ActionControl(actionDatas[i], i);
        }

        SearchTargetTask(destroyCancellationToken).Forget();
    }





    protected virtual void Update()
    {
        if(context == null) return;

        // 各技のクールタイムを経過させる
        foreach(var a in actions)
        {
            if (a.actionData.ActClassInfo.UsageType == ActionUsageType.Press)
            {
                if(currentAction != null && monitoredTargetActionID == a.ownID)
                {
                    a.cooltime = Mathf.Clamp(a.cooltime + Time.deltaTime, 0, a.actionData.CoolTime);

                    if(a.cooltime == a.actionData.CoolTime) ActRelease();
                } 
                else if (a.cooltime >= 0)
                {
                    a.cooltime -= Time.deltaTime;
                    if (a.cooltime < 0) a.cooltime = 0;
                }
            }
            else
            {
                if (a.cooltime >= 0)
                {
                    a.cooltime -= Time.deltaTime;
                    if (a.cooltime < 0) a.cooltime = 0;
                }
            }
        }

        // 以降の処理は死んでたらスキップ
        if(! context._status.isAlive) return;

        // チャージ
        if (isCharging) chargeValue += Time.deltaTime;

        // 下向きのMove　落下処理
        context._characterController.Move(Vector3.down * 9.8f * Time.deltaTime);

        // アクション中は入力を0として扱う（移動しない）
        if (!actable || currentAction != null) inputVec = Vector3.zero;

        // 入力があるなら
        if (inputVec != Vector3.zero)
        {
            // 移動
            context._characterController.Move(inputVec * context._status.Speed * Time.deltaTime);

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
        // 死んでたらリターン
        if (!context._status.isAlive) return;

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
    // token: 敵は死亡後に Destroy されるため、破棄と同時にループを止めるのに使う
    async UniTaskVoid SearchTargetTask(CancellationToken token)
    {
        while (true)
        {
            // 0.1秒に一回、探索を行う
            await UniTask.Delay(100, cancellationToken: token);

            // 生きてない又は既にターゲットがいるならコンテ
            if(! context._status.isAlive) continue;
            if (context.targetEnemy != null) continue;

            // 探索範囲の定義
            Vector3 size = new Vector3(4, 0.8f, 4);
            // 探索対象の定義
            LayerMask targetLayer = context.isPlayerSide ? LayerMask.GetMask("EnemyChara"): LayerMask.GetMask("PlayerChara");

            // 探索
            int count = Physics.OverlapBoxNonAlloc
            (
                transform.position, size, searchResults, Quaternion.LookRotation(currentDir, Vector3.up), targetLayer
            );

            // 誰もヒットしなければ以降の処理は無視
            if (count <= 0) continue;

            // ヒットした者の内、一番自身に近いものをターゲットに設定
            float clothset = float.MaxValue;
            GameObject closestEnemy = null;

            for (int i = 0; i < count; i++)
            {
                if (searchResults[i] != null)
                {
                    float dist = Vector3.Distance(transform.position, searchResults[i].transform.position);

                    if(dist < clothset)
                    {
                        clothset = dist;
                        closestEnemy = searchResults[i].gameObject;
                    }
                }
            }

            if(closestEnemy.TryGetComponent(out MobContext cxt)) context.targetEnemy = cxt;
        }
    }






    /// <summary>
    /// 通常の移動とは異なる、一定時間指定の方向に移動する処理</summary>
    /// <param name="dir">方向</param>
    /// <param name="range">最終的な移動量</param>
    /// <param name="time">移動にかける時間</param>
    public async UniTask MoveTask(Vector3 dir, float range = 2, float time = 0.1f)
    {
        // 死んでたらリターン
        if (!context._status.isAlive) return;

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
        // 所持している技の範囲外のidなら無視
        if (id < 0 || id >= actions.Length) return;

        // 行動不能ならリターン
        if(! actable) return;

        // 死んでたらリターン
        if (!context._status.isAlive) return;

        // 既にアクション中の場合もリターン
        if (currentAction != null) return;

        ActionControl target_A = actions[id];

        //現在チャージ中の場合、
        if (isCharging)
        {
            // 入力された技がキャンセルを中断して実行できるものなら、
            if (target_A.actionData.ActClassInfo.ChargeCancellable)
            {
                // チャージをキャンセル
                ChargeCancel();
            }
            else // そうでないなら、リターン
            {
                return;
            }
        }

        ActionBase _a;

        switch (target_A.actionData.ActClassInfo.UsageType)
        {
            case ActionUsageType.Normal:

                // 指定の技のクールタイムが残ってるかつそれ以上コンボ不可ならリターン
                if (!target_A.isReady)
                {
                    return;
                }

                // actions[id]をもとにインスタンス新規作成
                // それを通知で渡して～みたいのをしたい
                _a = ActionFactory.CreateAction(target_A.actionData, context);

                // クールタイムリセット
                target_A.ResetCoolTime();

                // 対象の技のコンボタイマーを起動
                target_A.ComboTimer().Forget();

                // コンボ加算
                target_A.comboCount++;

                // アクションを実行
                _a.Execute(currentDir, target_A.comboCount);

                // 実行するアクションの情報を保存
                currentAction = _a;

                break;


            case ActionUsageType.Charge:

                // 指定の技のクールタイムが残ってる(かつそれ以上コンボ不可)ならリターン
                if (!target_A.isReady)
                {
                    return;
                }

                // チャージ量0からスタート
                chargeValue = 0;

                break;


            case ActionUsageType.Press:

                // 使った分のクールタイムが十分に回復していないならリターン
                if (!target_A.isReady)
                {
                    return;
                }

                // actions[id]をもとにインスタンス新規作成
                // それを通知で渡して～みたいのをしたい
                _a = ActionFactory.CreateAction(target_A.actionData, context);

                // クールタイムリセット
                target_A.cooltime += target_A.actionData.CoolTime * 0.2f;

                // 対象の技のコンボタイマーを起動
                target_A.ComboTimer().Forget();

                // コンボ加算
                target_A.comboCount++;

                // アクションを実行
                _a.Execute(currentDir, target_A.comboCount);

                // 実行するアクションの情報を保存
                currentAction = _a;

                break;
        }


        // Normal / Press は上で currentAction が入る。Charge はまだ発動していない（Actioff で通知する）
        if (currentAction != null) subject_OnActionStarted.OnNext(id);

        // 最後に、監視対象の情報を保持
        monitoredTargetActionID = id;

        AfterAttackProcess(target_A.actionData);
    }

    // Action実行後に継承先が何かしら処理を追加したい時用の関数
    // ↑の関数を直でオバラするとbase部分しかreturnされないため
    protected virtual void AfterAttackProcess(ActionData _actionData)
    {

    }


    public void Actioff(int inputID, Vector3 dir)
    {
        // idが現在の監視対象と違うならリターン、
        if (inputID != monitoredTargetActionID) return;
        // 監視中でないならリターン
        if (!isMonitoring) return;

        switch (actions[inputID].actionData.ActClassInfo.UsageType)
        {
            case ActionUsageType.Normal:
                // ノーマルの場合は何もせず
                break;


            case ActionUsageType.Charge:

                if(! isCharging) return;

                var chargeTarget = actions[inputID];

                // actions[id]をもとにインスタンス新規作成
                // それを通知で渡して～みたいのをしたい
                ActionBase _a = ActionFactory.CreateAction(chargeTarget.actionData, this.context);

                // クールタイムリセット
                chargeTarget.ResetCoolTime();

                // 対象の技のコンボタイマーを起動
                // チャージ技がコンボ数2以上なことはないと思うが、一応
                chargeTarget.ComboTimer().Forget();

                // コンボ加算
                chargeTarget.comboCount++;

                // アクションを実行
                // チャージ量を引数に渡す
                _a.Execute(currentDir, chargeTarget.comboCount, chargeRate:chargeValue);

                // 実行するアクションの情報を保存
                currentAction = _a;

                // アクションを実行したらチャージを終える
                ChargeCancel();

                subject_OnActionStarted.OnNext(inputID);

                break;


            case ActionUsageType.Press:

                // 長押しタイプの技の場合、リリース入力のタイミングで自らActReleaseを呼ぶ
                ActRelease();

                break;
        }
    }






    // アニメーションイベント:アクションの購読で呼ばれる関数
    void ActAction()
    {
        if (currentAction == null) return;

        currentAction.Action(currentDir);

        subject_OnAttackRelease.OnNext(Unit.Default);
    }






    // アニメーションイベント:リリースの購読でも呼ばれる関数
    void ActRelease()
    {
        if (currentAction != null)
        {
            currentAction.OnRelease();

            currentAction = null;
            monitoredTargetActionID = -1;

            subject_OnAttackRelease.OnNext(Unit.Default);
        }

        if (!actable) actable = true;
    }






    void KnockBack()
    {
        // スーパーアーマーの技を発動中ならノックバックしない
        // チャージ中は currentAction がまだ null なので対象外（チャージは中断される）
        if (currentAction != null && currentAction.IsSuperArmor) return;

        // 強制的に現在のアクションをリリースさせる
        ActRelease();

        actable = false;

        ChargeCancel();

        monitoredTargetActionID = -1;

        // ノックバックアニメーションの再生
        // 下２個の引数を付けることで再再生が可能となる
        context._animator.Play("KnockBack", 0, 0);
    }






    void ChargeCancel()
    {
        if(! isCharging) return;

        chargeValue = -1;
    }






    protected virtual void Die()
    {
        // 死亡時の処理
        // 敵モブか自キャラかによって異なりそうなため継承先に記述してもらう

        ActRelease();
    }





    public class ActionControl
    {
        public int ownID;

        // ActionBaseの元となる情報を保持し、それを元にAction関数内でインスタンスを作成したい
        public ActionData actionData;

        // 再発動までのクールタイム
        // UniTaskで管理する方法も考えたが、他の場所から干渉できるようにUpDate内で管理してる
        // UniTaskでも「while(cooltime <= 0)」みたいにすればイケるっちゃいけるか
        public float cooltime;

        public float CT_Rate => 1f - cooltime / actionData.CoolTime;

        // 現在のコンボ数の状態
        public int comboCount;
        // コンボ受付時間かのフラグ
        public bool onComboTime;
        // 2種の変数を合成した、現在コンボ可能かのプロパティ
        public bool combable => onComboTime && comboCount < actionData.ActClassInfo.Combo;

        // Press の技は、残りクールタイムが最大値のこの割合以下なら使い始められる
        const float PressReadyCooltimeRate = 0.7f;

        /// <summary>
        /// この技の待ちが明けていて使える状態か。
        /// 他の技の最中やノックバック中など、キャラ側の都合で出せない場合は含まない
        /// </summary>
        // 技の発動判定とUIの表示がずれないように、両方からこれを使う
        public bool isReady => actionData.ActClassInfo.UsageType == ActionUsageType.Press
            ? cooltime <= actionData.CoolTime * PressReadyCooltimeRate
            : combable || cooltime <= 0f;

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
        public ActionControl(ActionData d, int _ownID)
        {
            actionData = d;

            cooltime = 0;

            comboCount = 0;

            onComboTime = false;

            ownID = _ownID;
        }
    }
}
