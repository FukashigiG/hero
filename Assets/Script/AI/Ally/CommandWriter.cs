using UnityEngine;

/// <summary>
/// BT のノードが出した1フレーム分の入力をためて、MobCommand にまとめる。
/// AI も人間と同じ「移動＋ボタンの押す/離す」だけで動かすための出口
/// </summary>
public class CommandWriter
{
    private Vector3 _move;
    private int _pressedMask;
    private int _releasedMask;

    // 押しっぱなしのボタン。打ち切られたときに離し忘れないよう覚えておく
    private int _heldMask;

    // このフレームに Tap したボタン。人間の「押して離す」とログの形を揃えるため、次のフレームに離す
    private int _tappedMask;
    private int _pendingTapReleaseMask;

    /// <summary>
    /// このフレームの移動方向を決める。最後に呼んだ値が使われる
    /// </summary>
    public void SetMove(Vector3 move)
    {
        _move = move;
    }

    /// <summary>
    /// ボタンを押して、次のフレームに離す（Normal の技用）
    /// </summary>
    public void Tap(int actionIndex)
    {
        int mask = MobCommand.MaskOf(actionIndex);
        _pressedMask |= mask;
        _tappedMask |= mask;
    }

    /// <summary>
    /// ボタンを押したままにする（Charge / Press の技用）。Release か ReleaseAll で離す
    /// </summary>
    public void Hold(int actionIndex)
    {
        int mask = MobCommand.MaskOf(actionIndex);
        _pressedMask |= mask;
        _heldMask |= mask;
    }

    /// <summary>
    /// Hold したボタンを離す。
    /// 人間の操作から切り替わった直後など、AI が押した覚えのないチャージも止められるよう、押した記録が無くても離す入力を出す
    /// </summary>
    public void Release(int actionIndex)
    {
        int mask = MobCommand.MaskOf(actionIndex);

        _releasedMask |= mask;
        _heldMask &= ~mask;
    }

    /// <summary>
    /// このフレームの入力を MobCommand にして返し、次のフレームに備えて移動と押下をリセットする
    /// </summary>
    public MobCommand Build()
    {
        var command = new MobCommand(_move, _pressedMask, _releasedMask | _pendingTapReleaseMask);

        _pendingTapReleaseMask = _tappedMask;
        _tappedMask = 0;
        _move = Vector3.zero;
        _pressedMask = 0;
        _releasedMask = 0;

        return command;
    }

    /// <summary>
    /// 押しっぱなしの状態も含めてすべて忘れる。入力元を人間に切り替えたときなど、出力が使われなくなるときに呼ぶ
    /// </summary>
    public void Clear()
    {
        _move = Vector3.zero;
        _pressedMask = 0;
        _releasedMask = 0;
        _heldMask = 0;
        _tappedMask = 0;
        _pendingTapReleaseMask = 0;
    }
}
