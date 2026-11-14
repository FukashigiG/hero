using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using UnityEngine;

/// <summary>
/// ボスの行動制御。
/// 技の選出 → 実行 → 技の終了（アニメーション終了・ノックバック等）を待つ → 少し待つ、を繰り返す
/// </summary>
public class BossEnemyCtrler : MobCtrler
{
    [Tooltip("技が終わってから次の技を選ぶまでの待ち時間（秒）")]
    [SerializeField] private float _actionInterval = 1f;

    [Tooltip("技を1回使うごとに加算するペナルティ。射程(m)に足して比べるため、大きいほど同じ技を連発しにくくなる")]
    [SerializeField] private float _penaltyPerUse = 3f;

    [Tooltip("1秒あたりに回復するペナルティ(m)")]
    [SerializeField] private float _penaltyRecoveryPerSecond = 1f;

    private BossActionSelector _selector;

    public override void Initialize(MobContext _context)
    {
        base.Initialize(_context);

        _selector = new BossActionSelector(actions, _penaltyPerUse, _penaltyRecoveryPerSecond);

        ActionLoopAsync(destroyCancellationToken).Forget();
    }

    protected override void Update()
    {
        base.Update();

        if (_selector == null) return;

        _selector.Tick(Time.deltaTime);
    }

    protected override void AfterAttackProcess(ActionData _actionData)
    {
        DamageWarningPublisher.Publish(this, transform.position, currentDir, _actionData);
    }

    private async UniTaskVoid ActionLoopAsync(CancellationToken token)
    {
        while (context._status.isAlive)
        {
            await UniTask.Delay(TimeSpan.FromSeconds(_actionInterval), cancellationToken: token);

            if (!context._status.isAlive) return;

            if (!TryExecuteNextAction()) continue;

            // ActRelease（アニメーション終了・ノックバック・死亡）で currentAction が null に戻る
            await UniTask.WaitUntil(() => currentAction == null, cancellationToken: token);
        }
    }

    // 技を選んで実行する。実行できなかった場合（ターゲットがいない、全技クールタイム中、行動不能など）は false
    private bool TryExecuteNextAction()
    {
        if (context.targetEnemy == null) return false;

        Vector3 toTarget = GetHorizontalVectorToTarget();

        int index = _selector.Select(toTarget.magnitude);
        if (index == BossActionSelector.NoAction) return false;

        // MobCtrler.Action は引数の向きではなく currentDir で技を出すため、先にターゲットへ向けておく
        if (toTarget != Vector3.zero) UpdateRotate(toTarget, true);

        Action(index, toTarget);

        // Action は発動できない条件だと何も言わずに戻るため、実際に技が始まったかで判定する
        if (currentAction == null) return false;

        _selector.NotifyUsed(index);
        return true;
    }

    private Vector3 GetHorizontalVectorToTarget()
    {
        Vector3 toTarget = context.targetEnemy.transform.position - transform.position;
        toTarget.y = 0f;
        return toTarget;
    }
}
