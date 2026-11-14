using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 敵のマスターデータを保持し、ID から取り出せるようにする
/// </summary>
public class EnemyDataReader : MonoBehaviour
{
    [SerializeField] private TextAsset _enemyDataCsv; // Inspector で EnemyData.csv をセット

    private Dictionary<int, EnemyData> _enemyDataMaster = new();

    // 新規シングルトンだが、ActionDataReader と同じくマスターデータはどこからでも引けるようにしたいため、
    // ユーザーと相談のうえシングルトンにしている
    /// <summary>
    /// シーン内で唯一のインスタンス
    /// </summary>
    public static EnemyDataReader Instance { get; private set; }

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
        if (_enemyDataCsv == null)
        {
            Debug.LogError("EnemyData.csv が設定されていません。");
            return;
        }

        _enemyDataMaster = EnemyDataLoader.Load(_enemyDataCsv.text);
    }

    /// <summary>
    /// 指定した ID の敵データを取り出す。存在しない場合は null
    /// </summary>
    public EnemyData GetEnemyData(int id)
    {
        if (_enemyDataMaster.TryGetValue(id, out var data))
        {
            return data;
        }

        Debug.LogError($"ID: {id} の敵データが存在しません。");
        return null;
    }
}
