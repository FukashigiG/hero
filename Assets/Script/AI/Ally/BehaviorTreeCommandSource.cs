using System;
using UniRx;

/// <summary>
/// BT で入力を決める入力元。毎フレーム状況を集めて木を1回 Tick し、その結果を人間と同じ形式（MobCommand）で返す
/// </summary>
public class BehaviorTreeCommandSource : IMobCommandSource, IDisposable
{
    private const string NamePrefix = "BehaviorTree_";

    private readonly BattleSituationObserver _observer;
    private readonly AllyBrainContext _context;
    private readonly BtNode<AllyBrainContext> _root;
    private readonly CompositeDisposable _disposables = new CompositeDisposable();

    /// <param name="observer">自分から見た状況の観測</param>
    /// <param name="context">木全体で共有する情報</param>
    /// <param name="root">木の根（AllyTreeBuilder で作る）</param>
    public BehaviorTreeCommandSource(BattleSituationObserver observer, AllyBrainContext context, BtNode<AllyBrainContext> root)
    {
        _observer = observer;
        _context = context;
        _root = root;

        // 毎フレーム組み立てないよう、ここで1回だけ作る
        Name = NamePrefix + context.Style.Name;

        observer.WarningEnded
            .Subscribe(context.ReactionDelays.Forget)
            .AddTo(_disposables);
    }

    /// <summary>
    /// どの AI で動かしたか（ログの ai_type）。BT は共通のため、Style の名前で比較条件を区別する
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// 直近の ReadCommand で動いた末端ノードの名前（ログの bt_node 列）
    /// </summary>
    public string ActiveNodeName => _context.ActiveNodeName;

    public MobCommand ReadCommand()
    {
        _context.BeginFrame(_observer.Capture());
        _root.Tick(_context);

        return _context.Writer.Build();
    }

    /// <summary>
    /// 実行中の行動と押しっぱなしの入力を捨てる。人間の操作に切り替わり、AI の出力が使われなくなるときに呼ぶ
    /// </summary>
    public void ResetState()
    {
        _root.Abort(_context);
        _context.Writer.Clear();
        _context.ReactionDelays.Clear();
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }
}
