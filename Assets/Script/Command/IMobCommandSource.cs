/// <summary>
/// キャラへの入力の出どころ。人間の操作か AI の判断かをここで差し替える
/// </summary>
public interface IMobCommandSource
{
    /// <summary>
    /// このフレームの入力を返す。1フレームに1回だけ呼ぶ（押下・解放は読んだ時点で消費される）
    /// </summary>
    MobCommand ReadCommand();
}
