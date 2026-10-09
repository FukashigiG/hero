using Cysharp.Threading.Tasks;
using System.Drawing;
using UnityEngine;
using UnityEngine.UIElements;

public class Act_Attack_Normal : ActionBase
{
    // 一般的な攻撃
    // 3コンボ想定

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

            // 距離があまりにも遠かったらif (actor.targetEnemy != null)を抜け出す
            // と思ったけど実装方法がわからかったので、（N以内なら）で実装
            if (length <= 4.4f)
            {
                // 方向ベクトルを上書き
                dir = (targetPos - actorPos).normalized;

                // 距離だけ移動(その距離まんま移動するとめり込むかもなのですこし短くしてる)
                actor._mobCtrler.MoveTask(dir, length - 1f, 0.05f).Forget();
            }
        }

        // 指定の方向へ即座に向く
        actor._mobCtrler.UpdateRotate(dir, true);

        string id = animID + comboCount.ToString();

        actor._animator.Play(id);
    }

    public override void Action(Vector3 dir)
    {
        // 攻撃判定を出す処理
        // 範囲内のを取得する方式

        Vector3 center = actor.transform.position + dir * reach / 2 + Vector3.up * 0.9f;
        Vector3 size = new Vector3(0.5f, 0.5f, reach / 2);
        Quaternion rotate = Quaternion.LookRotation(dir, Vector3.up);

        Collider[] hits = Physics.OverlapBox(center,size,rotate);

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
            if(hit.TryGetComponent(out MobContext ctxt) && ctxt.isPlayerSide != actor.isPlayerSide)
            {
                // 技威力と使用者の攻撃力を元にした、最終的な威力を計算
                int attackPoint = DamageFormula.Cal_AttackPoint(actor._status.Power, this.power);

                ctxt._status.GetAttack(attackPoint, true);
            }
        }
    }

    // 元がabstractなので仕方なく書いてある
    public override void ReleaseInput()
    {
        return;
    }
}
