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
    /// 攻撃予告が出てから回避を始めるまでの遅れ（秒）。予告1つにつき1回だけ呼ばれる
    /// </summary>
    float GetEvadeReactionDelay(BattleSituation situation, WarningState warning);

    /// <summary>
    /// 使う攻撃技のインデックスを選ぶ。使える技が無ければ AllySkillSet.NoSlot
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
    /// BT が決めた移動方向に、移動の癖（ゆらぎ・停止など）を加える。毎フレーム呼ばれる
    /// </summary>
    /// <param name="desiredMove">BT が決めた移動方向（止まるときはゼロ）</param>
    Vector3 ApplyMoveStyle(Vector3 desiredMove, BattleSituation situation);
}
