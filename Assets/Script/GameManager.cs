using Cysharp.Threading.Tasks;
using System.Threading;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [SerializeField] MobContext enemyPrefab;
    [SerializeField] int enemyID = 101; // EnemyData.csv のID

    // ボス動作確認用。プレハブ未設定ならボスは生成しない
    [SerializeField] MobContext bossPrefab;
    [SerializeField] Vector3 bossSpawnPos;
    [SerializeField] int bossEnemyID = 201; // EnemyData.csv のID

    CancellationToken token;

    private void Start()
    {
        token = this.GetCancellationTokenOnDestroy();

        SpawnBoss();

        SpawnEnemyTask().Forget();
    }

    void SpawnBoss()
    {
        if (bossPrefab == null) return;

        EnemyData bossData = EnemyDataReader.Instance.GetEnemyData(bossEnemyID);
        if (bossData == null) return;

        MobContext ctx = Instantiate(bossPrefab, bossSpawnPos, Quaternion.identity);

        ctx.Initialize(bossData.CreateBattleCharaData());
    }

    async UniTaskVoid SpawnEnemyTask()
    {
        // マスターデータは不変なので、ループの外で1回だけ取得する
        EnemyData enemyData = EnemyDataReader.Instance.GetEnemyData(enemyID);
        if (enemyData == null) return;

        while (true)
        {
            await UniTask.Delay(2000, cancellationToken: token);

            Vector3 randomPos = new Vector3(0, 0, 0);

            MobContext ctx = Instantiate(enemyPrefab, randomPos, Quaternion.identity);

            ctx.Initialize(enemyData.CreateBattleCharaData());
        }
    }
}
