using UnityEngine;

/// <summary>
/// プレイヤー側のキャラが触れると効果を発動し、消えるアイテム。
/// 効果の中身は同じ GameObject に付けた IPickupEffect に任せる。
/// 当たり判定は同じオブジェクトに付けた Trigger コライダーで取る
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PickupItem : MonoBehaviour
{
    private IPickupEffect _effect;

    // Destroy はフレーム末まで遅延されるため、同じ物理ステップで複数のキャラが触れても1回しか効果を出さないようにする
    private bool _isConsumed;

    private void Awake()
    {
        _effect = GetComponent<IPickupEffect>();
        if (_effect == null)
        {
            Debug.LogError($"{name}: IPickupEffect を実装したコンポーネントが付いていません", this);
        }

        // 動かないキャラの足元に出現した場合も接触を検知できるよう Rigidbody を持たせるが、
        // 物理で動かされては困るので Inspector の設定漏れがあってもここで固定しておく
        Rigidbody body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        TryPickup(other);
    }

    // HP満タンで取れなかったキャラが、離れずにそのまま被弾した場合も取れるようにする
    private void OnTriggerStay(Collider other)
    {
        TryPickup(other);
    }

    private void TryPickup(Collider other)
    {
        if (_effect == null || _isConsumed) return;
        if (!PickupTargetFilter.TryGetTarget(other, out MobContext target)) return;
        if (!_effect.TryApply(target)) return;

        _isConsumed = true;
        Destroy(gameObject);
    }
}
