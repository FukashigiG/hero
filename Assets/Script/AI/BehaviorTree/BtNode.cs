/// <summary>
/// ビヘイビアツリーのノードの基底。
/// TContext は木全体で共有する情報（状況や出力先）で、ノードはそれを読み書きして判断する
/// </summary>
/// <typeparam name="TContext">木全体で共有する情報の型</typeparam>
public abstract class BtNode<TContext>
{
    /// <summary>ログやデバッグ表示で使う名前</summary>
    public string Name { get; }

    /// <summary>前回の Tick で Running を返し、まだ続いているか</summary>
    public bool IsRunning { get; private set; }

    protected BtNode(string name)
    {
        Name = name;
    }

    /// <summary>
    /// ノードを1回評価する。Running でない状態から呼ばれたときは、先に OnEnter で状態を初期化する
    /// </summary>
    public NodeStatus Tick(TContext context)
    {
        if (!IsRunning) OnEnter(context);

        NodeStatus status = OnTick(context);
        IsRunning = status == NodeStatus.Running;

        return status;
    }

    /// <summary>
    /// Running の途中で打ち切る。より優先度の高い枝に切り替わったときに呼ばれる。
    /// 押しっぱなしのボタンを離すなどの後始末を OnAbort で行う
    /// </summary>
    public void Abort(TContext context)
    {
        if (!IsRunning) return;

        IsRunning = false;
        OnAbort(context);
    }

    /// <summary>実行を始めるときに1回呼ばれる。前回の実行で残った状態をここで消す</summary>
    protected virtual void OnEnter(TContext context)
    {
    }

    protected abstract NodeStatus OnTick(TContext context);

    /// <summary>Running の途中で打ち切られたときに呼ばれる</summary>
    protected virtual void OnAbort(TContext context)
    {
    }
}
