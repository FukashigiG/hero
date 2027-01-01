using UnityEngine;

/// <summary>
/// ボスに攻撃する。技を選び、届く距離まで近づき、ためらってから向きを合わせて押す。
/// 技が終わるまで Running を返し、終われば Success、技が出なければ Failure
/// </summary>
public class AttackNode : AllyActionNode
{
    private enum Phase
    {
        // 使う技を選ぶ。Style が待つと決めた間はここに留まる
        Choose,
        Approach,
        Hesitate,

        // ボスの方へ向く。技は向いている方向へ出るため、押すのは向いた次のフレーム
        Aim,
        Press,
        Charging,

        // ボタンを押した（チャージ技は離した）。次のフレームに技が出たかを確かめる
        WaitStart,
        WaitEnd
    }

    private Phase _phase;
    private int _slot;
    private float _chargeDuration;
    private float _hesitateEndTime;
    private float _chargeEndTime;

    public AttackNode(string name) : base(name)
    {
    }

    protected override void OnEnter(AllyBrainContext context)
    {
        BattleSituation situation = context.Situation;

        // 前回の攻撃が打ち切られてチャージが残っている場合は、溜めている技をそのまま撃ち切る。
        // チャージ中は他の技を押しても出ないため、別の技を選ぶと何もできなくなる
        if (situation.IsSelfCharging)
        {
            _slot = situation.SelfActionIndex;
            _chargeDuration = context.Style.GetChargeDuration(situation, _slot);
            _chargeEndTime = situation.Time + _chargeDuration;
            _phase = Phase.Charging;
            return;
        }

        _slot = AllySkillSet.NoSlot;
        _phase = Phase.Choose;
    }

    protected override NodeStatus TickAction(AllyBrainContext context)
    {
        switch (_phase)
        {
            case Phase.Choose: return Choose(context);
            case Phase.Approach: return Approach(context);
            case Phase.Hesitate: return Hesitate(context);
            case Phase.Aim: return Aim(context);
            case Phase.Press: return Press(context);
            case Phase.Charging: return Charge(context);
            case Phase.WaitStart: return WaitStart(context);
            default: return WaitEnd(context);
        }
    }

    protected override void OnAbort(AllyBrainContext context)
    {
        if (_phase != Phase.Charging) return;

        // 予告から逃げるために打ち切られたときは離さない。離すとその場でチャージ攻撃が出てしまうため、
        // 押しっぱなしのまま回避技（チャージを中断できる）に任せる。それ以外の打ち切りでは離して撃ち切る
        if (AllyConditions.IntendsToEvade(context)) return;

        context.Writer.Release(_slot);
    }

    private NodeStatus Choose(AllyBrainContext context)
    {
        BattleSituation situation = context.Situation;

        _slot = context.Style.ChooseAttackSlot(situation, context.Skills);
        if (_slot == AllySkillSet.NoSlot)
        {
            context.SetMove(context.Style.GetKeepDistanceMove(situation));
            return NodeStatus.Running;
        }

        _chargeDuration = IsChargeSlot(context) ? context.Style.GetChargeDuration(situation, _slot) : 0f;
        _phase = Phase.Approach;
        return Approach(context);
    }

    private NodeStatus Approach(AllyBrainContext context)
    {
        BattleSituation situation = context.Situation;
        Vector3 toBoss = AllyBrainContext.HorizontalOffset(situation.Self.Position, situation.Boss.Position);

        if (toBoss.magnitude > GetAttackRange(context))
        {
            context.SetMove(toBoss.normalized);
            return NodeStatus.Running;
        }

        _hesitateEndTime = situation.Time + context.Style.GetAttackHesitation(situation);
        _phase = Phase.Hesitate;
        return Hesitate(context);
    }

    private NodeStatus Hesitate(AllyBrainContext context)
    {
        if (context.Situation.Time < _hesitateEndTime)
        {
            context.SetMove(context.Style.GetKeepDistanceMove(context.Situation, GetAttackRange(context)));
            return NodeStatus.Running;
        }

        _phase = Phase.Aim;
        return Aim(context);
    }

    private NodeStatus Aim(AllyBrainContext context)
    {
        BattleSituation situation = context.Situation;
        Vector3 toBoss = AllyBrainContext.HorizontalOffset(situation.Self.Position, situation.Boss.Position);

        context.SetExactMove(toBoss.normalized);
        _phase = Phase.Press;
        return NodeStatus.Running;
    }

    private NodeStatus Press(AllyBrainContext context)
    {
        BattleSituation situation = context.Situation;
        if (!situation.IsSelfActable || situation.IsSelfActing || !context.Skills.IsReady(_slot, situation))
        {
            return NodeStatus.Failure;
        }

        if (IsChargeSlot(context))
        {
            context.Writer.Hold(_slot);
            _chargeEndTime = situation.Time + _chargeDuration;
            _phase = Phase.Charging;
        }
        else
        {
            context.Writer.Tap(_slot);
            _phase = Phase.WaitStart;
        }

        return NodeStatus.Running;
    }

    private NodeStatus Charge(AllyBrainContext context)
    {
        BattleSituation situation = context.Situation;

        // ノックバックなどでチャージが中断された
        if (!situation.IsSelfCharging)
        {
            context.Writer.Release(_slot);
            return NodeStatus.Failure;
        }

        if (situation.Time < _chargeEndTime) return NodeStatus.Running;

        context.Writer.Release(_slot);
        _phase = Phase.WaitStart;
        return NodeStatus.Running;
    }

    private NodeStatus WaitStart(AllyBrainContext context)
    {
        // クールタイムの判定がずれたなどで技が出なかった
        if (!context.Situation.IsSelfActing) return NodeStatus.Failure;

        _phase = Phase.WaitEnd;
        return NodeStatus.Running;
    }

    private NodeStatus WaitEnd(AllyBrainContext context)
    {
        return context.Situation.IsSelfActing ? NodeStatus.Running : NodeStatus.Success;
    }

    // 選んだ技が届く距離（ボスとの中心どうし）
    private float GetAttackRange(AllyBrainContext context)
    {
        return context.Skills.GetEffectiveReach(_slot, _chargeDuration) + context.Situation.BossRadius;
    }

    private bool IsChargeSlot(AllyBrainContext context)
    {
        if (_slot == AllySkillSet.NoSlot) return false;

        return context.Skills.GetData(_slot).ActClassInfo.UsageType == ActionUsageType.Charge;
    }
}
