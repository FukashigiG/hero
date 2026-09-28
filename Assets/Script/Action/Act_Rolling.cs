using Cysharp.Threading.Tasks;
using UnityEngine;

[CreateAssetMenu(menuName = "GameData/Action/Rolling")]
public class Act_Rolling : ActionBase
{
    public override void Execute(MobContext actor, Vector3 dir)
    {
        actor._mobCtrler.MoveTask(dir).Forget();

        actor._animator.Play("Act_Rolling");

        // 一瞬ダメージを受けない状態にする処理をどうにか実装する
    }

    public override void Action(MobContext actor, Vector3 dir)
    {
        // 回避行動ではアニメーションイベントは無い想定
    }
}
