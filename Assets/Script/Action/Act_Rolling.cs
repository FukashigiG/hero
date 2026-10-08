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

        actor._mobCtrler.MoveTask(dir, 4f, 0.7f).Forget();

        actor._animator.Play(animID);

        // 一瞬ダメージを受けない状態にする処理をどうにか実装する
    }

    public override void Action(Vector3 dir)
    {
        // 回避行動ではアニメーションイベントは無い想定
    }

    // 元がabstractなので仕方なく書いてある
    public override void ReleaseInput()
    {
        return;
    }
}
