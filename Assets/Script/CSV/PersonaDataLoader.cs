using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>
/// Analysis/build_model.py が書き出した PersonaXxx.csv を読み込み、参加者ごとの癖にまとめる
/// </summary>
public static class PersonaDataLoader
{
    private const int PersonaColumnCount = 6;
    private const int BossActionColumnCount = 7;
    private const int AttackChoiceColumnCount = 7;

    // PersonaTimingData.csv の分位点（P0～P100）が始まる列
    private const int FirstQuantileColumn = 4;
    private const int QuantileCount = 11;

    /// <summary>
    /// 4つの CSV テキストから、癖の一覧を ID 順（PersonaData.csv の並び順）に作成する
    /// </summary>
    public static List<PersonaProfile> Load(string personaCsv, string bossActionCsv, string attackChoiceCsv, string timingCsv)
    {
        var personas = new List<PersonaProfile>();
        var byId = new Dictionary<int, PersonaProfile>();

        LoadPersonas(personaCsv, personas, byId);
        LoadBossActionRates(bossActionCsv, byId);
        LoadAttackShares(attackChoiceCsv, byId);
        LoadTimings(timingCsv, byId);

        return personas;
    }

    private static void LoadPersonas(string personaCsv, List<PersonaProfile> personas, Dictionary<int, PersonaProfile> byId)
    {
        foreach (string[] values in ReadRows(personaCsv, PersonaColumnCount))
        {
            var persona = new PersonaProfile(
                ParseInt(values[0]), values[1], ParseInt(values[2]),
                ParseFloat(values[3]), ParseFloat(values[4]), ParseFloat(values[5]));
            personas.Add(persona);
            byId[persona.Id] = persona;
        }
    }

    private static void LoadBossActionRates(string bossActionCsv, Dictionary<int, PersonaProfile> byId)
    {
        foreach (string[] values in ReadRows(bossActionCsv, BossActionColumnCount))
        {
            if (!TryFindPersona(byId, values[0], out PersonaProfile persona)) continue;

            // values[4] と values[6] は元になった件数で、ゲームでは使わない
            var rates = new PersonaBossActionRates(ParseFloat(values[2]), ParseFloat(values[3]), ParseFloat(values[5]));
            persona.SetBossActionRates(ParseInt(values[1]), rates);
        }
    }

    private static void LoadAttackShares(string attackChoiceCsv, Dictionary<int, PersonaProfile> byId)
    {
        foreach (string[] values in ReadRows(attackChoiceCsv, AttackChoiceColumnCount))
        {
            if (!TryFindPersona(byId, values[0], out PersonaProfile persona)) continue;

            if (!Enum.TryParse(values[1], out AttackDistanceBand band))
            {
                Debug.LogError($"PersonaAttackChoiceData.csv の DistanceBand「{values[1]}」は AttackDistanceBand にありません。");
                continue;
            }

            bool isBossActing = ParseInt(values[2]) != 0;
            bool isMainReady = ParseInt(values[3]) != 0;
            persona.SetAttackShare(band, isBossActing, isMainReady, ParseInt(values[4]), ParseFloat(values[5]));
        }
    }

    private static void LoadTimings(string timingCsv, Dictionary<int, PersonaProfile> byId)
    {
        foreach (string[] values in ReadRows(timingCsv, FirstQuantileColumn + QuantileCount))
        {
            if (!TryFindPersona(byId, values[0], out PersonaProfile persona)) continue;

            if (!Enum.TryParse(values[1], out PersonaTimingKind kind))
            {
                Debug.LogError($"PersonaTimingData.csv の Kind「{values[1]}」は PersonaTimingKind にありません。");
                continue;
            }

            persona.SetTiming(kind, ParseInt(values[2]), new QuantileCurve(ParseQuantiles(values)));
        }
    }

    private static IEnumerable<string[]> ReadRows(string csvTxt, int columnCount)
    {
        string[] lines = CSVParserHelper.GetLines(csvTxt);

        // 0行目はヘッダーなので i = 1 からスタート
        for (int i = 1; i < lines.Length; i++)
        {
            string[] values = lines[i].Split(',');

            if (values.Length < columnCount) continue; // 列数が足りない場合はスキップ

            yield return values;
        }
    }

    // 作り直した CSV の一部だけを差し替えた場合に気づけるよう、知らない ID はエラーにする
    private static bool TryFindPersona(Dictionary<int, PersonaProfile> byId, string idText, out PersonaProfile persona)
    {
        if (byId.TryGetValue(ParseInt(idText), out persona)) return true;

        Debug.LogError($"ID: {idText} の癖が PersonaData.csv にありません。");
        return false;
    }

    private static float[] ParseQuantiles(string[] values)
    {
        var quantiles = new float[QuantileCount];

        for (int i = 0; i < QuantileCount; i++)
        {
            quantiles[i] = ParseFloat(values[FirstQuantileColumn + i]);
        }

        return quantiles;
    }

    private static int ParseInt(string text)
    {
        return int.Parse(text, CultureInfo.InvariantCulture);
    }

    private static float ParseFloat(string text)
    {
        return float.Parse(text, CultureInfo.InvariantCulture);
    }
}
