using UnityEngine;

public class PlayerCharaCtrler : MobCtrler
{
    // キャラごとに使うデータが違うため、プレハブ/シーン上の各キャラで設定する
    [SerializeField] int charaID; // CharaData.csv のID（味方は 1xx）

    /// <summary>
    /// CharaData.csv 上でのこのキャラの ID
    /// </summary>
    public int CharaID => charaID;

    bool controledByPlayer = false;

    PlayerContext player;

    public override void Initialize(MobContext _context)
    {
        base.Initialize(_context);

        player = PlayerContext.Instance;
    }

    protected override void Update()
    {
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

        // 本体の移動処理
        base.Update();

        // 移動後の位置をNavMeshに同期させる
        context._navMeshAgent.nextPosition = transform.position;
    }

    public void BeControled()
    {
        controledByPlayer = true;

        context._navMeshAgent.enabled = false;
    }

    public void ReleasedByControl()
    {
        controledByPlayer = false;

        context._navMeshAgent.enabled = true;
    }
}
