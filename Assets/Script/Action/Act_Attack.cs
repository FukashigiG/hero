using Cysharp.Threading.Tasks;
using System.Drawing;
using UnityEngine;
using UnityEngine.UIElements;

[CreateAssetMenu(menuName = "GameData/Action/Attack")]

public class Act_Attack : ActionBase
{
    // 関数実行から実際に攻撃判定が出るまでの時間
    // タイミングをアニメーションイベントに移行し次第消す
    [SerializeField] float sec_Impact;

    [SerializeField] string AnimID;

    // 威力
    [SerializeField] int powerPoint;

    public override void Execute(MobContext actor, Vector3 dir)
    {
        // PlayerContext.Instance.targetEnemy != nullだとお供もプレイヤーのターゲット狙っちゃうね

        // ターゲットがいるなら、
        if (actor.targetEnemy != null)
        {
            // 方向ベクトルをターゲットの方へ変える

            // その方向に進む
            // TODO:距離測って適切な量移動できるようにする

            Vector3 actorPos = actor.transform.position;
            actorPos.y = 0;

            Vector3 targetPos = actor.targetEnemy.transform.position;
            targetPos.y = 0;

            // ターゲットと自身の距離（ｙ成分を無視したもの）
            float length = (targetPos - actorPos).magnitude;

            // 距離があまりにも遠かったらif (actor.targetEnemy != null)を抜け出す
            // と思ったけど実装方法がわからかったので、（N以内なら）で実装
            if (length <= 10)
            {
                // 方向ベクトルを上書き
                dir = (targetPos - actorPos).normalized;

                // 距離だけ移動(その距離まんま移動するとめり込むかもなのですこし短くしてる)
                actor._mobCtrler.MoveTask(dir, length - 2f, 0.05f).Forget();
            }
        }

        // 指定の方向へ即座に向く
        Quaternion targetRotation = Quaternion.LookRotation(dir, Vector3.up);
        actor._body.transform.rotation = targetRotation;

        // if(ターゲットがいたら)みたいのをつける
        

        actor._animator.Play(AnimID);
    }

    public override void Action(MobContext actor, Vector3 dir)
    {
        // 攻撃判定を出す処理
        // 範囲内のを取得する方式

        float length = 2f;
        Vector3 center = actor.transform.position + dir * length / 2 + Vector3.up * 0.9f;
        Vector3 size = new Vector3(0.5f, 0.5f, length / 2);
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
                ctxt._status.GetAttack(true);
            }
        }
    }
}
