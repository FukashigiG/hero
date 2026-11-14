using System.Collections.Generic;

public class BattleCharaData
{
    // 各種ステータスと技の情報を持つ
    // 技の数はキャラによって異なる（味方は4つ、ボスはそれ以上も持てる）

    // 戦闘移行時に元のキャラのデータを元に作成される

    // エクセル的なデータを元にこのクラスをnew()で作成

    int hp;
    int power;
    int defense;
    int speed;

    ActionData[] actions;

    public int HP => hp;
    public int Power => power;
    public int Defense => defense;
    public int Speed => speed;

    /// <summary>
    /// 所持している技。味方キャラは 0～3 が A/B/X/Y ボタンに対応する
    /// </summary>
    public IReadOnlyList<ActionData> Actions => actions;

    // 既存の呼び出し元（味方・ザコ敵）向け。従来どおり4つの技を持たせる
    public BattleCharaData(int _hp, int _power, int _defence, int firstID = 101, int _speed = 10)
        : this(_hp, _power, _defence, new[] { firstID, 104, 102, 105 }, _speed)
    {
    }

    /// <summary>
    /// 任意の数の技を持たせて作成する
    /// </summary>
    /// <param name="actionIDs">技のID（ActionData.csv / BossActionData.csv のID）</param>
    public BattleCharaData(int _hp, int _power, int _defence, IReadOnlyList<int> actionIDs, int _speed = 10)
    {
        hp = _hp;
        power = _power;
        defense = _defence;
        speed = _speed;

        // csvデータ内のデータから、指定されたidのものを元に、ActionDataを持ってくる
        actions = new ActionData[actionIDs.Count];

        for (int i = 0; i < actionIDs.Count; i++)
        {
            actions[i] = ActionDataReader.Instanse.GetActionData(actionIDs[i]);
        }
    }
}
