using Cysharp.Threading.Tasks;
using UnityEngine;

public class Act_Rolling : ActionBase
{
    public override void Execute(Vector3 dir, int comboCount = 1, float chargeRate = 0f)
    {
        // ここで直接_bodyのrotationいじるのもどうなん
        // MobCtrlerにそういう関数持たせるのもアリでは
        Quaternion targetRotation = Quaternion.LookRotation(dir, Vector3.up);
        actor._body.transform.rotation = targetRotation;

        actor._mobCtrler.MoveTask(dir, 5.5f, 0.7f).Forget();

        actor._animator.Play(animID);

        // 一瞬ダメージを受けない状態にする処理
        BeAvoidance().Forget();
    }

    public override void Action(Vector3 dir)
    {
        // 回避行動ではアニメーションイベントは無い想定
    }

    async UniTaskVoid BeAvoidance()
    {
        actor._status.avoidanceCount++;

        await UniTask.Delay(350);

        if(actor != null) actor._status.avoidanceCount--;
    }
}
