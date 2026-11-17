using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 味方キャラ・ザコ敵のマスターデータを保持し、ID から取り出せるようにする
/// </summary>
public class CharaDataReader : MonoBehaviour
{
    [SerializeField] private TextAsset _charaDataCsv; // Inspector で CharaData.csv をセット

    private Dictionary<int, CharaData> _charaDataMaster = new();

    // 旧 EnemyDataReader をユーザーと相談のうえ分割したもの。
    // ActionDataReader と同じくマスターデータはどこからでも引けるようにしたいため、シングルトンにしている
    /// <summary>
    /// シーン内で唯一のインスタンス
    /// </summary>
    public static CharaDataReader Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        LoadAllData();
    }

    private void OnDestroy()
    {
        // 破棄済みのインスタンスを参照し続けないようにする
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void LoadAllData()
    {
        if (_charaDataCsv == null)
        {
            Debug.LogError("CharaData.csv が設定されていません。");
            return;
        }

        _charaDataMaster = CharaDataLoader.Load(_charaDataCsv.text);
    }

    /// <summary>
    /// 指定した ID のキャラデータを取り出す。存在しない場合は null
    /// </summary>
    public CharaData GetCharaData(int id)
    {
        if (_charaDataMaster.TryGetValue(id, out var data))
        {
            return data;
        }

        Debug.LogError($"ID: {id} のキャラデータが存在しません。");
        return null;
    }
}
