/// <summary>
/// events.csv に書くイベントの種類。集計側（Analysis/）はこの名前で読み分ける
/// </summary>
public enum PlayLogEventType
{
    /// <summary>入力元が変わった（記録開始時にも最初の入力元を書く）</summary>
    ControlChanged,

    /// <summary>攻撃予告が出た</summary>
    WarningStarted,

    /// <summary>攻撃予告が消えた（攻撃が出た・終わった）</summary>
    WarningEnded,

    /// <summary>技が実際に発動した</summary>
    ActionStarted,

    /// <summary>ダメージを受けた</summary>
    Damaged,

    /// <summary>回避状態で攻撃を受け、無効にした</summary>
    Avoided,

    /// <summary>ノックバックした</summary>
    KnockedBack,

    /// <summary>倒れた</summary>
    Died,
}
