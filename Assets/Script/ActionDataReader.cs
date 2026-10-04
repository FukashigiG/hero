using System;
using System.Collections.Generic;
using UnityEngine;

public class ActionDataReader : MonoBehaviour
{
    [SerializeField] private TextAsset csvFile; // InspectorでCSVファイルをセット

    // IDをキーにして検索できるようにDictionaryで保持
    private Dictionary<int, ActionData> actionDataMaster = new();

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

        LoadCSV();
    }

    private void LoadCSV()
    {
        if (csvFile == null) return;

        // 改行コードで1行ずつ分割
        string[] lines = csvFile.text.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries);

        // 0行目はヘッダーなので i = 1 からスタート
        for (int i = 1; i < lines.Length; i++)
        {
            string[] values = lines[i].Split(',');

            if (values.Length < 6) continue; // 列数が足りない場合はスキップ

            ActionData data = new ActionData
            (
                _id : int.Parse(values[0]),
                _name : values[1],
                _typeId : int.Parse(values[2]),
                _power : int.Parse(values[3]),
                _reach :  float.Parse(values[4]),
                _coolTime :  float.Parse(values[5]),
                _combo : int.Parse(values[6])
            );

            // マスターデータとして保持
            actionDataMaster.Add(data.ID, data);
        }

        Debug.Log($"技データを {actionDataMaster.Count} 件読み込みました。");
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