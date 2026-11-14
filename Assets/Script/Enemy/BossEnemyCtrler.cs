using UnityEngine;

public class BossEnemyCtrler : MobCtrler
{
    public override void Initialize(MobContext _context)
    {
        base.Initialize(_context);
    }

    // 自身が持っているいくらかの技のうち適切なものを選出
    // （context内のターゲットとの距離を取得し、その距離以上の射程を持つ物の中で最も射程が短いものを優先、連発しないよう使用する度優先度を落とす）
    // 選出した技を実行
    // 実行した技がリリースされた（技のアニメーションが終了した、ノックバックによりキャンセルされた等）ら、少し待った後再度技の選出に戻る、をサイクルする

    // 
}
