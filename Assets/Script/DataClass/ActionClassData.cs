
public class ActionClassData
{
    public int ID {  get; private set; }
    //public ActionBase action { get; private set; }
    public int Combo {  get; private set; }
    public ActionUsageType UsageType {  get; private set; }


    public ActionClassData(int _id, int _combo, ActionUsageType _type)
    {
        ID = _id;
        Combo = _combo;
        UsageType = _type;
    }
}
