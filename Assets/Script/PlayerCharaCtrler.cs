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
            // 目的地を操作対象キャラの位置に設定
            context._navMeshAgent.SetDestination(ctrlerler.controlTarget.transform.position);

            Vector3 dir = Vector3.zero;

            // 一定の距離より離れていたなら
            if ((ctrlerler.controlTarget.transform.position - this.transform.position).magnitude >= 4f)
            {
                // 進みたい方向を取得
                dir= context._navMeshAgent.desiredVelocity;
                dir.y = 0f;
                dir = dir.normalized; // y成分を消した上で正規化
            }

            // 動かす
            Move(dir);
        }

        // 移動後の位置をNavMeshに同期させる
        context._navMeshAgent.nextPosition = transform.position;
    }
}
