using System;
using UnityEngine;

/// <summary>
/// 人間の操作をコマンドにする入力元。
/// ボタンはイベントで届くため、次に読まれるまでためておく
/// </summary>
public class PlayerCommandBuffer : IMobCommandSource
{
    // 移動は押しっぱなしの状態なので、読まれた瞬間の値を取りに行く（ためておくと1フレーム遅れるため）
    private readonly Func<Vector3> _readMove;

    private int _pressedMask;
    private int _releasedMask;

    /// <param name="readMove">現在の移動入力（ワールド基準）を返す関数</param>
    public PlayerCommandBuffer(Func<Vector3> readMove)
    {
        _readMove = readMove;
    }

    /// <summary>
    /// 技のボタンが押されたことを記録する
    /// </summary>
    public void Press(int actionIndex)
    {
        _pressedMask |= MobCommand.MaskOf(actionIndex);
    }

    /// <summary>
    /// 技のボタンが離されたことを記録する
    /// </summary>
    public void Release(int actionIndex)
    {
        _releasedMask |= MobCommand.MaskOf(actionIndex);
    }

    public MobCommand ReadCommand()
    {
        var command = new MobCommand(_readMove(), _pressedMask, _releasedMask);

        // 押下・解放はその瞬間だけの入力なので、一度読まれたら消す
        _pressedMask = 0;
        _releasedMask = 0;

        return command;
    }
}
