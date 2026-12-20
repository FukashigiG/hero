using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using UniRx;
using UnityEngine;

/// <summary>
/// バトルの進行管理。開始時にボスを1体出現させ、そのボスを倒したらゲームクリアとする
/// </summary>
public class GameManager : MonoBehaviour
{
    [SerializeField] MobContext bossPrefab;
    [SerializeField] Vector3 bossSpawnPos;
    [SerializeField] int bossEnemyID = 301; // BossData.csv のID

    CancellationToken token;

    /// <summary>
    /// 出現中のボス。出現前は null。
    /// 味方の状況観測（BattleSituationObserver）がボスを知るために使う
    /// </summary>
    public IReadOnlyReactiveProperty<MobContext> Boss => boss;
    ReactiveProperty<MobContext> boss = new ReactiveProperty<MobContext>();

    /// <summary>
    /// BossData.csv 上での出現させるボスの ID
    /// </summary>
    public int BossEnemyID => bossEnemyID;

    /// <summary>
    /// ゲームクリアしたときに1回だけ通知する。プレイログの記録（PlayLogSession）が記録を締めるために使う
    /// </summary>
    public IObservable<Unit> GameCleared => gameCleared;
    Subject<Unit> gameCleared = new Subject<Unit>();

    private void Start()
    {
        token = this.GetCancellationTokenOnDestroy();

        boss.AddTo(this);
        gameCleared.AddTo(this);

        MobContext spawned = SpawnBoss();
        if (spawned == null) return;

        boss.Value = spawned;

        WaitBossDefeatAsync(spawned, token).Forget();
    }

    MobContext SpawnBoss()
    {
        // ボスがいないとクリア条件が成立しないため、設定漏れはエラーとして知らせる
        if (bossPrefab == null)
        {
            Debug.LogError("GameManager: bossPrefab が設定されていません");
            return null;
        }

        BossData bossData = BossDataReader.Instance.GetBossData(bossEnemyID);
        if (bossData == null)
        {
            Debug.LogError($"GameManager: BossData.csv に ID {bossEnemyID} が見つかりません");
            return null;
        }

        MobContext ctx = Instantiate(bossPrefab, bossSpawnPos, Quaternion.identity);

        ctx.Initialize(bossData.CreateBattleCharaData());

        return ctx;
    }

    async UniTaskVoid WaitBossDefeatAsync(MobContext boss, CancellationToken cancellationToken)
    {
        // 死亡通知は1回だけ待てばよいので、購読ではなく UniTask で待つ
        await boss._status.onDie.ToUniTask(useFirstValue: true, cancellationToken: cancellationToken);

        OnGameClear();
    }

    // クリア時の処理はここに集約する（演出・UI・シーン遷移などは今後ここに追加する）
    void OnGameClear()
    {
        Debug.Log("ゲームクリア");

        gameCleared.OnNext(Unit.Default);
    }
}
