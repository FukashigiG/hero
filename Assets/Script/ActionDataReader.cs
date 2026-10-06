using System;
using System.Collections.Generic;
using UnityEngine;

public class ActionDataReader : MonoBehaviour
{
    [SerializeField] private TextAsset csv_ActionData; // InspectorでCSVファイルをセット
    [SerializeField] private TextAsset csv_ActionClassData; // InspectorでCSVファイルをセット

    // IDをキーにして検索できるようにDictionaryで保持
    private Dictionary<int, ActionData> actionDataMaster = new();
    private Dictionary<int, ActionClassData> actionClassDataMaster = new();

    private static readonly Dictionary<string, ActionUsageType> D_UsageType = new()
    {
        {"Normal", ActionUsageType.Normal},
        {"Charge", ActionUsageType.Charge},
        {"Press", ActionUsageType.Press}
    };

    public static ActionDataReader Instanse;

    private void Awake()
    {
        if( Instanse == null )
        {
            Instanse = this;
        }
        else
        {
            Destroy(this.gameObject);
        }

        LoadCSV_ActionClassData();
        LoadCSV_ActionData();
    }


    private void LoadCSV_ActionClassData()
    {
        if (csv_ActionClassData == null) return;

        // 改行コードで1行ずつ分割
        string[] lines = csv_ActionClassData.text.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries);

        // 0行目はヘッダーなので i = 1 からスタート
        for (int i = 1; i < lines.Length; i++)
        {
            string[] values = lines[i].Split(',');

            if (values.Length < 4) continue; // 列数が足りない場合はスキップ

            ActionClassData classData = new ActionClassData
            (
                _id: int.Parse(values[1]),
                _combo: int.Parse(values[2]),
                _type : D_UsageType[values[3]]
            );

            // マスターデータとして保持
            actionClassDataMaster.Add(classData.ID, classData);
        }
    }


    private void LoadCSV_ActionData()
    {
        if (csv_ActionData == null) return;

        // 改行コードで1行ずつ分割
        string[] lines = csv_ActionData.text.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries);

        // 0行目はヘッダーなので i = 1 からスタート
        for (int i = 1; i < lines.Length; i++)
        {
            string[] values = lines[i].Split(',');

            if (values.Length < 6) continue; // 列数が足りない場合はスキップ

            ActionData data = new ActionData
            (
                _id : int.Parse(values[0]),
                _name : values[1],
                _classData : GetClassData(int.Parse(values[2])),
                _power : int.Parse(values[3]),
                _reach :  float.Parse(values[4]),
                _coolTime :  float.Parse(values[5])
            );

            // マスターデータとして保持
            actionDataMaster.Add(data.ID, data);
        }
    }

    ActionClassData GetClassData(int _id)
    {
        if(actionClassDataMaster.TryGetValue(_id, out var data))
        {
            return data;
        }

        return null;
    }

    // 指定したIDのデータを取り出すメソッド
    public ActionData GetActionData(int id)
    {
        if (actionDataMaster.TryGetValue(id, out var data))
        {
            // マスターデータ内の物を元に新規作成したものを渡す　一応
            return new ActionData(data);
        }
        Debug.LogError($"ID: {id} の技データが存在しません。");
        return null;
    }
}