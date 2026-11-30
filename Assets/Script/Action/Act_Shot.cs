using UnityEngine;

public class Act_Shot : ActionBase
{
    // 弾を発射する攻撃
    // 3コンボ想定

    // 弾のプレハブなど Unity アセットへの参照は MonoBehaviour 側に持たせる
    private ProjectileLauncher launcher;

    public override void Initialize(ActionData data, MobContext _actor)
    {
        base.Initialize(data, _actor);

        // 発射のたびに GetComponent しないよう、初期化時にキャッシュする
        if (!actor.TryGetComponent(out launcher))
        {
            Debug.LogError($"{actor.name} に ProjectileLauncher が付いていません。Act_Shot は弾を発射できません");
        }
    }

    public override void Execute(Vector3 dir, int comboCount = 1, float chargeRate = 0f)
    {
        // PlayerContext.Instance.targetEnemy != nullだとお供もプレイヤーのターゲット狙っちゃうね

        // ターゲットがいるなら、
        if (actor.targetEnemy != null)
        {
            // 方向ベクトルをターゲットの方へ変える

            Vector3 actorPos = actor.transform.position;
            actorPos.y = 0;

            Vector3 targetPos = actor.targetEnemy.transform.position;
            targetPos.y = 0;

            // 方向ベクトルを上書き
            dir = (targetPos - actorPos).normalized;
        }

        // 指定の方向へ即座に向く
        actor._mobCtrler.UpdateRotate(dir, true);

        string id = animID;

        actor._animator.Play(id);
    }

    public override void Action(Vector3 dir)
    {
        if (launcher == null) return;

        // 技威力と使用者の攻撃力を元にした、最終的な威力を計算
        int attackPoint = DamageFormula.Cal_AttackPoint(actor._status.Power, this.power);

        // 引数の dir は入力方向のままで、Execute でターゲットへ向き直った結果が反映されていない。
        // 向き直りは即時なので、キャラの正面に撃つほうが狙いどおりになる。
        // UpdateRotate が回転させるのはルートではなく body なので、body の正面を使う
        launcher.Fire(actor, actor._body.forward, attackPoint, knockBack, reach);
    }
}
