using Cysharp.Threading.Tasks;
using System.Threading;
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

    private void Start()
    {
        token = this.GetCancellationTokenOnDestroy();

        MobContext boss = SpawnBoss();
        if (boss == null) return;

        WaitBossDefeatAsync(boss, token).Forget();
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
    }
}
