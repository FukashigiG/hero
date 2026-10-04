using Cysharp.Threading.Tasks;
using System.Drawing;
using UnityEngine;
using UnityEngine.UIElements;

public class Act_Attack_Dash : ActionBase
{
    float reach;

    string AnimID = "Act_Attack_Dash";

    // 威力
    [SerializeField] int powerPoint;

    public override void Initialize(ActionData data)
    {
        base.Initialize(data);

        reach = data.Reach;
    }

    public override void Execute(MobContext actor, Vector3 dir, int comboCount = 1)
    {
        // ターゲットがいるなら、
        if (actor.targetEnemy != null)
        {
            // 方向ベクトルをターゲットの方へ変える

            // その方向に進む

            Vector3 actorPos = actor.transform.position;
            actorPos.y = 0;

            Vector3 targetPos = actor.targetEnemy.transform.position;
            targetPos.y = 0;

            // ターゲットと自身の距離（ｙ成分を無視したもの）
            float length = (targetPos - actorPos).magnitude;

            // 距離があまりにも遠かったらif (actor.targetEnemy != null)を抜け出す
            // と思ったけど実装方法がわからかったので、（N以内なら）で実装
            if (length <= 12f)
            {
                // 方向ベクトルを上書き
                dir = (targetPos - actorPos).normalized;
            }
        }

        // 指定の方向へ即座に向く
        actor._mobCtrler.UpdateRotate(dir, true);

        // 距離だけ移動(その距離まんま移動するとめり込むかもなのですこし短くしてる)
        actor._mobCtrler.MoveTask(dir, reach, 0.35f).Forget();

        actor._animator.Play(AnimID);
    }

    public override void Action(MobContext actor, Vector3 dir)
    {
        // 攻撃判定を出す処理
        // 範囲内のを取得する方式

        float length = 1.5f;
        Vector3 center = actor.transform.position + Vector3.up * 0.8f;

        Collider[] hits = Physics.OverlapSphere(center,length);


        foreach (Collider hit in hits)
        {
            if(hit.TryGetComponent(out MobContext ctxt) && ctxt.isPlayerSide != actor.isPlayerSide)
            {
                ctxt._status.GetAttack(true);
            }
        }
    }
}
