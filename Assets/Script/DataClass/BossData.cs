using System.Collections.Generic;

/// <summary>
/// ボスのマスターデータ1件分。BossData.csv の1行に対応する
/// </summary>
public class BossData
{
    /// <summary>ボスID（3xx）</summary>
    public int Id { get; }

    public string Name { get; }

    public int HP { get; }

    public int Power { get; }

    public int Defense { get; }

    /// <summary>所持技の ID（BossActionData.csv の ID）</summary>
    public IReadOnlyList<int> ActionIds { get; }

    public BossData(int id, string name, int hp, int power, int defense, IReadOnlyList<int> actionIds)
    {
        Id = id;
        Name = name;
        HP = hp;
        Power = power;
        Defense = defense;
        ActionIds = actionIds;
    }

    /// <summary>
    /// 戦闘用のデータを作成する
    /// </summary>
    public BattleCharaData CreateBattleCharaData()
    {
        return new BattleCharaData(HP, Power, Defense, ActionIds);
    }
}
