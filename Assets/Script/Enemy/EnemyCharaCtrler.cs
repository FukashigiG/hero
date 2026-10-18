using System;
using UniRx;
using UnityEngine;

public class EnemyCharaCtrler : MobCtrler
{
    float reach;

    // アクションを行う通知
    // ActionBaseの部分は
    public static IObservable<(MobContext actor, ActionBase action, Vector3 dir)> OnAction => subject_OnAction;
    static Subject<(MobContext actor, ActionBase action, Vector3 dir)> subject_OnAction = new();

    public override void Initialize(MobContext _context)
    {
        base.Initialize(_context);

        _context._rendererEventer.onVisible.Subscribe(x => GetRendererNotification()).AddTo(this);

        reach = actions[0].actionData.Reach;
    }

    void GetRendererNotification()
    {
        
    }

    protected override void Update()
    {
        if (context == null) return;

        if (context.targetEnemy != null)
        {
            Vector3 targetPos = context.targetEnemy.transform.position;

            // 目的地を操作対象キャラの位置に設定
            context._navMeshAgent.SetDestination(context.targetEnemy.transform.position);

            Vector3 dir = Vector3.zero;

            // 一定の距離より離れていたなら
            if ((context.targetEnemy.transform.position - this.transform.position).magnitude >= reach)
            {
                // 進みたい方向を取得
                dir = context._navMeshAgent.desiredVelocity;
                dir.y = 0f;
                dir = dir.normalized; // y成分を消した上で正規化
            }
            else
            {
                Action(0, dir);
            }

            // 移動方向をセット
            SetInputVector(dir);
        }

        base.Update();

        // 移動後の位置をNavMeshに同期させる
        context._navMeshAgent.nextPosition = transform.position;
    }

    protected override void AfterAttackProcess()
    {
        subject_OnAction.OnNext((context, currentAction, currentDir));
    }   

    protected override void Die()
    {
        base.Die();

        // 死亡アニメーション再生
        context._animator.Play("Die");

        // オブジェクト破棄
        Destroy(this.gameObject, 1f);
    }
}

