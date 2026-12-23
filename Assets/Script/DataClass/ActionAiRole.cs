/// <summary>
/// 味方 AI から見た技の役割（ActionClassData.csv の AiRole 列）。
/// AI がクラス名の文字列で技を見分けなくて済むよう、マスターデータで持つ
/// </summary>
public enum ActionAiRole
{
    /// <summary>AI は使わない</summary>
    None,

    /// <summary>攻撃予告を避けるために使う</summary>
    Evade,

    /// <summary>ボスの隙に攻撃するために使う</summary>
    Attack
}
