using System;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// 味方 AI の BT 全体で共有する情報。ノードはここから状況を読み、入力を書き込む
/// </summary>
public class AllyBrainContext
{
    // 操作キャラは切り替わるため、参照を持たずに毎回取りに行く
    private readonly Func<Transform> _getLeader;

    /// <summary>このフレームの状況。BeginFrame で差し替わる</summary>
    public BattleSituation Situation { get; private set; }

    /// <summary>入力の書き込み先</summary>
    public CommandWriter Writer { get; } = new CommandWriter();

    /// <summary>自分の技</summary>
    public AllySkillSet Skills { get; }

    /// <summary>「いつ・どうやるか」の問い合わせ先</summary>
    public IAllyBehaviorStyle Style { get; }

    /// <summary>予告ごとの避け方</summary>
    public EvadePlanCache EvadePlans { get; }

    /// <summary>経路探索に使う</summary>
    public NavMeshAgent Agent { get; }

    /// <summary>このフレームに動いた末端ノードの名前。どれも動かなければ空文字</summary>
    public string ActiveNodeName { get; private set; } = string.Empty;

    /// <param name="skills">自分の技</param>
    /// <param name="style">「いつ・どうやるか」の問い合わせ先</param>
    /// <param name="agent">経路探索に使う NavMeshAgent</param>
    /// <param name="getLeader">操作キャラの Transform を返す関数（いなければ null）</param>
    public AllyBrainContext(AllySkillSet skills, IAllyBehaviorStyle style, NavMeshAgent agent, Func<Transform> getLeader)
    {
        Skills = skills;
        Style = style;
        Agent = agent;
        _getLeader = getLeader;
        EvadePlans = new EvadePlanCache(style);
    }

    /// <summary>
    /// フレームの最初に呼び、このフレームの状況を渡す
    /// </summary>
    public void BeginFrame(BattleSituation situation)
    {
        Situation = situation;
        ActiveNodeName = string.Empty;
    }

    /// <summary>
    /// 末端ノードが動いたことを記録する（ログの bt_node 列に使う）
    /// </summary>
    public void MarkActive(string nodeName)
    {
        ActiveNodeName = nodeName;
    }

    /// <summary>
    /// 移動方向を決める。Style の移動の癖を通してから書き込む。
    /// 避けている予告に入り直す方向なら、予告が消えるまでその場で待つ
    /// </summary>
    /// <param name="desiredMove">BT が決めた移動方向（止まるときはゼロ）</param>
    public void SetMove(Vector3 desiredMove)
    {
        Vector3 move = Style.ApplyMoveStyle(desiredMove, Situation);

        // 止めないと、範囲から出たとたんに元の行動が範囲へ戻り、また避けることを繰り返して震える
        Writer.SetMove(AllyConditions.WouldEnterAvoidedWarning(this, move) ? Vector3.zero : move);
    }

    /// <summary>
    /// 移動方向を、Style の移動の癖を通さずに決める。
    /// 技は向いている方向へ出るため、技の向きを合わせるときと回避するときに使う
    /// </summary>
    public void SetExactMove(Vector3 move)
    {
        Writer.SetMove(move);
    }

    /// <summary>
    /// 操作キャラを取得する。操作キャラがいなければ false
    /// </summary>
    public bool TryGetLeader(out Transform leader)
    {
        leader = _getLeader();
        return leader != null;
    }

    /// <summary>
    /// 操作キャラまでの水平距離を求める。操作キャラがいなければ false
    /// </summary>
    public bool TryGetLeaderDistance(out float distance)
    {
        distance = 0f;
        if (!TryGetLeader(out Transform leader)) return false;

        distance = HorizontalOffset(Situation.Self.Position, leader.position).magnitude;
        return true;
    }

    /// <summary>
    /// from から to への水平な差分
    /// </summary>
    public static Vector3 HorizontalOffset(Vector3 from, Vector3 to)
    {
        Vector3 offset = to - from;
        offset.y = 0f;
        return offset;
    }
}
