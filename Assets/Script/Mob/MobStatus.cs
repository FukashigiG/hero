using System;
using UniRx;
using UnityEngine;

public class MobStatus : MonoBehaviour
{
    // MonoBehaviourである必要無くね？
    // 否、ある　攻撃側がTryGetComponent（）とかでダメージを与えられるものか判定するため


    MobContext context;

    BattleCharaData charaData;

    // ステータスの基礎値
    // BattleCharaDataの各数値を元に初期化され
    public int maxHP {  get; private set; }
    int def_Pow;
    int def_Def;
    int def_Spd;// => 10; // スピードはキャラクターのステータスに依存せず、原則一律である

    // 補正値
    float mod_Pow;
    float mod_Def;
    float mod_Spd;

    // 実数値
    public IReadOnlyReactiveProperty<int> HP => hp;
    ReactiveProperty<int> hp = new ReactiveProperty<int>();
    public int Power => (int)(def_Pow * (1 + mod_Pow / 100));
    public int Defense => (int)(def_Def * (1 + mod_Def / 100));
    public int Speed => (int)(def_Spd * (1 + mod_Spd / 100));


    public bool isAlive => hp.Value > 0;

    public int avoidanceCount = 0;
    bool avoid => avoidanceCount > 0;

    // ダメージ通知
    public static IObservable<(int point, MobContext context)> onDamage => subject_OnDamage;
    public static Subject<(int, MobContext)> subject_OnDamage = new Subject<(int, MobContext)>();

    // 回復通知
    public static IObservable<(int point, MobContext context)> onHeal => subject_OnHeal;
    public static Subject<(int, MobContext)> subject_OnHeal = new Subject<(int, MobContext)>();

    // ノックバック通知
    public IObservable<Unit> onKnockBack => subject_OnKnockBack;
    Subject<Unit> subject_OnKnockBack = new();

    // 回避通知
    public static IObservable<MobContext> onAvoid => subject_OnAvoid;
    static Subject<MobContext> subject_OnAvoid = new();

    // 死亡通知
    public IObservable<Unit> onDie => subject_OnDie;
    Subject<Unit> subject_OnDie = new();

    public void Initialize(MobContext mobContext)
    {
        context = mobContext;

        // 基礎値を初期化
        maxHP = context.charaData.HP;
        def_Pow = context.charaData.Power;
        def_Def = context.charaData.Defense;
        def_Spd = context.charaData.Speed;

        hp.Value = maxHP;
    }
    
    public void GetAttack(int attackPoint, bool isKB)
    {
        if (!isAlive) return;

        // 回避状態なら、通知だけ出してリターン
        if(avoid)
        {
            subject_OnAvoid.OnNext(context);

            return;
        }

        // 最終的に受けるダメージ量の計算
        int damageAmount = DamageFormula.Cal_DefenceSubtraction(attackPoint, Defense);

        Damage(damageAmount);

        // ダメージ処理後、HPが無ければ
        if(hp.Value <= 0)
        {
            // 死んだ通知を出す
            subject_OnDie.OnNext(Unit.Default);
        }
        else
        {
            // まだHPがあるなら
            if (isKB) subject_OnKnockBack.OnNext(Unit.Default);
        }
    }

    public void Damage(int damagePoint)
    {
        // 通知
        subject_OnDamage.OnNext((damagePoint, context));

        // hpが0～最大HPの範囲内に収まるようにしつつ、hpをダメージ量の分だけ減らす
        hp.Value = Mathf.Clamp((hp.Value - damagePoint), 0, maxHP);
    }

    public void Heal(int healPoint)
    {
        subject_OnHeal.OnNext((healPoint, context));

        // hpが0～最大HPの範囲内に収まるようにしつつ、hpを回復量の分だけ増やす
        hp.Value = Mathf.Clamp((hp.Value - healPoint), 0, maxHP);
    }

    public void Modifi_Def(int value)
    {
        mod_Def += value;
    }
}
