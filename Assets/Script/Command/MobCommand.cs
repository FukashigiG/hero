using UnityEngine;

/// <summary>
/// キャラ1体への1フレーム分の入力。
/// 人間の操作とAIの判断を同じ形で扱い、ログでもそのまま比べられるようにするための共通形式
/// </summary>
public readonly struct MobCommand
{
    // 毎フレーム配列を作らないよう、技（actions のインデックス）ごとの押下・解放をビットで持つ
    private readonly int _pressedMask;
    private readonly int _releasedMask;

    /// <summary>
    /// 移動方向（ワールド基準・水平）。
    /// MobCtrler は最後に入力された移動方向へ技を出すため、技の向きもこの値で決まる
    /// </summary>
    public Vector3 Move { get; }

    /// <param name="move">移動方向（ワールド基準）</param>
    /// <param name="pressedMask">このフレームに押された技のビット（<see cref="MaskOf"/> で作る）</param>
    /// <param name="releasedMask">このフレームに離された技のビット（<see cref="MaskOf"/> で作る）</param>
    public MobCommand(Vector3 move, int pressedMask, int releasedMask)
    {
        Move = move;
        _pressedMask = pressedMask;
        _releasedMask = releasedMask;
    }

    /// <summary>
    /// 技のインデックスに対応するビットを返す
    /// </summary>
    public static int MaskOf(int actionIndex)
    {
        return 1 << actionIndex;
    }

    /// <summary>
    /// このフレームに指定の技のボタンが押されたか
    /// </summary>
    public bool IsPressed(int actionIndex)
    {
        return (_pressedMask & MaskOf(actionIndex)) != 0;
    }

    /// <summary>
    /// このフレームに指定の技のボタンが離されたか
    /// </summary>
    public bool IsReleased(int actionIndex)
    {
        return (_releasedMask & MaskOf(actionIndex)) != 0;
    }
}
