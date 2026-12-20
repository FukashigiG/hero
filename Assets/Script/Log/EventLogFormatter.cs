using System;

/// <summary>
/// events.csv の列の並びを決め、イベント1つを1行に書く。
/// イベントの種類ごとに使う列が違うため、使わない列は空にして全行の列数を揃える
/// </summary>
public static class EventLogFormatter
{
    /// <summary>
    /// events.csv のヘッダー
    /// </summary>
    public const string Header =
        "time,frame,chara_id,type,source"
        + ",warning_id,in_area,shape,origin_x,origin_z,dir_x,dir_z,reach,width"
        + ",action_index,action_id"
        + ",amount";

    // 列のまとまりごとの数。ヘッダーを変えたらここも合わせる
    private const int WarningColumnCount = 9;
    private const int ActionColumnCount = 2;
    private const int AmountColumnCount = 1;

    // enum の ToString は呼ぶたびに文字列を作るため、名前を先に引いておく（値は 0 からの連番）
    private static readonly string[] TypeNames = Enum.GetNames(typeof(PlayLogEventType));

    /// <summary>
    /// 予告や技などの付加情報を持たないイベントを書く（ControlChanged / Avoided / KnockedBack / Died）
    /// </summary>
    public static void WriteSimple(CsvLogWriter writer, PlayLogEventType type, float time, int frame, int charaId, string source)
    {
        WriteHead(writer, type, time, frame, charaId, source);
        AddEmpty(writer, WarningColumnCount + ActionColumnCount + AmountColumnCount);
        writer.EndRow();
    }

    /// <summary>
    /// 攻撃予告が出たイベントを書く
    /// </summary>
    /// <param name="isSelfInArea">予告が出た時点で自分が範囲に入っていたか</param>
    public static void WriteWarningStarted(CsvLogWriter writer, float time, int frame, int charaId, string source, WarningState warning, bool isSelfInArea)
    {
        WarningArea area = warning.Area;

        WriteHead(writer, PlayLogEventType.WarningStarted, time, frame, charaId, source);
        writer.Add(warning.Id).Add(isSelfInArea).Add(area.Shape.ToString())
            .Add(area.Origin.x).Add(area.Origin.z)
            .Add(area.Forward.x).Add(area.Forward.z)
            .Add(area.Reach).Add(area.Width);
        AddEmpty(writer, ActionColumnCount + AmountColumnCount);
        writer.EndRow();
    }

    /// <summary>
    /// 攻撃予告が消えたイベントを書く
    /// </summary>
    public static void WriteWarningEnded(CsvLogWriter writer, float time, int frame, int charaId, string source, int warningId)
    {
        WriteHead(writer, PlayLogEventType.WarningEnded, time, frame, charaId, source);
        writer.Add(warningId);
        AddEmpty(writer, WarningColumnCount - 1 + ActionColumnCount + AmountColumnCount);
        writer.EndRow();
    }

    /// <summary>
    /// 技が発動したイベントを書く
    /// </summary>
    /// <param name="actionIndex">actions のインデックス（A/B/X/Y = 0～3）</param>
    /// <param name="actionId">ActionData.csv の技 ID</param>
    public static void WriteActionStarted(CsvLogWriter writer, float time, int frame, int charaId, string source, int actionIndex, int actionId)
    {
        WriteHead(writer, PlayLogEventType.ActionStarted, time, frame, charaId, source);
        AddEmpty(writer, WarningColumnCount);
        writer.Add(actionIndex).Add(actionId);
        AddEmpty(writer, AmountColumnCount);
        writer.EndRow();
    }

    /// <summary>
    /// ダメージを受けたイベントを書く
    /// </summary>
    public static void WriteDamaged(CsvLogWriter writer, float time, int frame, int charaId, string source, int amount)
    {
        WriteHead(writer, PlayLogEventType.Damaged, time, frame, charaId, source);
        AddEmpty(writer, WarningColumnCount + ActionColumnCount);
        writer.Add(amount);
        writer.EndRow();
    }

    private static void WriteHead(CsvLogWriter writer, PlayLogEventType type, float time, int frame, int charaId, string source)
    {
        writer.Add(time).Add(frame).Add(charaId).Add(TypeNames[(int)type]).Add(source);
    }

    private static void AddEmpty(CsvLogWriter writer, int count)
    {
        for (int i = 0; i < count; i++)
        {
            writer.AddEmpty();
        }
    }
}
