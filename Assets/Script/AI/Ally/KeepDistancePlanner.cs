using UnityEngine;

/// <summary>
/// 参加者の癖に従って、ボスと保ちたい距離を決め、その距離を保つ移動方向を求める。
/// 遠ければ近づき、近ければ離れ、ちょうどよい距離に近いほどボスの周りを横に動く
/// </summary>
public class KeepDistancePlanner
{
    // 保ちたい距離を引き直す間隔（秒）。癖の距離も、この間隔で1件として数えている（metrics.py の KEEP_DISTANCE_INTERVAL）
    private const float TargetInterval = 2f;

    // 保ちたい距離との差がこれ（m）以上なら、まっすぐ近づく・離れる。これより小さければ、差に応じて横の動きを混ぜる。
    // 混ぜずに切り替えると、ボスが動いて差が変わり続ける間、境目の上で向きが何度も入れ替わって震える
    private const float BlendDistance = 0.5f;

    // ボスから離れてよい上限があるとき、横に動いているうちに超えないよう、この分（m）だけ内側を狙う
    private const float MaxDistanceMargin = 0.4f;

    // 動こうとしてもこの速さ（m/秒）に届かなければ、壁などに当たったとみなす
    private const float BlockedSpeed = 1f;

    // 壁などに当たったあと、横へ逃げ続ける時間（秒）
    private const float SidestepDuration = 0.5f;

    // 前回の呼び出しからこの時間（秒）以上空いたら、間に別の行動をしているため、進めたかを判定しない
    private const float ContinuousInterval = 0.1f;

    private readonly PersonaProfile _persona;
    private readonly System.Random _random;

    private float _targetDistance;
    private float _targetEndTime;
    private bool _wasBossActing;

    // 1 なら左回り、-1 なら右回り
    private float _sideSign = 1f;
    private float _sidestepEndTime;

    private bool _isMoving;
    private float _rhythmEndTime;

    private Vector3 _lastPosition;
    private Vector3 _lastMove;
    private float _lastTime;

    /// <param name="persona">使う癖</param>
    /// <param name="random">抽選に使う乱数</param>
    public KeepDistancePlanner(PersonaProfile persona, System.Random random)
    {
        _persona = persona;
        _random = random;
    }

    // いまボスと保ちたい距離（m、中心どうし）。一定時間ごとと、ボスが技を始めた・終えたときに引き直す
    private float GetTargetDistance(BattleSituation situation)
    {
        bool isBossActing = situation.BossActionId >= 0;
        if (situation.Time < _targetEndTime && isBossActing == _wasBossActing) return _targetDistance;

        PersonaTimingKind kind = isBossActing ? PersonaTimingKind.KeepDistanceActing : PersonaTimingKind.KeepDistanceOpen;

        // 癖の表に無いときは、いまの距離を保つ
        _targetDistance = Sample(kind, GetBossOffset(situation).magnitude);
        _targetEndTime = situation.Time + TargetInterval;
        _wasBossActing = isBossActing;

        return _targetDistance;
    }

    /// <summary>
    /// 間合いを取るための移動方向。止まるときはゼロ
    /// </summary>
    /// <param name="maxDistance">ボスからこの距離（m、中心どうし）より離れない</param>
    public Vector3 GetMove(BattleSituation situation, float maxDistance)
    {
        // 続けて動いている間に引き直すと、急に逆を向いて不自然なため、別の行動を挟んだときだけ引き直す
        if (situation.Time - _lastTime > ContinuousInterval) _sideSign = NextRate() < 0.5f ? 1f : -1f;

        if (IsBlocked(situation))
        {
            _sideSign = -_sideSign;
            _sidestepEndTime = situation.Time + SidestepDuration;
        }

        UpdateRhythm(situation.Time);
        Vector3 move = _isMoving ? GetDirection(situation, maxDistance) : Vector3.zero;

        _lastPosition = situation.Self.Position;
        _lastMove = move;
        _lastTime = situation.Time;
        return move;
    }

    private Vector3 GetDirection(BattleSituation situation, float maxDistance)
    {
        Vector3 toBoss = GetBossOffset(situation);
        Vector3 forward = toBoss.normalized;
        Vector3 side = Vector3.Cross(Vector3.up, forward) * _sideSign;

        if (situation.Time < _sidestepEndTime) return side;

        float target = Mathf.Min(GetTargetDistance(situation), maxDistance - MaxDistanceMargin);
        float forwardRate = Mathf.Clamp((toBoss.magnitude - target) / BlendDistance, -1f, 1f);
        float sideRate = Mathf.Sqrt(1f - forwardRate * forwardRate);

        return forward * forwardRate + side * sideRate;
    }

    private void UpdateRhythm(float time)
    {
        if (time < _rhythmEndTime) return;

        _isMoving = !_isMoving;
        _rhythmEndTime = time + Sample(_isMoving ? PersonaTimingKind.MoveRun : PersonaTimingKind.MoveStop, 0f);
    }

    private bool IsBlocked(BattleSituation situation)
    {
        float elapsed = situation.Time - _lastTime;
        if (elapsed <= 0f || elapsed > ContinuousInterval) return false;
        if (_lastMove == Vector3.zero || situation.Time < _sidestepEndTime) return false;
        if (!situation.IsSelfActable || situation.IsSelfActing || situation.IsSelfCharging) return false;

        Vector3 moved = AllyBrainContext.HorizontalOffset(_lastPosition, situation.Self.Position);
        return moved.magnitude < BlockedSpeed * elapsed;
    }

    private static Vector3 GetBossOffset(BattleSituation situation)
    {
        return AllyBrainContext.HorizontalOffset(situation.Self.Position, situation.Boss.Position);
    }

    private float Sample(PersonaTimingKind kind, float defaultValue)
    {
        return _persona.TryGetTiming(kind, out QuantileCurve curve) ? curve.Evaluate(NextRate()) : defaultValue;
    }

    private float NextRate()
    {
        return (float)_random.NextDouble();
    }
}
