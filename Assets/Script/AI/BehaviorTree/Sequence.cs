/// <summary>
/// 子を並び順に実行し、すべて Success なら Success。
/// 途中で Failure か Running を返した子があれば、そこで止めてその結果を返す
/// </summary>
/// <typeparam name="TContext">木全体で共有する情報の型</typeparam>
public class Sequence<TContext> : CompositeNode<TContext>
{
    /// <param name="name">ログやデバッグ表示で使う名前</param>
    /// <param name="children">実行する順に並べた子（前提条件を先に置く）</param>
    public Sequence(string name, params BtNode<TContext>[] children) : base(name, children)
    {
    }

    protected override NodeStatus OnTick(TContext context)
    {
        for (int i = 0; i < ChildCount; i++)
        {
            NodeStatus status = TickChild(i, context);
            if (status != NodeStatus.Success) return Finish(i, status, context);
        }

        return Finish(NoRunningChild, NodeStatus.Success, context);
    }
}
