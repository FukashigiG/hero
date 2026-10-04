using System;
using UniRx;
using UnityEngine;

public class EnemyCharaCtrler : MobCtrler
{
    public override void Initialize(MobContext _context)
    {
        base.Initialize(_context);

        _context._rendererEventer.onVisible.Subscribe(x => GetRendererNotification()).AddTo(this);
    }

    void GetRendererNotification()
    {
        
    }

    protected override void Die()
    {
        // 死亡アニメーション再生
        context._animator.Play("Die");

        // オブジェクト破棄
        Destroy(this.gameObject, 1f);
    }
}
