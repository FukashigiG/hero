using System.Collections.Generic;

/// <summary>
/// CharaData.csv を読み込んで味方キャラ・ザコ敵のマスターデータを作成する
/// </summary>
public static class CharaDataLoader
{
    private const int ColumnCount = 6;

    // CSV はカンマで単純分割しているため、1セル内の複数の技 ID は別の文字で区切る
    private const char ActionIdSeparator = '/';

    /// <summary>
    /// CSV テキストからキャラ ID をキーにした辞書を作成する
    /// </summary>
    public static Dictionary<int, CharaData> Load(string csvTxt)
    {
        var result = new Dictionary<int, CharaData>();

        string[] lines = CSVParserHelper.GetLines(csvTxt);

        // 0行目はヘッダーなので i = 1 からスタート
        for (int i = 1; i < lines.Length; i++)
        {
            string[] values = lines[i].Split(',');

            if (values.Length < ColumnCount) continue; // 列数が足りない場合はスキップ

            CharaData data = ParseLine(values);
            result[data.Id] = data;
        }

        return result;
    }

    private static CharaData ParseLine(string[] values)
    {
        return new CharaData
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
