using Cysharp.Threading.Tasks;
using UnityEngine;

public class Act_Guard : ActionBase
{
    public override void Execute(Vector3 dir, int comboCount = 1, float chargeRate = 0f)
    {
        // ここで直接_bodyのrotationいじるのもどうなん
        // MobCtrlerにそういう関数持たせるのもアリでは
        Quaternion targetRotation = Quaternion.LookRotation(dir, Vector3.up);
        actor._body.transform.rotation = targetRotation;

        actor._animator.Play(animID);

        // 防御中は防御を+200%する
        actor._status.Modifi_Def(200);

        Debug.Log(actor._status.Defense);
    }

    public override void Action(Vector3 dir)
    {
        // ガード行動ではアニメーションイベントは無い想定
    }

    public override void OnRelease()
    {
        // 上げた補正値を元に戻す
        actor._status.Modifi_Def(-200);

        actor._animator.SetTrigger("BeIdle");
    }
}
