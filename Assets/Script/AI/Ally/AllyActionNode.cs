/// <summary>
/// 味方 AI の末端（実際に入力を出す）ノードの基底。
/// 動いたノードの名前を必ずログに残すため、名前の記録をここでまとめて行う
/// </summary>
public abstract class AllyActionNode : BtNode<AllyBrainContext>
{
    protected AllyActionNode(string name) : base(name)
    {
    }

    protected sealed override NodeStatus OnTick(AllyBrainContext context)
    {
        context.MarkActive(Name);
        return TickAction(context);
    }

    /// <summary>
    /// 入力を書き込み、結果を返す
    /// </summary>
    protected abstract NodeStatus TickAction(AllyBrainContext context);
}
