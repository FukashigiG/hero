using System;
using System.Collections.Generic;
using UniRx;
using UnityEngine;

/// <summary>
/// あるキャラから見た戦闘の状況（BattleSituation）を集める。
/// 攻撃予告と回復アイテムの出現はメッセージでしか届かないため、出ている間だけここで覚えておく
/// </summary>
public class BattleSituationObserver : IDisposable
{
    private readonly MobContext _self;
    private readonly IReadOnlyList<MobCtrler> _party;
    private readonly IReadOnlyReactiveProperty<MobContext> _boss;

    private readonly BattleSituation _situation = new BattleSituation();
    private readonly List<ActiveWarning> _activeWarnings = new List<ActiveWarning>();
    private readonly List<Transform> _healItems = new List<Transform>();
    private readonly CompositeDisposable _disposables = new CompositeDisposable();
    private readonly Subject<WarningState> _warningStarted = new Subject<WarningState>();
    private readonly Subject<int> _warningEnded = new Subject<int>();

    // 予告の通し番号。0 は「予告なし」として空けておく
    private int _lastWarningId;

    // ログと BT など、同じフレームに複数から呼ばれても集め直さないようにする
    private int _capturedFrame = -1;

    /// <param name="self">状況を見る本人</param>
    /// <param name="party">パーティ全員（本人を含んでよい。本人は味方の一覧から除く）</param>
    /// <param name="boss">ボス。出現前は Value が null</param>
    public BattleSituationObserver(MobContext self, IReadOnlyList<MobCtrler> party, IReadOnlyReactiveProperty<MobContext> boss)
    {
        _self = self;
        _party = party;
        _boss = boss;

        _warningStarted.AddTo(_disposables);
        _warningEnded.AddTo(_disposables);

        MessageBroker.Default.Receive<DamageWarningMessage>()
            .Subscribe(OnWarningPublished)
            .AddTo(_disposables);

        MessageBroker.Default.Receive<HealItemSpawnedMessage>()
            .Subscribe(message => _healItems.Add(message.Item))
            .AddTo(_disposables);
    }

    /// <summary>
    /// 攻撃予告が出た瞬間に通知する。Capture() は自分の Update でしか呼ばれないため、
    /// 反応時間を正確に測りたいログはこちらで発生時刻を受け取る
    /// </summary>
    public IObservable<WarningState> WarningStarted => _warningStarted;

    /// <summary>
    /// 攻撃予告が消えた（攻撃が出た・終わった）瞬間に、その予告の Id を通知する
    /// </summary>
    public IObservable<int> WarningEnded => _warningEnded;

    /// <summary>
    /// 現在の状況を集めて返す。同じフレーム内で2回目以降は集め直さずに同じものを返す。
    /// 返す BattleSituation は使い回されるため、次のフレームに呼ぶと中身が変わる
    /// </summary>
    public BattleSituation Capture()
    {
        if (_capturedFrame == Time.frameCount) return _situation;
        _capturedFrame = Time.frameCount;

        _situation.SetTime(Time.time);
        CaptureSelf();
        CaptureActionSlots();
        CaptureAllies();
        CaptureBoss();
        CaptureWarnings();
        CaptureHealItems();

        return _situation;
    }

    public void Dispose()
    {
        _disposables.Dispose();

        foreach (var warning in _activeWarnings)
        {
            warning.ReleaseSubscription.Dispose();
        }
        _activeWarnings.Clear();
    }

    private void CaptureSelf()
    {
        MobCtrler ctrler = _self._mobCtrler;

        _situation.SetSelf(
            ToMobState(_self),
            _self._characterController.radius,
            ctrler.isActable,
            ctrler.isActing,
            ctrler.isCharging,
            ctrler.currentActionIndex);
    }

    private void CaptureActionSlots()
    {
        var actions = _self._mobCtrler.actions;
        _situation.EnsureActionSlotCount(actions.Length);

        for (int i = 0; i < actions.Length; i++)
        {
            var action = actions[i];
            _situation.SetActionSlot(i, new ActionSlotState(action.actionData.ID, action.cooltime, action.combable));
        }
    }

    private void CaptureAllies()
    {
        _situation.ClearAllies();

        foreach (var member in _party)
        {
            // 破棄済みのキャラは一覧から外す（Unity の null 判定を通すため != null で比べる）
            if (member == null || member.context == null) continue;
            if (member.context == _self) continue;

            _situation.AddAlly(ToMobState(member.context));
        }
    }

    private void CaptureBoss()
    {
        MobContext boss = _boss.Value;
        if (boss == null)
        {
            _situation.ClearBoss();
            return;
        }

        _situation.SetBoss(ToMobState(boss), GetRadius(boss), GetUsingActionId(boss._mobCtrler));
    }

    private void CaptureWarnings()
    {
        _situation.ClearWarnings();

        foreach (var warning in _activeWarnings)
        {
            _situation.AddWarning(new WarningState(warning.Id, warning.Area, Time.time - warning.PublishedTime));
        }
    }

    private void CaptureHealItems()
    {
        _situation.ClearHealItems();

        // 途中で要素を除くため後ろから回す
        for (int i = _healItems.Count - 1; i >= 0; i--)
        {
            // 取られたアイテムは破棄されて Unity の null 判定で null になる
            if (_healItems[i] == null)
            {
                _healItems.RemoveAt(i);
                continue;
            }

            _situation.AddHealItem(_healItems[i].position);
        }
    }

    private void OnWarningPublished(DamageWarningMessage message)
    {
        _lastWarningId++;
        var warning = new ActiveWarning(_lastWarningId, new WarningArea(message), Time.time);

        // 予告の表示（DamageWarning）と同じく、攻撃が出た・終わった最初の通知で消す
        warning.ReleaseSubscription = message.releasable.onAttackRelease
            .Take(1)
            .Subscribe(_ => RemoveWarning(warning));

        _activeWarnings.Add(warning);

        _warningStarted.OnNext(new WarningState(warning.Id, warning.Area, 0f));
    }

    private void RemoveWarning(ActiveWarning warning)
    {
        _activeWarnings.Remove(warning);
        warning.ReleaseSubscription.Dispose();

        _warningEnded.OnNext(warning.Id);
    }

    private static MobState ToMobState(MobContext mob)
    {
        MobStatus status = mob._status;
        float hpRate = status.maxHP > 0 ? (float)status.HP.Value / status.maxHP : 0f;

        return new MobState(mob.transform.position, mob._body.forward, hpRate, status.isAlive);
    }

    // CharacterController を持たないキャラは、体の大きさを 0 として扱う
    private static float GetRadius(MobContext mob)
    {
        CharacterController controller = mob._characterController;
        return controller != null ? controller.radius : 0f;
    }

    private static int GetUsingActionId(MobCtrler ctrler)
    {
        int index = ctrler.currentActionIndex;
        if (index < 0) return -1;

        return ctrler.actions[index].actionData.ID;
    }

    // 予告の範囲と、それを消すための購読をまとめて持つ
    private class ActiveWarning
    {
        public int Id { get; }
        public WarningArea Area { get; }
        public float PublishedTime { get; }
        public IDisposable ReleaseSubscription { get; set; }

        public ActiveWarning(int id, WarningArea area, float publishedTime)
        {
            Id = id;
            Area = area;
            PublishedTime = publishedTime;
        }
    }
}
