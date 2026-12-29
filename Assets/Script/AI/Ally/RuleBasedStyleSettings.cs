using System;
using UnityEngine;

/// <summary>
/// RuleBasedBehaviorStyle（BTのみ条件）で使う固定値。シーン上のキャラごとに Inspector で調整する
/// </summary>
[Serializable]
public class RuleBasedStyleSettings
{
    [SerializeField, Tooltip("攻撃予告が出てから回避を始めるまでの遅れ（秒）")]
    private float _evadeReactionDelay = 0.25f;

    [SerializeField, Tooltip("攻撃が届く距離に入ってからボタンを押すまでの時間（秒）")]
    private float _attackHesitation = 0f;

    [SerializeField, Tooltip("チャージ技を溜める時間（秒）。1秒で最大チャージになる")]
    private float _chargeDuration = 1f;

    [SerializeField, Range(0f, 1f), Tooltip("HP の割合がこの値以下になったら回復アイテムを拾いに行く")]
    private float _healSeekHpRate = 0.5f;

    public float EvadeReactionDelay => _evadeReactionDelay;
    public float AttackHesitation => _attackHesitation;
    public float ChargeDuration => _chargeDuration;
    public float HealSeekHpRate => _healSeekHpRate;
}
