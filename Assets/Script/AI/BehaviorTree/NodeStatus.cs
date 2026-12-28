/// <summary>
/// ビヘイビアツリーのノードを1回 Tick した結果
/// </summary>
public enum NodeStatus
{
    Success,
    Failure,

    /// <summary>まだ終わっておらず、次の Tick でも続ける</summary>
    Running
}
