using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using UniRx;
using UnityEngine;

/// <summary>
/// 1回のプレイ（ボス戦の開始からクリア・中断まで）を1セッションとしてログを記録する。
/// ファイルの作成と後始末、セッション情報（session.csv）の書き出しを受け持ち、
/// キャラごとの記録は CharaLogRecorder に任せる
/// </summary>
public class PlayLogSession : MonoBehaviour
{
    private const string FramesFileName = "frames.csv";
    private const string EventsFileName = "events.csv";
    private const string SessionFileName = "session.csv";

    private const string SessionHeader =
        "session_id,participant_id,skill_level,started_at,start_time,end_time,result,boss_id,party_chara_ids,first_controlled_chara_id,ai_type";

    private const string ResultCleared = "Cleared";
    private const string ResultAborted = "Aborted";

    // フォルダ名と CSV の値に使うため、区切り文字やパスに使えない文字を入れさせない
    private static readonly Regex ParticipantIdPattern = new Regex("^[A-Za-z0-9_-]+$");

    [Tooltip("オフにするとログを記録しない（普段の開発中のプレイ用）")]
    [SerializeField] private bool _isRecording = true;

    [Tooltip("参加者の匿名 ID（英数字・_・- のみ）。名前など個人が分かるものは入れない")]
    [SerializeField] private string _participantId = "test";

    [Tooltip("参加者が自己申告したアクションゲームの熟練度（1:不慣れ ～ 5:得意）")]
    [Range(1, 5)]
    [SerializeField] private int _skillLevel = 3;

    [Tooltip("ログを保存するフォルダ名。プロジェクトフォルダ直下（Assets の外）に作る")]
    [SerializeField] private string _outputFolderName = "PlayLogs";

    [Tooltip("ためているログをファイルに書き出す間隔（秒）。異常終了したときに失うログを減らす")]
    [SerializeField] private float _flushIntervalSeconds = 5f;

    [SerializeField] private PlayerContext _playerContext;
    [SerializeField] private GameManager _gameManager;

    private CsvLogWriter _frames;
    private CsvLogWriter _events;
    private string _sessionDirectory;
    private string _sessionId;
    private string _startedAt;
    private float _startTime;
    private float _lastFrameTime;
    private bool _isSessionActive;

    // プレイを止めたときはキャラが先に破棄されて読めないことがあるため、開始時に控えておく
    private string _partyCharaIds;
    private int _firstControlledCharaId;
    private string _aiType;

    private void Start()
    {
        if (!_isRecording) return;

        RunSessionAsync(destroyCancellationToken).Forget();
    }

    private void Update()
    {
        // プレイを止めた後の OnDestroy では Time.time が 0 になるため、最後に動いていた時刻を覚えておく
        _lastFrameTime = Time.time;
    }

    private void OnDestroy()
    {
        // クリア前にプレイを止めた場合も、それまでのログは残す
        EndSession(ResultAborted, _lastFrameTime);
    }

    private async UniTaskVoid RunSessionAsync(CancellationToken token)
    {
        // 味方の状況観測は PlayerContext.Start で作られる。Start の呼ばれる順番は決まっていないため、
        // 全オブジェクトの Start が終わった次のフレームから記録を始める
        await UniTask.NextFrame(token);

        if (!TryBeginSession()) return;

        while (_isSessionActive)
        {
            await UniTask.Delay(TimeSpan.FromSeconds(_flushIntervalSeconds), cancellationToken: token);

            _frames.Flush();
            _events.Flush();
        }
    }

