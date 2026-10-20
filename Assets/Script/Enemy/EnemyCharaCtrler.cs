using System;
using UniRx;
using UnityEngine;
using UnityEngine.AI;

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

        context._navMeshAgent.stoppingDistance = reach;
    }

    void GetRendererNotification()
    {
        
    }

    protected override void UpdateProcessing()
    {
        base.UpdateProcessing();

        // アクション中は入力を0として扱う（移動しない）
        if (!actable || currentAction != null) return;

        if (context.targetEnemy != null)
        {
            Vector3 targetPos = context.targetEnemy.transform.position;

            

            // 一定の距離より離れていたなら
            if ((context.targetEnemy.transform.position - this.transform.position).magnitude >= reach)
            {
                context._navMeshAgent.isStopped = false;

                // 目的地を操作対象キャラの位置に設定
                context._navMeshAgent.SetDestination(context.targetEnemy.transform.position);
            }
            else
            {
                context._navMeshAgent.ResetPath();
                context._navMeshAgent.velocity = Vector3.zero;
                context._navMeshAgent.isStopped = true;

                Debug.Log(context._navMeshAgent.velocity.magnitude);

                Vector2 dir = context._navMeshAgent.desiredVelocity;

                Action(0, dir);
            }

            context._animator.SetFloat("Move", context._navMeshAgent.velocity.magnitude);
            
        }

        // 移動後の位置をNavMeshに同期させる
        //context._navMeshAgent.nextPosition = transform.position;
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

