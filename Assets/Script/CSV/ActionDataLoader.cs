using System.Collections.Generic;
using System;

public static class ActionDataLoader
{
    public static Dictionary<int, ActionData> Load
        (
            string csvTxt,
            IReadOnlyDictionary<int, ActionClassData> classDataMaster
        )
    {
        var result = new Dictionary<int, ActionData>();

        string[] lines = CSVParserHelper.GetLines(csvTxt);

        // 0行目はヘッダーなので i = 1 からスタート
        for (int i = 1; i < lines.Length; i++)
        {
            string[] values = lines[i].Split(',');

            if (values.Length < 6) continue; // 列数が足りない場合はスキップ

            int classID = int.Parse(values[2]);
            classDataMaster.TryGetValue(classID, out var classData);

            int id = int.Parse(values[0]);

            ActionData data = new ActionData
            (
                _id: id,
                _name: values[1],
                _classData: classData,
                _power: int.Parse(values[3]),
                _reach: float.Parse(values[4]),
                _coolTime: float.Parse(values[5])
            );

            // マスターデータとして保持
            result[id] = data;
        }

        return result;
    }
}
