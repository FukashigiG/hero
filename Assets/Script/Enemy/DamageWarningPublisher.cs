using UniRx;
using UnityEngine;

/// <summary>
/// 敵の攻撃予告を発行する。
/// ザコ敵とボスで同じ内容の予告を出すため、作成と発行をここにまとめている
/// </summary>
public static class DamageWarningPublisher
{
    /// <summary>
    /// 技の形状・射程・幅をもとに攻撃予告を発行する
    /// </summary>
    /// <param name="releasable">予告を消すタイミングを通知する攻撃者</param>
    /// <param name="position">予告を表示する位置</param>
    /// <param name="direction">攻撃の向き</param>
    /// <param name="actionData">使用した技</param>
    public static void Publish(IAttackReleasable releasable, Vector3 position, Vector3 direction, ActionData actionData)
    {
        var message = new DamageWarningMessage
        (
            releasable, position, direction, actionData.ActClassInfo.ShapeType, actionData.Reach, actionData.Width
        );

        MessageBroker.Default.Publish(message);
    }
}
