using UnityEngine;

public class PlayerCharaCtrler : MobCtrler
{
    // キャラごとに使うデータが違うため、プレハブ/シーン上の各キャラで設定する
    [SerializeField] int charaID; // CharaData.csv のID（味方は 1xx）

    // 操作キャラにくっつきすぎないよう、この距離(m)以上離れたときだけ追いかける
    [SerializeField] float followDistance = 4f;

    /// <summary>
    /// CharaData.csv 上でのこのキャラの ID
    /// </summary>
    public int CharaID => charaID;

    PlayerContext player;

    // 操作されていないときに使う入力元（ResearchPlan.md 段階3で BT に差し替える）
    IMobCommandSource aiCommandSource;

    // 今このキャラを動かしている入力元（人間か AI か）
    IMobCommandSource commandSource;

    BattleSituationObserver situationObserver;

    public override void Initialize(MobContext _context)
    {
        base.Initialize(_context);

        player = PlayerContext.Instance;

        aiCommandSource = new FollowCommandSource(transform, _context._navMeshAgent, GetLeaderTransform, followDistance);
        commandSource = aiCommandSource;

        situationObserver = new BattleSituationObserver(_context, player.partyMembers, player.boss);
    }

    private void OnDestroy()
    {
        if (situationObserver != null) situationObserver.Dispose();
    }

    /// <summary>
    /// このキャラから見た現在の戦闘の状況を返す。
    /// 返り値は使い回されるため、次のフレームには中身が変わる
    /// </summary>
    public BattleSituation CaptureSituation()
    {
        return situationObserver.Capture();
    }

    protected override void Update()
    {
        if (context == null) return;

        ApplyCommand(commandSource.ReadCommand());

        // 本体の移動処理
        base.Update();

        // 移動後の位置をNavMeshに同期させる
        context._navMeshAgent.nextPosition = transform.position;
    }

    // 人間でも AI でも、同じコマンドを同じ手順でキャラに反映する
    void ApplyCommand(MobCommand command)
    {
        // 押下を先に処理し、同じフレームに押して離した場合でも技が出るようにする
        for (int i = 0; i < actions.Length; i++)
        {
            if (command.IsPressed(i)) Action(i, command.Move);
        }

        for (int i = 0; i < actions.Length; i++)
        {
            if (command.IsReleased(i)) Actioff(i, command.Move);
        }

        SetInputVector(command.Move);
    }

    Transform GetLeaderTransform()
    {
        PlayerCharaCtrler leader = player.controlTarget;
        if (leader == null) return null;

        return leader.transform;
    }

    /// <summary>
    /// 人間の操作に切り替える
    /// </summary>
    /// <param name="playerCommandSource">人間の操作の入力元</param>
    public void BeControled(IMobCommandSource playerCommandSource)
    {
        commandSource = playerCommandSource;

        context._navMeshAgent.enabled = false;
    }

    /// <summary>
    /// 自分の AI による操作に戻す
    /// </summary>
    public void ReleasedByControl()
    {
        commandSource = aiCommandSource;

        context._navMeshAgent.enabled = true;
    }
}
