using UnityEngine;

/// <summary>
/// 飛び道具が触れたコライダーの扱い
/// </summary>
public enum ProjectileHitType
{
    /// <summary>当たらずにすり抜ける（味方など）</summary>
    None,
    /// <summary>敵対するモブに当たった（ダメージを与えて消える）</summary>
    Mob,
    /// <summary>モブ以外に当たった（ダメージなしで消える）</summary>
    Wall,
}

/// <summary>
/// 飛び道具の発生元の陣営をもとに、何に当たるかを判定する
/// </summary>
public class ProjectileHitResolver
{
    private const string PlayerCharaLayerName = "PlayerChara";
    private const string EnemyCharaLayerName = "EnemyChara";

    private readonly bool _ownerIsPlayerSide;

    /// <summary>
    /// 当たり判定に使うレイヤーマスク。発生元の陣営のレイヤーを除いたもの
    /// </summary>
    public int HitMask { get; }

    public ProjectileHitResolver(bool ownerIsPlayerSide)
    {
        _ownerIsPlayerSide = ownerIsPlayerSide;

        // 味方はレイヤーの段階で除外し、判定の候補にすら入れない
        string allyLayerName = ownerIsPlayerSide ? PlayerCharaLayerName : EnemyCharaLayerName;
        HitMask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask(allyLayerName);
    }

    /// <summary>
    /// 触れたコライダーの扱いを判定する。Mob の場合のみ target に相手が入る
    /// </summary>
    public ProjectileHitType Resolve(Collider collider, out MobContext target)
    {
        target = null;

        if (!collider.TryGetComponent(out MobContext mob)) return ProjectileHitType.Wall;

        // レイヤー設定が漏れている味方モブもいるかもしれないので、陣営でも判定する
        if (mob.isPlayerSide == _ownerIsPlayerSide) return ProjectileHitType.None;

        target = mob;
        return ProjectileHitType.Mob;
    }
}
