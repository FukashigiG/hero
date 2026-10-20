using UnityEngine;

public class PlayerCharaCtrler : MobCtrler
{
    bool controledByPlayer = false;

    PlayerContext player;

    public override void Initialize(MobContext _context)
    {
        base.Initialize(_context);

        player = PlayerContext.Instance;
    }

    protected override void UpdateProcessing()
    {
        // 本体の移動処理
        base.UpdateProcessing();

        // プレイヤーによる操作状態でなければ、自立操作
        if (! controledByPlayer)
        {
            // 目的地を操作対象キャラの位置に設定
            context._navMeshAgent.SetDestination(player.controlTarget.transform.position);

            Vector3 dir = Vector3.zero;

            // 一定の距離より離れていたなら
            if ((player.controlTarget.transform.position - this.transform.position).magnitude >= 4f)
            {
                // 進みたい方向を取得
                dir= context._navMeshAgent.desiredVelocity;
                dir.y = 0f;
                dir = dir.normalized; // y成分を消した上で正規化
            }

            // 移動方向をセット
            SetInputVector(dir);
        }
        else
        {
            // 下向きのMove　落下処理
            context._characterController.Move(Vector3.down * 9.8f * Time.deltaTime);

            // アクション中は入力を0として扱う（移動しない）
            if (!actable || currentAction != null) inputVec = Vector3.zero;

            // 入力があるなら
            if (inputVec != Vector3.zero)
            {
                // 移動
                context._characterController.Move(inputVec * context._status.Speed * Time.deltaTime);

                // ボディの回転 なめらかモード
                UpdateRotate(inputVec, false);
            }

            // アニメーターに移動量を渡す
            context._animator.SetFloat("Move", inputVec.magnitude);
        }

        // 移動後の位置をNavMeshに同期させる
        //context._navMeshAgent.nextPosition = transform.position;
    }

    public void BeControled()
    {
        controledByPlayer = true;

        //context._navMeshAgent.enabled = false;
    }

    public void ReleasedByControl()
    {
        controledByPlayer = false;

        context._navMeshAgent.enabled = true;
    }
}
