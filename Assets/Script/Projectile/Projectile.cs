﻿using UnityEngine;

/// <summary>
/// 直線状に飛び、発生元と敵対するモブか壁に当たると消える飛び道具。
/// モブに当たった場合のみダメージを与える。
/// 当たり判定は同じオブジェクトに付けた Trigger コライダーで取る
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Projectile : MonoBehaviour
{
    [SerializeField] private float _speed = 10f;

    private Rigidbody _rigidbody;
    private Collider _collider;

    private ProjectileHitResolver _hitResolver;
    private Vector3 _direction;
    private int _attackPoint;
    private bool _knockBack;
    private float _maxDistance;
    private float _traveledDistance;

    // Destroy はフレーム末まで遅延されるため、同じ物理ステップで複数に触れても1回しか当たらないようにする
    private bool _isHit;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
        _collider = GetComponent<Collider>();

        // 静的な壁ともトリガーイベントを起こすには Rigidbody が必要だが、物理で動かされては困るので
        // Inspector の設定漏れがあってもここで固定しておく
        _rigidbody.isKinematic = true;
        _rigidbody.useGravity = false;
    }

    /// <summary>
    /// 発射する。生成直後に呼ぶ
    /// </summary>
    /// <param name="owner">発生元。陣営の判定に使う</param>
    /// <param name="direction">進む方向</param>
    /// <param name="attackPoint">DamageFormula.Cal_AttackPoint で計算済みの攻撃力</param>
    /// <param name="knockBack">ヒットした相手をノックバックさせるか</param>
    public void Launch(MobContext owner, Vector3 direction, int attackPoint, bool knockBack, float maxDist)
    {
        _hitResolver = new ProjectileHitResolver(owner.isPlayerSide);
        _direction = direction.sqrMagnitude > 0f ? direction.normalized : transform.forward;
        _attackPoint = attackPoint;
        _knockBack = knockBack;
        _maxDistance = maxDist;
        _traveledDistance = 0f;
        _isHit = false;

        // 味方レイヤーとはそもそも接触イベントを起こさないようにして、無駄な判定を減らす
        _collider.excludeLayers = ~_hitResolver.HitMask;

        transform.rotation = Quaternion.LookRotation(_direction, Vector3.up);
    }

    private void FixedUpdate()
    {
        // Launch 前・ヒット後は動かない
        if (_hitResolver == null || _isHit) return;

        Move(_speed * Time.fixedDeltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_hitResolver == null || _isHit) return;

        ProjectileHitType hitType = _hitResolver.Resolve(other, out MobContext target);
        if (hitType == ProjectileHitType.None) return;

        OnHit(hitType, target);
    }

    private void OnHit(ProjectileHitType hitType, MobContext target)
    {
        _isHit = true;

        if (hitType == ProjectileHitType.Mob)
        {
            target._status.GetAttack(_attackPoint, _knockBack);
        }

        Destroy(gameObject);
    }

    private void Move(float step)
    {
        // kinematic な Rigidbody は transform を直接書き換えるより MovePosition のほうが物理と整合が取れる
        _rigidbody.MovePosition(_rigidbody.position + _direction * step);
        _traveledDistance += step;

        if (_traveledDistance >= _maxDistance)
        {
            Destroy(gameObject);
        }
    }
}
