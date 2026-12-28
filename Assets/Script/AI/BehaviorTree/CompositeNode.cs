/// <summary>
/// 子ノードを持つノードの基底（Selector / Sequence）。
/// どちらも毎 Tick 先頭の子から評価し直す（リアクティブ）。攻撃予告のように状況が急に変わるため、
/// 実行中の枝に居続けず、優先度の高い枝や前提条件をいつでも割り込ませたい
/// </summary>
/// <typeparam name="TContext">木全体で共有する情報の型</typeparam>
public abstract class CompositeNode<TContext> : BtNode<TContext>
{
    protected const int NoRunningChild = -1;

    private readonly BtNode<TContext>[] _children;

    // 前回 Running を返した子。別の子に移ったときに打ち切るため覚えておく
    private int _runningIndex = NoRunningChild;

    protected CompositeNode(string name, BtNode<TContext>[] children) : base(name)
    {
        _children = children;
    }

    protected int ChildCount => _children.Length;

    protected NodeStatus TickChild(int index, TContext context)
    {
        return _children[index].Tick(context);
    }

    /// <summary>
    /// この Tick の結果を確定する。Running なら index の子を実行中として覚え、
    /// それまで実行中だった別の子は打ち切る
    /// </summary>
    /// <param name="index">結果を返した子のインデックス。どの子も Running でないときは -1</param>
    /// <param name="status">このノードとして返す結果</param>
    protected NodeStatus Finish(int index, NodeStatus status, TContext context)
    {
        int nextRunning = status == NodeStatus.Running ? index : NoRunningChild;

        if (_runningIndex != NoRunningChild && _runningIndex != nextRunning)
        {
            _children[_runningIndex].Abort(context);
        }

        _runningIndex = nextRunning;
        return status;
    }

    protected override void OnAbort(TContext context)
    {
        if (_runningIndex == NoRunningChild) return;

        _children[_runningIndex].Abort(context);
        _runningIndex = NoRunningChild;
    }
}