    private bool TryBeginSession()
    {
        if (!ValidateSettings()) return false;

        DateTime now = DateTime.Now;
        _sessionId = now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + "_" + _participantId;
        _startedAt = now.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
        _startTime = Time.time;
        CapturePartyInfo();

        _sessionDirectory = Path.Combine(GetOutputRoot(), _sessionId);
        Directory.CreateDirectory(_sessionDirectory);

        _frames = new CsvLogWriter(Path.Combine(_sessionDirectory, FramesFileName), FrameLogFormatter.Header);
        _events = new CsvLogWriter(Path.Combine(_sessionDirectory, EventsFileName), EventLogFormatter.Header);

        foreach (var member in _playerContext.partyMembers)
        {
            if (member != null) member.StartRecording(_frames, _events);
        }

        _gameManager.GameCleared
            .Take(1)
            .Subscribe(_ => EndSession(ResultCleared, Time.time))
            .AddTo(this);

        _isSessionActive = true;
        Debug.Log($"PlayLogSession: 記録を開始しました（{_sessionDirectory}）");

        return true;
    }

    private bool ValidateSettings()
    {
        if (_playerContext == null || _gameManager == null)
        {
            Debug.LogError("PlayLogSession: playerContext または gameManager が設定されていません。ログは記録されません");
            return false;
        }

        if (string.IsNullOrEmpty(_participantId) || !ParticipantIdPattern.IsMatch(_participantId))
        {
            Debug.LogError($"PlayLogSession: 参加者 ID「{_participantId}」には英数字・_・- のみ使えます。ログは記録されません");
            return false;
        }

        return true;
    }

    private void EndSession(string result, float endTime)
    {
        if (!_isSessionActive) return;
        _isSessionActive = false;

        // シーン終了時はキャラが先に破棄されていることがあるため、残っているキャラだけ止める
        foreach (var member in _playerContext.partyMembers)
        {
            if (member != null) member.StopRecording();
        }

        WriteSessionInfo(result, endTime);

        _frames.Dispose();
        _events.Dispose();

        Debug.Log($"PlayLogSession: 記録を終了しました（{result}）: {_sessionDirectory}");
    }

    private void WriteSessionInfo(string result, float endTime)
    {
        using (var writer = new CsvLogWriter(Path.Combine(_sessionDirectory, SessionFileName), SessionHeader))
        {
            writer.Add(_sessionId).Add(_participantId).Add(_skillLevel).Add(_startedAt)
                .Add(_startTime).Add(endTime).Add(result)
                .Add(_gameManager.BossEnemyID)
                .Add(_partyCharaIds)
                .Add(_firstControlledCharaId)
                .Add(_aiType);
            writer.EndRow();
        }
    }

    private void CapturePartyInfo()
    {
        _partyCharaIds = BuildPartyCharaIds();
        _firstControlledCharaId = FindFirstControlledCharaId();
        _aiType = BuildAiType();
    }

    // CSV の他のデータと同じく、複数の値はスラッシュ区切りで1列に入れる
    private string BuildPartyCharaIds()
    {
        var ids = new StringBuilder();

        foreach (var member in _playerContext.partyMembers)
        {
            if (member == null) continue;

            if (ids.Length > 0) ids.Append('/');
            ids.Append(member.CharaID.ToString(CultureInfo.InvariantCulture));
        }

        return ids.ToString();
    }

    // PlayerContext は最初のメンバーを操作キャラにする
    private int FindFirstControlledCharaId()
    {
        var members = _playerContext.partyMembers;
        if (members.Length == 0 || members[0] == null) return -1;

        return members[0].CharaID;
    }

    // どの AI で記録したか（段階5の比較条件）を手入力に頼らず残すため、実際に使った入力元の名前を書く。
    // 癖は味方ごとに選ばれるため、違うときは party_chara_ids と同じ順に並べる。すべて同じなら1つだけ書く
    private string BuildAiType()
    {
        var names = new List<string>();

        foreach (var member in _playerContext.partyMembers)
        {
            if (member != null) names.Add(member.AiSourceName);
        }

        if (names.Count == 0) return string.Empty;

        return names.TrueForAll(name => name == names[0]) ? names[0] : string.Join("/", names);
    }

    private string GetOutputRoot()
    {
        // 自分の PC で遊んでもらう前提のため、集計スクリプトから辿りやすいプロジェクト直下に置く。
        // Assets の外にするのは、Unity にインポートさせないため
        return Path.GetFullPath(Path.Combine(Application.dataPath, "..", _outputFolderName));
    }
}
