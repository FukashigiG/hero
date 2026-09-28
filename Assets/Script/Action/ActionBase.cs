using Cysharp.Threading.Tasks;
using System.Threading;
using UnityEngine;

public abstract class ActionBase : ScriptableObject
{
    // 再び行動可能となるまでの時間
    // タイミングをアニメーションイベントに移行し次第消す
    [SerializeField] protected float sec_ReleaseAct = 0.5f;
    [SerializeField] protected float sec_ReleaseMove = 0.5f;

    // 他のアクションを実行可能かのフラグ
    // こいつは消さない
    protected bool released = false;
    public bool Released => released;

    protected CancellationTokenSource tokenSource = new CancellationTokenSource();
    protected CancellationToken token;

    // 技の実行関数
    // 技を使用した瞬間に呼ばれる
    public abstract void Execute(MobContext actor, Vector3 dir);

    // 技の本効果処理
    // 攻撃モーションにおける、攻撃を繰り出す瞬間のタイミングなど
    public abstract void Action(MobContext actor, Vector3 dir);

    public void Cancel()
    {
        tokenSource.Cancel();
    }
}
