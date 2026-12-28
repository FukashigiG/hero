using System;

/// <summary>
/// 条件を満たせば Success、満たさなければ Failure を返す。Running は返さない
/// </summary>
/// <typeparam name="TContext">木全体で共有する情報の型</typeparam>
public class ConditionNode<TContext> : BtNode<TContext>
{
    private readonly Func<TContext, bool> _condition;

    /// <param name="name">ログやデバッグ表示で使う名前</param>
    /// <param name="condition">判定する条件。毎フレーム呼ばれるため、確保や重い処理をしない</param>
    public ConditionNode(string name, Func<TContext, bool> condition) : base(name)
    {
        _condition = condition;
    }

    protected override NodeStatus OnTick(TContext context)
    {
        return _condition(context) ? NodeStatus.Success : NodeStatus.Failure;
    }
}
