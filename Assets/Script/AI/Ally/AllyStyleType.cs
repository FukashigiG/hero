/// <summary>
/// 味方 AI の「いつ・どうやるか」の決め方（比較条件）
/// </summary>
public enum AllyStyleType
{
    /// <summary>BTのみ。固定値と単純なルールで決める</summary>
    RuleBased,

    /// <summary>ハイブリッド。プレイログから作った参加者の癖で決める</summary>
    Statistical
}
