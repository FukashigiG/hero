using System;
using UniRx;
using UnityEngine;

public class MobStatus : MonoBehaviour
{
    // MonoBehaviourである必要無くね？
    // 否、ある　攻撃側がTryGetComponent（）とかでダメージを与えられるものか判定するため

    int hp = 4;

    bool isAlive => hp > 0;

    public float MoveSpeed => moveSpeed;
    [SerializeField] float moveSpeed;

    // ノックバック通知
    public IObservable<Unit> onKnockBack => subject_OnKnockBack;
    Subject<Unit> subject_OnKnockBack = new();

    // 死亡通知
    public IObservable<Unit> onDie => subject_OnDie;
    Subject<Unit> subject_OnDie = new();


    [SerializeField] MobContext context;



    public void GetAttack(bool isKB)
    {
        if (!isAlive) return;

        // 通知を出す
        if (isKB) subject_OnKnockBack.OnNext(Unit.Default);

        hp--;

        if(hp <= 0)
        {
            hp = 0;

            // 死んだ通知を出す
            subject_OnDie.OnNext(Unit.Default);
        }
    }

    public void Damage()
    {

    }
}
