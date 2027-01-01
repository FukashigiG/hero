using UnityEngine;

/// <summary>
/// BT の末端が「いつ・どうやるか」を問い合わせる先。
/// BT（何をするか）は共通のまま、ここだけを差し替えて比較条件を作る
/// （BTのみ = RuleBasedBehaviorStyle、ハイブリッド = 段階4で作る統計モデル版）
/// </summary>
public interface IAllyBehaviorStyle
{
    /// <summary>ログ（meta.csv の ai_type）に残す名前</summary>
    string Name { get; }

    /// <summary>
    /// 攻撃予告をどう避けるか（避けないことも含む）と、避け始めるまでの遅れを決める。
    /// 自分が予告の範囲に入ったとき、予告1つにつき1回だけ呼ばれる
    /// </summary>
    EvadePlan PlanEvade(BattleSituation situation, WarningState warning);

    /// <summary>
    /// 生きているボスに対して、いま攻撃してよいと判断するか（隙を待つか、ボスの技の最中でも攻めるか）。
    /// 毎フレーム呼ばれ、false になると攻撃を途中で打ち切るため、抽選する場合は実装側でしばらく同じ結果を返すこと
    /// </summary>
    bool AllowsAttack(BattleSituation situation, AllySkillSet skills);

    /// <summary>
    /// 攻撃しない間、ボスとの間合いを取るか。取らないなら、BT は操作キャラの追従へ進む
    /// </summary>
    bool KeepsDistance(BattleSituation situation);

    /// <summary>
    /// 間合いを取るための移動方向。攻撃をためらう間や、技を待つ間の動きにも使う。
    /// 間合いを取らないならゼロ（その場で待つ）
    /// </summary>
    /// <param name="maxDistance">ボスからこの距離（m、中心どうし）より離れない。攻撃をためらう間に、技が届かない所へ離れないために使う</param>
    Vector3 GetKeepDistanceMove(BattleSituation situation, float maxDistance = float.PositiveInfinity);

    /// <summary>
    /// 使う攻撃技のインデックスを選ぶ。いまは出さずに待つなら AllySkillSet.NoSlot を返す（次のフレームにまた聞かれる）
    /// </summary>
    int ChooseAttackSlot(BattleSituation situation, AllySkillSet skills);

    /// <summary>
    /// 攻撃が届く距離に入ってから、ボタンを押すまでにためらう時間（秒）
    /// </summary>
    float GetAttackHesitation(BattleSituation situation);

    /// <summary>
    /// チャージ技を溜める時間（秒）
    /// </summary>
    float GetChargeDuration(BattleSituation situation, int slot);

    /// <summary>
    /// HP の割合（0～1）がこの値以下になったら回復アイテムを拾いに行く。
    /// 毎フレーム呼ばれるため、値を抽選する場合は行動が細かく切り替わらないよう、実装側でしばらく同じ値を返すこと
    /// </summary>
    float GetHealSeekHpRate(BattleSituation situation);

    /// <summary>
    /// BT が決めた移動方向に、移動の癖（ゆらぎ・停止など）を加える。毎フレーム呼ばれる。
    /// 技の向きを合わせるときと回避するときは、向きがずれると困るため呼ばれない
    /// </summary>
    /// <param name="desiredMove">BT が決めた移動方向（止まるときはゼロ）</param>
    Vector3 ApplyMoveStyle(Vector3 desiredMove, BattleSituation situation);
}
