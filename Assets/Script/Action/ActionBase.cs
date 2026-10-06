using Cysharp.Threading.Tasks;
using System.Threading;
using UnityEngine;

public enum ActionUsageType
{
    Normal, Charge, Press
}

public abstract class ActionBase
{
    int power;

    // 技の実行関数
    // 技を使用した瞬間に呼ばれる
    public abstract void Execute(MobContext actor, Vector3 dir, int comboCount = 1);

    // 技の本効果処理
    // 攻撃モーションにおける、攻撃を繰り出す瞬間のタイミングなど
    public abstract void Action(MobContext actor, Vector3 dir);

    // コンストラクタ代わりの初期化処理
    public virtual void Initialize(ActionData data)
    {
        power = data.Power;
    }
}
