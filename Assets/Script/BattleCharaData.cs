using UnityEngine;

public class BattleCharaData
{
    // 各種ステータスや4つの技の情報を持つ

    // 戦闘移行時に元のキャラのデータを元に作成される

    // エクセル的なデータを元にこのクラスをnew()で作成

    int hp;
    int power;
    int defense;
    int speed;

    ActionData action_A;
    ActionData action_B;
    ActionData action_X;
    ActionData action_Y;

    public int HP => hp;
    public int Power => power;
    public int Defense => defense;
    public int Speed => speed;

    public ActionData Action_A => action_A;
    public ActionData Action_B => action_B;
    public ActionData Action_X => action_X;
    public ActionData Action_Y => action_Y;

    public BattleCharaData(int _hp, int _power, int _defence, int firstID = 101, int _speed = 10)
    {
        // 後々引数を設定してそっから変数を設定したい
        
        hp = _hp;
        power = _power;
        defense = _defence;
        speed = _speed;

        // csvデータ内のデータから、任意の数値のidのものを元に、ActionDataを持ってくる
        // action_A = 「何かしらのstaticクラス.static関数(id)」

        action_A = ActionDataReader.Instanse.GetActionData(firstID);
        action_B = ActionDataReader.Instanse.GetActionData(104);
        action_X = ActionDataReader.Instanse.GetActionData(102);
        action_Y = ActionDataReader.Instanse.GetActionData(105);
    }
}
