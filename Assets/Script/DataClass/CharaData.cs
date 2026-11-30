using System.Collections.Generic;

/// <summary>
/// 味方キャラ・ザコ敵のマスターデータ1件分。CharaData.csv の1行に対応する
/// </summary>
public class CharaData
{
    /// <summary>キャラID。1xx が味方、2xx がザコ敵</summary>
    public int Id { get; }

    public string Name { get; }

    public int HP { get; }

    public int Power { get; }

    public int Defense { get; }

    /// <summary>所持技の ID（ActionData.csv の ID）。味方キャラは先頭から A/B/X/Y ボタンに対応する</summary>
    public IReadOnlyList<int> ActionIds { get; }

    public CharaData(int id, string name, int hp, int power, int defense, IReadOnlyList<int> actionIds)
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
