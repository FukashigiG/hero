
public class ActionClassData
{
    public int ID {  get; private set; }
    public string animationID {  get; private set; }
    public int Combo {  get; private set; }
    public ActionUsageType UsageType {  get; private set; }
    public bool ChargeCancellable {  get; private set; }
    public ActionShapeType ShapeType { get; private set; }


    public ActionClassData(int _id, string _animID,int _combo, ActionUsageType _type, bool _chargeCancellable, ActionShapeType _shape)
    {
        ID = _id;
        animationID = _animID;
        Combo = _combo;
        UsageType = _type;
        ChargeCancellable = _chargeCancellable;
        ShapeType = _shape;
    }
}
