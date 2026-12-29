using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using UnityEngine;

/// <summary>
/// ボスの行動制御。
/// 狙う相手の選出 → 技の選出 → (射程外なら)射程内まで接近 → 実行 → 技の終了（アニメーション終了・ノックバック等）を待つ → 少し待つ、を繰り返す
/// </summary>
public class BossEnemyCtrler : MobCtrler
{
    [Tooltip("技が終わってから次の技を選ぶまでの待ち時間（秒）")]
    [SerializeField] private float _actionInterval = 1f;

    // 射程ぎりぎりで止まると、技が出るまでにターゲットが少し動くだけで外れるため、射程より内側まで寄る
    [Tooltip("接近時、技の射程からこの距離(m)だけ内側まで寄ってから技を出す")]
    [SerializeField] private float _approachMargin = 0.5f;

    // ターゲットが逃げ続けると永遠に追いかけてしまうため、上限を設けて選び直させる
    [Tooltip("接近を諦めて技を選び直すまでの時間（秒）")]
    [SerializeField] private float _approachTimeout = 5f;

    [Tooltip("技を1回使うごとに加算するペナルティ。射程(m)に足して比べるため、大きいほど同じ技を連発しにくくなる")]
    [SerializeField] private float _penaltyPerUse = 3f;

    [Tooltip("1秒あたりに回復するペナルティ(m)")]
    [SerializeField] private float _penaltyRecoveryPerSecond = 1f;

    [Tooltip("一番近い味方以外を狙う確率。0 なら常に一番近い味方を狙う")]
    [Range(0f, 1f)]
    [SerializeField] private float _otherTargetChance = 0.3f;

    private BossActionSelector _selector;
    private BossTargetSelector _targetSelector;

    public override void Initialize(MobContext _context)
    {
        base.Initialize(_context);

        _selector = new BossActionSelector(actions, _penaltyPerUse, _penaltyRecoveryPerSecond);
        _targetSelector = new BossTargetSelector(PlayerContext.Instance.partyMembers, _otherTargetChance);

        ActionLoopAsync(destroyCancellationToken).Forget();
    }

    protected override void Update()
    {
        base.Update();

        if (_selector == null) return;

        _selector.Tick(Time.deltaTime);

        // NavMeshAgent は updatePosition = false のため、CharacterController で動いた位置を同期させる
        context._navMeshAgent.nextPosition = transform.position;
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

            // ノックバック中に技を選ぶと、実行はされなくてもターゲットへの旋回だけ起きてしまうため、復帰を待つ
            await UniTask.WaitUntil(() => isActable || !context._status.isAlive, cancellationToken: token);

            if (!context._status.isAlive) return;

            if (!await TryExecuteNextActionAsync(token)) continue;

            // ActRelease（アニメーション終了・ノックバック・死亡）で currentAction が null に戻る
            await UniTask.WaitUntil(() => currentAction == null, cancellationToken: token);
        }
    }

    // 狙う相手と技を選び、射程外なら接近してから実行する。
    // 実行できなかった場合（ターゲットがいない、全技クールタイム中、接近失敗、行動不能など）は false
    private async UniTask<bool> TryExecuteNextActionAsync(CancellationToken token)
    {
        // 最初の相手は MobCtrler の探索が見つける。味方が近づくまで戦闘を始めないよう、それまでは選ばない
        if (context.targetEnemy == null) return false;

        MobContext target = _targetSelector.Select(transform.position);
        if (target == null) return false;

        // 技の向きは targetEnemy から決まるため、選んだ相手に差し替えておく
        context.targetEnemy = target;

        int index = _selector.Select(GetHorizontalVectorTo(target).magnitude);
        if (index == BossActionSelector.NoAction) return false;

        float stopDistance = Mathf.Max(actions[index].actionData.Reach - _approachMargin, 0f);
        if (!await ApproachAsync(target, stopDistance, token)) return false;

        // 接近で位置が変わっているため、方向は接近後に取り直す
        Vector3 toTarget = GetHorizontalVectorTo(target);

        // MobCtrler.Action は引数の向きではなく currentDir で技を出すため、先にターゲットへ向けておく
        if (toTarget != Vector3.zero) UpdateRotate(toTarget, true);

        Action(index, toTarget);

        // Action は発動できない条件だと何も言わずに戻るため、実際に技が始まったかで判定する
        if (currentAction == null) return false;

        _selector.NotifyUsed(index);
        return true;
    }

    // ターゲットとの水平距離が stopDistance 以下になるまで近づく。
    // 届いたら true。ターゲットの消失・変更・死亡、自身の死亡、ノックバック、時間切れの場合は false
    private async UniTask<bool> ApproachAsync(MobContext target, float stopDistance, CancellationToken token)
    {
        float elapsed = 0f;

        try
        {
            while (true)
            {
                if (!IsCurrentTarget(target) || !context._status.isAlive) return false;

                // 倒れた相手を攻撃しないよう中断し、狙う相手から選び直す
                if (!target._status.isAlive) return false;

                // 接近中にノックバックされた場合、そのまま技の実行（旋回）へ進まないよう中断する
                if (!isActable) return false;

                if (GetHorizontalVectorTo(target).magnitude <= stopDistance) return true;

                if (elapsed >= _approachTimeout) return false;

                SetInputVector(GetChaseDirection(target));

                await UniTask.Yield(PlayerLoopTiming.Update, token);
                elapsed += Time.deltaTime;
            }
        }
        finally
        {
            // 接近をどう終えても、入力が残って歩き続けないように止める
            SetInputVector(Vector3.zero);
        }
    }

    // 破棄済みのターゲットは自身と == で一致してしまうため、null 判定も併せて行う
    private bool IsCurrentTarget(MobContext target)
    {
        return target != null && context.targetEnemy == target;
    }

    private Vector3 GetChaseDirection(MobContext target)
    {
        context._navMeshAgent.SetDestination(target.transform.position);
        return context._navMeshAgent.desiredVelocity;
    }

    private Vector3 GetHorizontalVectorTo(MobContext target)
    {
        Vector3 toTarget = target.transform.position - transform.position;
        toTarget.y = 0f;
        return toTarget;
    }
}
