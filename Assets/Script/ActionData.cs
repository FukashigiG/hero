

using Unity.VisualScripting;

public class ActionData
{
    public int ID {  get; private set; }
    public string Name {  get; private set; }
    public int ActTypeID {  get; private set; }
    public int Power {  get; private set; }
    public float Reach {  get; private set; }
    public float CoolTime {  get; private set; }
    public int Combo {  get; private set; }

    public ActionData(int _id, string _name, int _typeId, int _power, float _reach, float _coolTime, int _combo)
    {
        ID = _id;
        Name = _name; 
        ActTypeID = _typeId; 
        Power = _power; 
        Reach = _reach;
        CoolTime = _coolTime; 
        Combo = _combo;
    }

    public ActionData(ActionData bd)
    {
        ID = bd.ID;
        Name = bd.Name;
        ActTypeID = bd.ActTypeID;
        Power = bd.Power;
        Reach = bd.Reach;
        CoolTime = bd.CoolTime;
        Combo = bd.Combo;
    }
}
