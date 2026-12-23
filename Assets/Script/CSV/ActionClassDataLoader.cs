using System.Collections.Generic;
using System;

public static class ActionClassDataLoader
{
    private static readonly Dictionary<string, ActionUsageType> D_UsageType = new()
    {
        {"Normal", ActionUsageType.Normal},
        {"Charge", ActionUsageType.Charge},
        {"Press", ActionUsageType.Press}
    };

    // ChargeCancellable・KnockBack・SuperArmor の TRUE/FALSE 変換で共用する
    private static readonly Dictionary<string, bool> D_ChargeCancellable = new()
    {
        {"true", true},
        {"TRUE", true},
        {"false", false},
        {"FALSE", false}
    };

    private static readonly Dictionary<string, ActionShapeType> D_ShapeType = new()
    {
        {"None", ActionShapeType.None},
        {"Box", ActionShapeType.Box},
        {"Circle", ActionShapeType.Circle}
    };

    private static readonly Dictionary<string, ActionAiRole> D_AiRole = new()
    {
        {"None", ActionAiRole.None},
        {"Evade", ActionAiRole.Evade},
        {"Attack", ActionAiRole.Attack}
    };

    public static Dictionary<int, ActionClassData> Load(string csvTxt)
    {
        var result = new Dictionary<int, ActionClassData>();

        string[] lines = CSVParserHelper.GetLines(csvTxt);

        // 0行目はヘッダーなので i = 1 からスタート
        for (int i = 1; i < lines.Length; i++)
        {
            string[] values = lines[i].Split(',');

            if (values.Length < 10) continue; // 列数が足りない場合はスキップ

            int id = int.Parse(values[1]);

            ActionClassData classData = new ActionClassData
            (
                _id: id,
                _animID: values[2],
                _combo: int.Parse(values[3]),
                _type: D_UsageType[values[4]],
                _chargeCancellable: D_ChargeCancellable[values[5]],
                _shape: D_ShapeType[values[6]],
                _knockBack: D_ChargeCancellable[values[7]],
                _superArmor: D_ChargeCancellable[values[8]],
                _aiRole: D_AiRole[values[9]]

            );

            // 辞書に追加
            result[id] = classData;
        }

        return result;
    }
}
