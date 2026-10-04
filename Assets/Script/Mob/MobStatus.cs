using System;
using UniRx;
using UnityEngine;

public class MobStatus : MonoBehaviour
{
    // MonoBehaviourである必要無くね？
    // 否、ある　攻撃側がTryGetComponent（）とかでダメージを与えられるものか判定するため


    MobContext context;

    int hp = 4;
    int power;
    int defense;


    public bool isAlive => hp > 0;

    public float MoveSpeed => moveSpeed;
    [SerializeField] float moveSpeed;

    // ノックバック通知
    public IObservable<Unit> onKnockBack => subject_OnKnockBack;
    Subject<Unit> subject_OnKnockBack = new();

    // 死亡通知
    public IObservable<Unit> onDie => subject_OnDie;
    Subject<Unit> subject_OnDie = new();

    public void Initialize(MobContext mobContext)
    {
        context = mobContext;
    }
    
    public void GetAttack(bool isKB)
    {
        if (!isAlive) return;

        Damage(1);

        if(hp <= 0)
        {
            hp = 0;

            // 死んだ通知を出す
            subject_OnDie.OnNext(Unit.Default);
        }
        else
        {
            if (isKB) subject_OnKnockBack.OnNext(Unit.Default);
        }
    }

    public void Damage(int damagePoint)
    {
        hp -= damagePoint;
    }
}
