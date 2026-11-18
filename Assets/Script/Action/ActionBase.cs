using Cysharp.Threading.Tasks;
using System.Threading;
using UniRx;
using UnityEngine;

public enum ActionUsageType
{
    Normal, Charge, Press
}


public enum ActionShapeType
{
    None, Box, Circle
}

public abstract class ActionBase
{
    protected MobContext actor;

    protected string animID;

    protected float reach;

    // 形状が Box の技の横幅
    protected float width;

    protected int power;

    // ヒットした相手をノックバックさせるか
    protected bool knockBack;

    /// <summary>
    /// 発動中、使用者がノックバックを受けなくなるか（MobCtrler がノックバック可否の判断に使う）
    /// </summary>
    public bool IsSuperArmor { get; private set; }



    // 技の実行関数
    // 技を使用した瞬間に呼ばれる
    public abstract void Execute(Vector3 dir, int comboCount = 1, float chargeRate = 0f);



    // 技の本効果処理
    // 攻撃モーションにおける、攻撃を繰り出す瞬間のタイミングなど
    public abstract void Action(Vector3 dir);

    // アクション終了時の処理
    // 何かある奴に限りオーバーライドする
    public virtual void OnRelease()
    {

    }



    // コンストラクタ代わりの初期化処理
    public virtual void Initialize(ActionData data, MobContext _actor)
    {
        actor = _actor;

        animID = data.ActClassInfo.animationID;

        reach = data.Reach;

        width = data.Width;

        power = data.Power;

        knockBack = data.ActClassInfo.KnockBack;

        IsSuperArmor = data.ActClassInfo.SuperArmor;
    }
}
