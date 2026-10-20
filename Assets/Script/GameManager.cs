using Cysharp.Threading.Tasks;
using System.Threading;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [SerializeField] MobContext enemyPrefab;

    CancellationToken token;

    private void Start()
    {
        token = this.GetCancellationTokenOnDestroy();

        SpawnEnemyTask().Forget();
    }

    async UniTaskVoid SpawnEnemyTask()
    {
        while (true)
        {
            await UniTask.Delay(2000, cancellationToken: token);

            Vector3 randomPos = new Vector3(0, 0, 0);

            MobContext ctx = Instantiate(enemyPrefab, randomPos, Quaternion.identity);

            BattleCharaData d = new BattleCharaData(46, 8, 8, 107, 8);

            ctx.Initialize(d);
        }
    }
}
