using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

/// <summary>
/// 直下の子オブジェクトの位置を生成位置として、指定のアイテムを定期的に生成する。
/// 1つの生成位置には1つまでしか生成せず、同時に存在できる数にも上限を設ける。
/// 上限に達している間は待機し、空きができてから生成間隔を数え始める
/// </summary>
public class ItemSpawner : MonoBehaviour
{
    [SerializeField] private PickupItem _itemPrefab;
    [SerializeField, Min(0f)] private float _spawnInterval = 10f;
    [SerializeField, Min(1)] private int _maxActiveCount = 1;

    private Transform[] _spawnPoints;
    private SpawnSlots _slots;

    // WaitUntil に毎回ラムダを渡すと割り当てが発生するのでキャッシュしておく
    private Func<bool> _canSpawn;

    private void Awake()
    {
        _spawnPoints = CollectSpawnPoints();
        _slots = new SpawnSlots(_spawnPoints.Length, _maxActiveCount);
        _canSpawn = () => _slots.CanSpawn;
    }

    private void Start()
    {
        if (!ValidateSetting()) return;
        SpawnLoop(destroyCancellationToken).Forget();
    }

    // 孫オブジェクトまで含めると、生成位置の目印に付けた装飾なども拾ってしまうため直下の子だけを使う
    private Transform[] CollectSpawnPoints()
    {
        Transform[] points = new Transform[transform.childCount];
        for (int i = 0; i < points.Length; i++)
        {
            points[i] = transform.GetChild(i);
        }
        return points;
    }

    private bool ValidateSetting()
    {
        if (_itemPrefab == null)
        {
            Debug.LogError($"{name}: 生成するアイテムのプレハブが設定されていません", this);
            return false;
        }
        if (_spawnPoints.Length == 0)
        {
            Debug.LogError($"{name}: 生成位置となる子オブジェクトがありません", this);
            return false;
        }
        if (_maxActiveCount > _spawnPoints.Length)
        {
            Debug.LogWarning($"{name}: 同時生成数の上限({_maxActiveCount})が生成位置の数({_spawnPoints.Length})を超えているため、生成位置の数が上限になります", this);
        }
        return true;
    }

    private async UniTaskVoid SpawnLoop(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            // 満杯の間はカウントを止め、空きができてから生成間隔を数え始める。
            // 開始時も空きがある状態なので、最初の生成は1間隔待ってからになる
            await UniTask.WaitUntil(_canSpawn, cancellationToken: token);
            await UniTask.Delay(TimeSpan.FromSeconds(_spawnInterval), cancellationToken: token);
            Spawn();
        }
    }

    private void Spawn()
    {
        if (!_slots.TryPickFreeSlot(out int index)) return;

        Transform point = _spawnPoints[index];

        // スポナーの子にすると、生成位置（直下の子）と区別できなくなるため親は付けない
        PickupItem item = Instantiate(_itemPrefab, point.position, point.rotation);
        _slots.Register(index, item);
    }
}
