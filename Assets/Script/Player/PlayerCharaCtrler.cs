using UnityEngine;

public class PlayerCharaCtrler : MobCtrler
{
    // キャラごとに使うデータが違うため、プレハブ/シーン上の各キャラで設定する
    [SerializeField] int charaID; // CharaData.csv のID（味方は 1xx）

    // 操作キャラにくっつきすぎないよう、この距離(m)以上離れたときだけ追いかける
    [SerializeField] float followDistance = 4f;

    // 操作キャラからこの距離(m)以上離れたら、攻撃より優先して戻る（followDistance より大きくする）
    [SerializeField] float returnDistance = 12f;

    // HP が低いとき、自分からこの距離(m)までの回復アイテムを拾いに行く
    [SerializeField] float healSearchDistance = 15f;

    // 操作されていないときの「いつ・どうやるか」の決め方（比較条件）
    [SerializeField] AllyStyleType styleType = AllyStyleType.RuleBased;

    // ハイブリッド条件で使う癖の読み込み元
    [SerializeField] PersonaDataReader personaDataReader;

    // ハイブリッド条件で使う癖（PersonaData.csv のID）。RandomPersonaID なら試合ごとにランダムに選ぶ
    [SerializeField] int personaID = RandomPersonaID;

    const int RandomPersonaID = 0;

    // BTのみ条件で「いつ・どうやるか」に使う固定値
    [SerializeField] RuleBasedStyleSettings ruleBasedStyle = new RuleBasedStyleSettings();

    /// <summary>
    /// CharaData.csv 上でのこのキャラの ID
    /// </summary>
    public int CharaID => charaID;

    PlayerContext player;

    // 操作されていないときに使う入力元
    BehaviorTreeCommandSource aiCommandSource;

    // 今このキャラを動かしている入力元（人間か AI か）
    IMobCommandSource commandSource;

    BattleSituationObserver situationObserver;

    // ログを記録していないときは null
    CharaLogRecorder logRecorder;

    /// <summary>
    /// 人間が操作しているか
    /// </summary>
    public bool IsControlledByHuman => commandSource != aiCommandSource;

    /// <summary>
    /// 操作されていないときに使う AI の種類。ログにどの AI で記録したかを残すために使う
    /// </summary>
    public string AiSourceName => aiCommandSource != null ? aiCommandSource.Name : string.Empty;

    public override void Initialize(MobContext _context)
    {
        base.Initialize(_context);

        player = PlayerContext.Instance;

        situationObserver = new BattleSituationObserver(_context, player.partyMembers, player.boss);

        aiCommandSource = CreateAiCommandSource(_context);
        commandSource = aiCommandSource;
    }

    BehaviorTreeCommandSource CreateAiCommandSource(MobContext _context)
    {
        IAllyBehaviorStyle style = CreateStyle();
        var brain = new AllyBrainContext(new AllySkillSet(actions), style, _context._navMeshAgent, GetLeaderTransform);
        var root = AllyTreeBuilder.Build(followDistance, returnDistance, healSearchDistance);

        return new BehaviorTreeCommandSource(situationObserver, brain, root);
    }

    IAllyBehaviorStyle CreateStyle()
    {
        var ruleBased = new RuleBasedBehaviorStyle(ruleBasedStyle);
        if (styleType == AllyStyleType.RuleBased) return ruleBased;

        // System.Random の既定のシードは時刻から決まり、同時に初期化される味方どうしで同じになりうるため、Unity の乱数から作る
        var random = new System.Random(Random.Range(int.MinValue, int.MaxValue));

        PersonaProfile persona = ChoosePersona(random);
        if (persona == null)
        {
            Debug.LogError($"PlayerCharaCtrler: {gameObject.name} の癖（ID: {personaID}）が見つからないため、BTのみで動かします", this);
            return ruleBased;
        }

        return new StatisticalBehaviorStyle(persona, ruleBased, random);
    }

    // 見つからなければ null
    PersonaProfile ChoosePersona(System.Random random)
    {
        if (personaDataReader == null) return null;

        var personas = personaDataReader.Personas;
        if (personas.Count == 0) return null;
        if (personaID == RandomPersonaID) return personas[random.Next(personas.Count)];

        for (int i = 0; i < personas.Count; i++)
        {
            if (personas[i].Id == personaID) return personas[i];
        }

        return null;
    }

    private void OnDestroy()
    {
        StopRecording();

        if (aiCommandSource != null) aiCommandSource.Dispose();
        if (situationObserver != null) situationObserver.Dispose();
    }

    /// <summary>
    /// プレイログの記録を始める。初期化（Initialize）の後に呼ぶ
    /// </summary>
    /// <param name="frames">frames.csv の書き出し先</param>
    /// <param name="events">events.csv の書き出し先</param>
    public void StartRecording(CsvLogWriter frames, CsvLogWriter events)
    {
        // CharaData.csv にキャラが見つからず初期化されなかった場合は、記録できる状況が無い
        if (situationObserver == null)
        {
            Debug.LogError($"PlayerCharaCtrler: {gameObject.name} は初期化されていないため、ログを記録できません");
            return;
        }

        StopRecording();
        logRecorder = new CharaLogRecorder(context, charaID, situationObserver, frames, events);
    }

    /// <summary>
    /// プレイログの記録をやめる
    /// </summary>
    public void StopRecording()
    {
        if (logRecorder == null) return;

        logRecorder.Dispose();
        logRecorder = null;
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

        MobCommand command = commandSource.ReadCommand();

        // 入力を反映する前の状況と組にして残す（「この状況でこう入力した」の形にするため）
        if (logRecorder != null) logRecorder.RecordFrame(situationObserver.Capture(), command, IsControlledByHuman, GetActiveBtNodeName());

        ApplyCommand(command);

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

    // 人間が操作しているフレームでは BT は動いていないため空にする
    string GetActiveBtNodeName()
    {
        return IsControlledByHuman ? string.Empty : aiCommandSource.ActiveNodeName;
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

        // AI が途中まで進めていた行動を、次に AI に戻ったときに引きずらないようにする
        if (aiCommandSource != null) aiCommandSource.ResetState();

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
