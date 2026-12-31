using UnityEngine;

/// <summary>
/// 攻撃予告の範囲から逃げる。避け方（EvadePlan）が回避技なら、範囲の外へ向いてから使う。
/// 歩いて避けるとき・回避技が使えないときは走って逃げる。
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
        // 前提条件（HasReactedToDanger）と同じ予告を対象にする
        if (!AllyConditions.TryGetReactedDanger(context, out WarningState danger, out EvadePlan plan)) return NodeStatus.Failure;

        BattleSituation situation = context.Situation;
        Vector3 escapeDirection = danger.Area.GetEscapeDirection(situation.Self.Position, situation.SelfRadius);
        bool usesRoll = plan.Method == EvadeMethod.Roll;

        switch (_phase)
        {
            case Phase.Aimed:
                PressEvade(context, escapeDirection, usesRoll);
                break;

            case Phase.Evading:
                WaitEvade(context, escapeDirection, usesRoll);
                break;

            default:
                Decide(context, escapeDirection, usesRoll);
                break;
        }

        return NodeStatus.Running;
    }

    private void Decide(AllyBrainContext context, Vector3 escapeDirection, bool usesRoll)
    {
        // 回避技を使うときも使わないときも、まず逃げる方向へ動く（使うときは向きを合わせることになる）
        context.SetExactMove(escapeDirection);

        if (usesRoll && CanEvade(context)) _phase = Phase.Aimed;
    }

    private void PressEvade(AllyBrainContext context, Vector3 escapeDirection, bool usesRoll)
    {
        // 向きを合わせている間に状況が変わり、使えなくなった・歩いて避ける予告に移ったなら走って逃げる
        if (!usesRoll || !CanEvade(context))
        {
            Decide(context, escapeDirection, usesRoll);
            return;
        }

        context.Writer.Tap(context.Skills.EvadeSlot);
        context.SetExactMove(escapeDirection);
        _phase = Phase.Evading;
    }

    private void WaitEvade(AllyBrainContext context, Vector3 escapeDirection, bool usesRoll)
    {
        // 技が出ている間は移動入力が無視されるが、終わった瞬間に走り出せるよう出し続ける
        if (context.Situation.IsSelfActing)
        {
            context.SetExactMove(escapeDirection);
            return;
        }

        // 回避し終えた、または押した技が出なかった。まだ範囲内にいるのでもう一度決め直す
        _phase = Phase.Decide;
        Decide(context, escapeDirection, usesRoll);
    }

    private static bool CanEvade(AllyBrainContext context)
    {
        BattleSituation situation = context.Situation;

        return situation.IsSelfActable
            && !situation.IsSelfActing
            && context.Skills.IsReady(context.Skills.EvadeSlot, situation);
    }
}
