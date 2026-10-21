using UniRx;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class DamageWarning : MonoBehaviour
{
    [SerializeField] DecalProjector decalProjector;

    // 方向、サイズ、（形？）を指定
    public void Initialize(DamageWarningMessage message)
    {
        transform.position = message.pos;

        // ちょっと大き目に表示する
        message.reach += 0.2f;

        switch (message.shape)
        {
            case ActionShapeType.Box:

                // 四角形マテリアルを適用

                decalProjector.size = new Vector3(1.2f, message.reach, 4);

                decalProjector.pivot = Vector3.up * message.reach * 0.5f;

                transform.rotation = Quaternion.LookRotation(message.dir, Vector3.up);

                break;

            case ActionShapeType.Circle:

                // 円形マテリアルを適用

                decalProjector.size = new Vector3(message.reach, message.reach, 4);

                break;
        }

        message.releasable.onAttackRelease.Subscribe(unit =>
        {
            Destroy(this.gameObject);

        }).AddTo(this);
    }
}
