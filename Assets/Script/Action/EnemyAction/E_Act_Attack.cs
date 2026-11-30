using UnityEngine;
using Cysharp.Threading.Tasks;

public class E_Act_Attack : ActionBase
{
    public override void Execute(Vector3 dir, int comboCount = 1, float chargeRate = 0f)
    {
        // PlayerContext.Instance.targetEnemy != nullだとお供もプレイヤーのターゲット狙っちゃうね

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

            // 方向ベクトルを上書き
            dir = (targetPos - actorPos).normalized;
        }

        // 指定の方向へ即座に向く
        actor._mobCtrler.UpdateRotate(dir, true);

        actor._animator.Play(animID);
    }

    public override void Action(Vector3 dir)
    {
        // 攻撃判定を出す処理
        // 範囲内のを取得する方式

        Vector3 center = actor.transform.position + dir * reach / 2 + Vector3.up * 0.9f;
        // OverlapBox は半分の大きさを受け取るので、幅と射程を半分にする
        Vector3 size = new Vector3(width / 2, 0.5f, reach / 2);
        Quaternion rotate = Quaternion.LookRotation(dir, Vector3.up);

        Collider[] hits = Physics.OverlapBox(center, size, rotate);

        // デバッグ用キューブを生成
        /*
        GameObject debugCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        debugCube.transform.position = center;
        debugCube.transform.rotation = rotate;
        debugCube.transform.localScale = size * 2;
        Destroy(debugCube.GetComponent<Collider>()); // 物理干渉を防ぐためコライダーを削除
        Destroy(debugCube, 0.5f); // 0.5秒後に自動で消去
        */

        foreach (Collider hit in hits)
        {
            if (hit.TryGetComponent(out MobContext ctxt) && ctxt.isPlayerSide != actor.isPlayerSide)
            {
                // 技威力と使用者の攻撃力を元にした、最終的な威力を計算
                int attackPoint = DamageFormula.Cal_AttackPoint(actor._status.Power, this.power);

                ctxt._status.GetAttack(attackPoint, knockBack);
            }
        }
    }
}
