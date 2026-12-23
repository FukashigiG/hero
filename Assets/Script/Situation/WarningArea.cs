using UnityEngine;

/// <summary>
/// 攻撃予告1つ分の範囲（水平面上）。
/// 予告の表示（DamageWarning）と同じ値から作るため、AI も人間が見ているのと同じ範囲で判断できる
/// </summary>
public readonly struct WarningArea
{
    /// <summary>範囲の基準位置。Box は手前の辺の中央、Circle は中心</summary>
    public Vector3 Origin { get; }

    /// <summary>攻撃の向き（水平・正規化済み）</summary>
    public Vector3 Forward { get; }

    public ActionShapeType Shape { get; }

    /// <summary>Box は奥行き、Circle は半径</summary>
    public float Reach { get; }

    /// <summary>Box の横幅。Circle では使わない</summary>
    public float Width { get; }

    /// <summary>
    /// 攻撃予告のメッセージから範囲を作る。
    /// 表示側の余白（DamageWarning.sizeMargin）は見た目のためのものなので含めない
    /// </summary>
    public WarningArea(DamageWarningMessage message)
    {
        Origin = message.pos;
        Forward = ToHorizontalDirection(message.dir);
        Shape = message.shape;
        Reach = message.reach;
        Width = message.width;
    }

    /// <summary>
    /// 半径 radius の円（キャラの体）が範囲に少しでも重なるか。
    /// 攻撃の当たり判定（OverlapBox / OverlapSphere）は相手の体が重なれば当たるため、点ではなく体の大きさで判定する
    /// </summary>
    /// <param name="point">調べる位置（高さは無視する）</param>
    /// <param name="radius">キャラの半径</param>
    public bool Contains(Vector3 point, float radius)
    {
        Vector3 offset = point - Origin;
        offset.y = 0f;

        switch (Shape)
        {
            case ActionShapeType.Circle:
                return offset.magnitude <= Reach + radius;

            case ActionShapeType.Box:
                return ContainsInBox(offset, radius);

            default:
                return false;
        }
    }

    /// <summary>
    /// 半径 radius の円（キャラの体）が、いちばん短い距離で範囲の外へ出られる方向（水平・正規化済み）を返す。
    /// 範囲の形が無い（None）ときはゼロ
    /// </summary>
    /// <param name="point">逃げるキャラの位置（高さは無視する）</param>
    /// <param name="radius">キャラの半径</param>
    public Vector3 GetEscapeDirection(Vector3 point, float radius)
    {
        Vector3 offset = point - Origin;
        offset.y = 0f;

        switch (Shape)
        {
            case ActionShapeType.Circle:
                return EscapeFromCircle(offset);

            case ActionShapeType.Box:
                return EscapeFromBox(offset, radius);

            default:
                return Vector3.zero;
        }
    }

    // 中心から外向きに逃げる。ちょうど中心にいるときは向きが決まらないため、攻撃の向きに対して横へ逃げる
    private Vector3 EscapeFromCircle(Vector3 offset)
    {
        if (offset.sqrMagnitude <= Mathf.Epsilon) return Vector3.Cross(Vector3.up, Forward);

        return offset.normalized;
    }

    // 横・手前・奥のうち、外へ出るまでの距離がいちばん短い方向へ逃げる
    private Vector3 EscapeFromBox(Vector3 offset, float radius)
    {
        Vector3 right = Vector3.Cross(Vector3.up, Forward);

        float forwardDistance = Vector3.Dot(offset, Forward);
        float sideDistance = Vector3.Dot(offset, right);

        // ちょうど中央の線上にいるときは右へ逃げる
        Vector3 sideDirection = sideDistance >= 0f ? right : -right;
        float toSide = Width * 0.5f + radius - Mathf.Abs(sideDistance);
        float toBack = forwardDistance + radius;
        float toFront = Reach + radius - forwardDistance;

        if (toSide <= toBack && toSide <= toFront) return sideDirection;

        return toBack <= toFront ? -Forward : Forward;
    }

    // 長方形を radius だけ広げて判定する。角は実際より少し広くなるが、避ける判断には安全側なので許容する
    private bool ContainsInBox(Vector3 offset, float radius)
    {
        Vector3 right = Vector3.Cross(Vector3.up, Forward);

        float forwardDistance = Vector3.Dot(offset, Forward);
        float sideDistance = Mathf.Abs(Vector3.Dot(offset, right));

        bool inDepth = -radius <= forwardDistance && forwardDistance <= Reach + radius;
        bool inWidth = sideDistance <= Width * 0.5f + radius;

        return inDepth && inWidth;
    }

    // 予告の向きは高さ成分を含みうるため、水平にしてから使う。向きが無い場合は表示側と同じく正面扱いにする
    private static Vector3 ToHorizontalDirection(Vector3 direction)
    {
        direction.y = 0f;

        if (direction.sqrMagnitude <= Mathf.Epsilon) return Vector3.forward;

        return direction.normalized;
    }
}
