
public class ActionData
{
    public int ID {  get; private set; }
    public string Name {  get; private set; }
    public ActionClassData ActClassInfo {  get; private set; }
    public int Power {  get; private set; }
    public float Reach {  get; private set; }
    public float CoolTime {  get; private set; }

    public ActionData(int _id, string _name, ActionClassData _classData, int _power, float _reach, float _coolTime)
    {
        ID = _id;
        Name = _name; 
        ActClassInfo = _classData; 
        Power = _power; 
        Reach = _reach;
        CoolTime = _coolTime; 
    }

    public ActionData(ActionData bd)
    {
        ID = bd.ID;
        Name = bd.Name;
        ActClassInfo = bd.ActClassInfo;
        Power = bd.Power;
        Reach = bd.Reach;
        CoolTime = bd.CoolTime;
    }
}
