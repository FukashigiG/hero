using System.Collections.Generic;

/// <summary>
/// EnemyData.csv を読み込んで敵のマスターデータを作成する
/// </summary>
public static class EnemyDataLoader
{
    private const int ColumnCount = 6;

    // CSV はカンマで単純分割しているため、1セル内の複数の技 ID は別の文字で区切る
    private const char ActionIdSeparator = '/';

    /// <summary>
    /// CSV テキストから敵 ID をキーにした辞書を作成する
    /// </summary>
    public static Dictionary<int, EnemyData> Load(string csvTxt)
    {
        var result = new Dictionary<int, EnemyData>();

        string[] lines = CSVParserHelper.GetLines(csvTxt);

        // 0行目はヘッダーなので i = 1 からスタート
        for (int i = 1; i < lines.Length; i++)
        {
            string[] values = lines[i].Split(',');

            if (values.Length < ColumnCount) continue; // 列数が足りない場合はスキップ

            EnemyData data = ParseLine(values);
            result[data.Id] = data;
        }

        return result;
    }

    private static EnemyData ParseLine(string[] values)
    {
        return new EnemyData
        (
            id: int.Parse(values[0]),
            name: values[1],
            hp: int.Parse(values[2]),
            power: int.Parse(values[3]),
            defense: int.Parse(values[4]),
            actionIds: ParseActionIds(values[5])
        );
    }

    private static int[] ParseActionIds(string cell)
    {
        string[] idTexts = cell.Split(ActionIdSeparator);
        var ids = new int[idTexts.Length];

        for (int i = 0; i < idTexts.Length; i++)
        {
            ids[i] = int.Parse(idTexts[i]);
        }

        return ids;
    }
}
