using UniRx;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class EnemyAttackWarning : MonoBehaviour
{
    [SerializeField] DecalProjector decalProjector;

    // 方向、サイズ、（形？）を指定
    public void Initialize(MobContext actor, float reach, Vector3 dir)
    {
        decalProjector.size = new Vector3(1, reach, 4);

        decalProjector.pivot = Vector3.up * reach * 0.5f;

        transform.rotation = Quaternion.LookRotation(dir, Vector3.up);

        actor._animEventer.onAction.Subscribe(x =>
        {
            Destroy(this.gameObject);

        }).AddTo(this);

        actor._mobCtrler.onActionRelease.Subscribe(x =>
        {
            Destroy(this.gameObject);

        }).AddTo(this);
    }

    // 警告が消えるタイミング：攻撃判定が出たタイミング、攻撃をやめたタイミング（ノックバック、死亡）
}
