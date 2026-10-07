using System;
using System.Collections.Generic;
using UnityEngine;

public class ActionDataReader : MonoBehaviour
{
    [SerializeField] private TextAsset csv_ActionData; // InspectorでCSVファイルをセット
    [SerializeField] private TextAsset csv_ActionClassData; // InspectorでCSVファイルをセット

    private Dictionary<int, ActionData> actionDataMaster = new();
    private Dictionary<int, ActionClassData> actionClassDataMaster = new();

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
            return;
        }

        LoadAllData();
    }


    void LoadAllData()
    {
        if (csv_ActionClassData != null)
        {
            actionClassDataMaster = ActionClassDataLoader.Load(csv_ActionClassData.text);
        }

        if (csv_ActionData != null)
        {
            actionDataMaster = ActionDataLoader.Load(csv_ActionData.text, actionClassDataMaster);
        }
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