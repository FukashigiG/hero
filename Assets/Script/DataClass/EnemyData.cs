using System.Collections.Generic;

/// <summary>
/// 敵（ザコ・ボス共通）のマスターデータ1件分。EnemyData.csv の1行に対応する
/// </summary>
public class EnemyData
{
    /// <summary>敵ID。1xx がザコ、2xx がボス</summary>
    public int Id { get; }

    public string Name { get; }

    public int HP { get; }

    public int Power { get; }

    public int Defense { get; }

    /// <summary>所持技の ID（ActionData.csv / BossActionData.csv の ID）</summary>
    public IReadOnlyList<int> ActionIds { get; }

    public EnemyData(int id, string name, int hp, int power, int defense, IReadOnlyList<int> actionIds)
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
