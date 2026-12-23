/// <summary>
/// 子を優先度順（並び順）に試し、最初に Failure 以外を返した子の結果を返す。
/// すべて Failure なら Failure
/// </summary>
/// <typeparam name="TContext">木全体で共有する情報の型</typeparam>
public class Selector<TContext> : CompositeNode<TContext>
{
    /// <param name="name">ログやデバッグ表示で使う名前</param>
    /// <param name="children">優先度の高い順に並べた子</param>
    public Selector(string name, params BtNode<TContext>[] children) : base(name, children)
    {
    }

    protected override NodeStatus OnTick(TContext context)
    {
        for (int i = 0; i < ChildCount; i++)
        {
            NodeStatus status = TickChild(i, context);
            if (status != NodeStatus.Failure) return Finish(i, status, context);
        }

        return Finish(NoRunningChild, NodeStatus.Failure, context);
    }
}
