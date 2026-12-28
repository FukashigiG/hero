
public class ActionClassData
{
    public int ID {  get; private set; }
    public string animationID {  get; private set; }
    public int Combo {  get; private set; }
    public ActionUsageType UsageType {  get; private set; }
    public bool ChargeCancellable {  get; private set; }
    public ActionShapeType ShapeType { get; private set; }
    // ヒットした相手をノックバックさせるか
    public bool KnockBack { get; private set; }
    // 発動中、自分がノックバックを受けなくなるか（ダメージは通常どおり受ける）
    public bool SuperArmor { get; private set; }
    // 味方 AI がこの技を何に使うか
    public ActionAiRole AiRole { get; private set; }


    public ActionClassData(int _id, string _animID,int _combo, ActionUsageType _type, bool _chargeCancellable, ActionShapeType _shape, bool _knockBack, bool _superArmor, ActionAiRole _aiRole)
    {
        ID = _id;
        animationID = _animID;
        Combo = _combo;
        UsageType = _type;
        ChargeCancellable = _chargeCancellable;
        ShapeType = _shape;
        KnockBack = _knockBack;
        SuperArmor = _superArmor;
        AiRole = _aiRole;
    }
}
