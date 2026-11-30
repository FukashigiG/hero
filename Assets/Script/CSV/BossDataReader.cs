using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ボスのマスターデータを保持し、ID から取り出せるようにする
/// </summary>
public class BossDataReader : MonoBehaviour
{
    [SerializeField] private TextAsset _bossDataCsv; // Inspector で BossData.csv をセット

    private Dictionary<int, BossData> _bossDataMaster = new();

    // 旧 EnemyDataReader をユーザーと相談のうえ分割したもの。
    // ActionDataReader と同じくマスターデータはどこからでも引けるようにしたいため、シングルトンにしている
    /// <summary>
    /// シーン内で唯一のインスタンス
    /// </summary>
    public static BossDataReader Instance { get; private set; }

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
        if (_bossDataCsv == null)
        {
            Debug.LogError("BossData.csv が設定されていません。");
            return;
        }

        _bossDataMaster = BossDataLoader.Load(_bossDataCsv.text);
    }

    /// <summary>
    /// 指定した ID のボスデータを取り出す。存在しない場合は null
    /// </summary>
    public BossData GetBossData(int id)
    {
        if (_bossDataMaster.TryGetValue(id, out var data))
        {
            return data;
        }

        Debug.LogError($"ID: {id} のボスデータが存在しません。");
        return null;
    }
}
