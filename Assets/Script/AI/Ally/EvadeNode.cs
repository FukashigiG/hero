using UnityEngine;

/// <summary>
/// 攻撃予告の範囲から逃げる。回避技が使えれば範囲の外へ向いてから使い、使えなければ走って逃げる。
/// 範囲から出たかどうかは前提条件（ConditionNode）が毎フレーム見るため、このノード自体は終わらず Running を返し続ける
/// </summary>
public class EvadeNode : AllyActionNode
{
    private enum Phase
    {
        // 回避技を使うか走るかを決める
        Decide,

        // 前のフレームに逃げる方向へ向いた。技は向いている方向へ出るため、押すのは向いた次のフレーム
        Aimed,

        // 回避技の最中
        Evading
    }

    private Phase _phase;

    public EvadeNode(string name) : base(name)
    {
    }

    protected override void OnEnter(AllyBrainContext context)
    {
        _phase = Phase.Decide;
    }

    protected override NodeStatus TickAction(AllyBrainContext context)
    {
        Vector3 escapeDirection = FindEscapeDirection(context.Situation);

        switch (_phase)
        {
            case Phase.Aimed:
                PressEvade(context, escapeDirection);
                break;

            case Phase.Evading:
                WaitEvade(context, escapeDirection);
                break;

            default:
                Decide(context, escapeDirection);
                break;
        }

        return NodeStatus.Running;
    }

    private void Decide(AllyBrainContext context, Vector3 escapeDirection)
    {
        // 回避技が使えるときも使えないときも、まず逃げる方向へ動く（使えるときは向きを合わせることになる）
        context.SetMove(escapeDirection);

        if (CanEvade(context)) _phase = Phase.Aimed;
    }

    private void PressEvade(AllyBrainContext context, Vector3 escapeDirection)
    {
        // 向きを合わせている間に状況が変わり、使えなくなっていたら走って逃げる
        if (!CanEvade(context))
        {
            Decide(context, escapeDirection);
            return;
        }

        context.Writer.Tap(context.Skills.EvadeSlot);
        context.SetMove(escapeDirection);
        _phase = Phase.Evading;
    }

    private void WaitEvade(AllyBrainContext context, Vector3 escapeDirection)
    {
        // 技が出ている間は移動入力が無視されるが、終わった瞬間に走り出せるよう出し続ける
        if (context.Situation.IsSelfActing)
        {
            context.SetMove(escapeDirection);
            return;
        }

        // 回避し終えた、または押した技が出なかった。まだ範囲内にいるのでもう一度決め直す
        _phase = Phase.Decide;
        Decide(context, escapeDirection);
    }

    private static bool CanEvade(AllyBrainContext context)
    {
        BattleSituation situation = context.Situation;

        return situation.IsSelfActable
            && !situation.IsSelfActing
            && context.Skills.IsReady(context.Skills.EvadeSlot, situation);
    }

    // 重なっている予告のうち最初のものから逃げる。複数重なったときの最適な方向までは求めない（仮組みのため）
    private static Vector3 FindEscapeDirection(BattleSituation situation)
    {
        var warnings = situation.Warnings;
        for (int i = 0; i < warnings.Count; i++)
        {
            WarningArea area = warnings[i].Area;
            if (area.Contains(situation.Self.Position, situation.SelfRadius))
            {
                return area.GetEscapeDirection(situation.Self.Position, situation.SelfRadius);
            }
        }

        return Vector3.zero;
    }
}
