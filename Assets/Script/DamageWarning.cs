using UniRx;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class DamageWarning : MonoBehaviour
{
    [SerializeField] DecalProjector decalProjector;
    [SerializeField] Material boxMaterial;
    [SerializeField] Material circleMaterial;
    // 実際の攻撃範囲ぴったりだと端で当たったときに予告外に見えるため、少し大きめに表示する
    [SerializeField] float sizeMargin = 0.2f;

    // 方向、サイズ、形を指定
    public void Initialize(DamageWarningMessage message)
    {
        transform.position = message.pos;

        float displayReach = message.reach + sizeMargin;

        switch (message.shape)
        {
            case ActionShapeType.Box:

                decalProjector.material = boxMaterial;

                float displayWidth = message.width + sizeMargin;
                decalProjector.size = new Vector3(displayWidth, displayReach, 4);

                decalProjector.pivot = Vector3.up * displayReach * 0.5f;

                transform.rotation = Quaternion.LookRotation(message.dir, Vector3.up);

                break;

            case ActionShapeType.Circle:

                decalProjector.material = circleMaterial;

                // reach は半径なので、DecalProjector のサイズ（直径）は2倍にする
                float diameter = displayReach * 2;
                decalProjector.size = new Vector3(diameter, diameter, 4);

                break;
        }

        message.releasable.onAttackRelease.Subscribe(unit =>
        {
            Destroy(this.gameObject);

        }).AddTo(this);
    }
}
