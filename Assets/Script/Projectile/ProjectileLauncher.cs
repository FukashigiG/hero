using UnityEngine;

/// <summary>
/// 飛び道具の発射口。弾のプレハブと発射位置を Inspector で持ち、生成を担当する。
/// アクション（素の C# クラス）は SerializeField を持てないため、Unity アセットへの参照はここに集める
/// </summary>
public class ProjectileLauncher : MonoBehaviour
{
    [SerializeField] private Projectile _projectilePrefab;

    // キャラの足元から撃つと地面に当たって即消えるため、手元や銃口など任意の位置を指定する
    [SerializeField] private Transform _muzzle;

    /// <summary>
    /// 弾を生成して発射する
    /// </summary>
    /// <param name="owner">発生元。陣営の判定に使う</param>
    /// <param name="direction">進む方向</param>
    /// <param name="attackPoint">DamageFormula.Cal_AttackPoint で計算済みの攻撃力</param>
    /// <param name="knockBack">ヒットした相手をノックバックさせるか</param>
    /// <param name="maxDistance">弾が消えるまでの飛距離</param>
    public void Fire(MobContext owner, Vector3 direction, int attackPoint, bool knockBack, float maxDistance)
    {
        // 生成の仕方をここに閉じ込めておけば、後でプール化してもアクション側は変更不要になる
        Projectile projectile = Instantiate(_projectilePrefab, _muzzle.position, Quaternion.identity);
        projectile.Launch(owner, direction, attackPoint, knockBack, maxDistance);
    }
}
