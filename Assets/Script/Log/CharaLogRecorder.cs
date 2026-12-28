using System;
using UniRx;
using UnityEngine;

/// <summary>
/// 味方キャラ1体分のプレイログ（毎フレームの状態と入力、発生したイベント）を記録する。
/// 人間が操作しているときも AI が動かしているときも同じ形で書き、source 列で区別する
/// </summary>
public class CharaLogRecorder : IDisposable
{
    private readonly MobContext _self;
    private readonly int _charaId;
    private readonly CsvLogWriter _frames;
    private readonly CsvLogWriter _events;
    private readonly CompositeDisposable _disposables = new CompositeDisposable();

    // イベントは Update の外（他キャラの攻撃処理など）でも届くため、直近の入力元を覚えておいて source 列に使う
    private string _source;

    /// <param name="self">記録するキャラ</param>
    /// <param name="charaId">CharaData.csv 上のキャラ ID</param>
    /// <param name="observer">そのキャラの状況観測。攻撃予告の発生・消滅を受け取る</param>
    /// <param name="frames">frames.csv の書き出し先（パーティ全員で共有する）</param>
    /// <param name="events">events.csv の書き出し先（パーティ全員で共有する）</param>
    public CharaLogRecorder(MobContext self, int charaId, BattleSituationObserver observer, CsvLogWriter frames, CsvLogWriter events)
    {
        _self = self;
        _charaId = charaId;
        _frames = frames;
        _events = events;

        SubscribeWarnings(observer);
        SubscribeActions();
        SubscribeStatus();
    }

    /// <summary>
    /// 1フレーム分の状況と入力を記録する。入力をキャラに反映する前に呼ぶ
    /// （「この状況でこう入力した」の組にするため）
    /// </summary>
    /// <param name="situation">そのフレームの状況</param>
    /// <param name="command">そのフレームの入力</param>
    /// <param name="isHumanControlled">人間が操作しているか</param>
    /// <param name="btNode">このフレームに動いた BT の末端ノード名。人間の操作なら空文字</param>
    public void RecordFrame(BattleSituation situation, MobCommand command, bool isHumanControlled, string btNode)
    {
        string source = PlayLogSource.Of(isHumanControlled);

        // 記録を始めた最初のフレームでも書き、ログ単体で最初の入力元が分かるようにする
        if (_source != source)
        {
            _source = source;
            WriteSimpleEvent(PlayLogEventType.ControlChanged);
        }

        FrameLogFormatter.Write(_frames, Time.frameCount, _charaId, _source, situation, command, btNode);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }

    private void SubscribeWarnings(BattleSituationObserver observer)
    {
        observer.WarningStarted
            .Subscribe(OnWarningStarted)
            .AddTo(_disposables);

        observer.WarningEnded
            .Subscribe(id => EventLogFormatter.WriteWarningEnded(_events, Time.time, Time.frameCount, _charaId, _source, id))
            .AddTo(_disposables);
    }

    private void SubscribeActions()
    {
        _self._mobCtrler.onActionStarted
            .Subscribe(OnActionStarted)
            .AddTo(_disposables);
    }

    private void SubscribeStatus()
    {
        MobStatus status = _self._status;

        // ダメージと回避の通知は全キャラ共通（static）のため、自分の分だけを拾う
        MobStatus.onDamage
            .Where(x => x.context == _self)
            .Subscribe(x => EventLogFormatter.WriteDamaged(_events, Time.time, Time.frameCount, _charaId, _source, x.point))
            .AddTo(_disposables);

        MobStatus.onAvoid
            .Where(context => context == _self)
            .Subscribe(_ => WriteSimpleEvent(PlayLogEventType.Avoided))
            .AddTo(_disposables);

        status.onKnockBack
            .Subscribe(_ => WriteSimpleEvent(PlayLogEventType.KnockedBack))
            .AddTo(_disposables);

        status.onDie
            .Subscribe(_ => WriteSimpleEvent(PlayLogEventType.Died))
            .AddTo(_disposables);
    }

    private void OnWarningStarted(WarningState warning)
    {
        // 反応時間は「自分が狙われた予告」だけで測るため、出た瞬間に範囲内にいたかを残す
        bool isSelfInArea = warning.Area.Contains(_self.transform.position, _self._characterController.radius);

        EventLogFormatter.WriteWarningStarted(_events, Time.time, Time.frameCount, _charaId, _source, warning, isSelfInArea);
    }

    private void OnActionStarted(int actionIndex)
    {
        int actionId = _self._mobCtrler.actions[actionIndex].actionData.ID;

        EventLogFormatter.WriteActionStarted(_events, Time.time, Time.frameCount, _charaId, _source, actionIndex, actionId);
    }

    private void WriteSimpleEvent(PlayLogEventType type)
    {
        EventLogFormatter.WriteSimple(_events, type, Time.time, Time.frameCount, _charaId, _source);
    }
}
