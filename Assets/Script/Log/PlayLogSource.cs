/// <summary>
/// ログの source 列に書く入力元の名前。集計側（Analysis/）はこの文字列で人間と AI を分ける
/// </summary>
public static class PlayLogSource
{
    public const string Human = "Human";
    public const string AI = "AI";

    /// <summary>
    /// 人間が操作しているかどうかから source 列の値を返す
    /// </summary>
    public static string Of(bool isHumanControlled)
    {
        return isHumanControlled ? Human : AI;
    }
}
