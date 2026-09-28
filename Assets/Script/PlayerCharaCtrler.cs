using UnityEngine;

public class PlayerCharaCtrler : MobCtrler
{
    public bool controledByPlayer = false;

    // 仮
    [SerializeField] PlayerCtrler ctrlerler;

    protected override void Update()
    {
        base.Update();

        if (! controledByPlayer)
        {
            if((ctrlerler.controlTarget.transform.position - this.transform.position).magnitude <= 4f) return;

            // 目的地を操作対象キャラの位置に設定
            context._navMeshAgent.SetDestination(ctrlerler.controlTarget.transform.position);

            // 進みたい方向を取得
            targetDir = context._navMeshAgent.desiredVelocity;
            targetDir.y = 0f;
        }

        

        // 動かす
        Move(targetDir);

        // 移動後の位置をNavMeshに同期させる
        context._navMeshAgent.nextPosition = transform.position;
    }
}
