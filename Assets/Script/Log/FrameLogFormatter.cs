using System.Text;
using UnityEngine;

/// <summary>
/// frames.csv の列の並びを決め、1フレーム分の状況と入力を1行に書く。
/// 値はワールド座標などの生の値のまま書き、距離などの計算は集計側（Analysis/）で行う
/// </summary>
public static class FrameLogFormatter
{
    // 味方は A/B/X/Y の4技。技の数が少ないキャラでも列の並びを揃えるため、常にこの数だけ列を作る
    private const int LoggedActionSlotCount = 4;

    /// <summary>
    /// frames.csv のヘッダー
    /// </summary>
    public static readonly string Header = BuildHeader();

    /// <summary>
    /// 1フレーム分の行を書く
    /// </summary>
    /// <param name="writer">frames.csv の書き出し先</param>
    /// <param name="frame">Time.frameCount</param>
    /// <param name="charaId">CharaData.csv 上のキャラ ID</param>
    /// <param name="source">入力元（PlayLogSource の値）</param>
    /// <param name="situation">入力を反映する前の状況</param>
    /// <param name="command">このフレームの入力</param>
    /// <param name="btNode">このフレームに動いた BT の末端ノード名。人間の操作なら空文字</param>
    public static void Write(CsvLogWriter writer, int frame, int charaId, string source, BattleSituation situation, MobCommand command, string btNode)
    {
        writer.Add(situation.Time).Add(frame).Add(charaId).Add(source);

        WriteSelf(writer, situation);
        WriteCommand(writer, command);
        WriteActionSlots(writer, situation);
        WriteWarnings(writer, situation);
        WriteBoss(writer, situation);
        WriteHealItem(writer, situation);
        writer.Add(btNode);

        writer.EndRow();
    }

    private static void WriteSelf(CsvLogWriter writer, BattleSituation situation)
    {
        MobState self = situation.Self;

        writer.Add(self.Position.x).Add(self.Position.z)
            .Add(self.Forward.x).Add(self.Forward.z)
            .Add(self.HpRate).Add(self.IsAlive)
            .Add(situation.IsSelfActable).Add(situation.IsSelfActing).Add(situation.IsSelfCharging)
            .Add(situation.SelfActionIndex);
    }

    private static void WriteCommand(CsvLogWriter writer, MobCommand command)
    {
        writer.Add(command.Move.x).Add(command.Move.z)
            .Add(ToMask(command, true)).Add(ToMask(command, false));
    }

    private static void WriteActionSlots(CsvLogWriter writer, BattleSituation situation)
    {
        var slots = situation.ActionSlots;

        for (int i = 0; i < LoggedActionSlotCount; i++)
        {
            if (i < slots.Count)
            {
                writer.Add(slots[i].RemainingCooltime).Add(slots[i].CanCombo);
            }
            else
            {
                writer.AddEmpty().AddEmpty();
            }
        }
    }

    private static void WriteWarnings(CsvLogWriter writer, BattleSituation situation)
    {
        writer.Add(situation.IsSelfInAnyWarning()).Add(situation.Warnings.Count);
    }

    private static void WriteBoss(CsvLogWriter writer, BattleSituation situation)
    {
        writer.Add(situation.HasBoss);

        if (!situation.HasBoss)
        {
            writer.AddEmpty().AddEmpty().AddEmpty().AddEmpty().AddEmpty().AddEmpty();
            return;
        }

        MobState boss = situation.Boss;
        writer.Add(boss.Position.x).Add(boss.Position.z)
            .Add(boss.Forward.x).Add(boss.Forward.z)
            .Add(boss.HpRate)
            .Add(situation.BossActionId);
    }

    // 「HP が何割で拾いに行くか」を人間のログから推定するため、AI が狙う条件（距離・予告）では絞らずに書く
    private static void WriteHealItem(CsvLogWriter writer, BattleSituation situation)
    {
        bool hasItem = situation.TryGetNearestHealItem(out Vector3 position);
        writer.Add(hasItem);

        if (!hasItem)
        {
            writer.AddEmpty().AddEmpty();
            return;
        }

        writer.Add(position.x).Add(position.z);
    }

    // MobCommand はビットを公開していないため、技ごとの判定から作り直す（集計側でビットを解く）
    private static int ToMask(MobCommand command, bool pressed)
    {
        int mask = 0;
        for (int i = 0; i < LoggedActionSlotCount; i++)
        {
            bool isOn = pressed ? command.IsPressed(i) : command.IsReleased(i);
            if (isOn) mask |= MobCommand.MaskOf(i);
        }

        return mask;
    }

    private static string BuildHeader()
    {
        var header = new StringBuilder();
        header.Append("time,frame,chara_id,source");
        header.Append(",x,z,fwd_x,fwd_z,hp,alive,actable,acting,charging,action_index");
        header.Append(",move_x,move_z,pressed,released");

        for (int i = 0; i < LoggedActionSlotCount; i++)
        {
            header.Append(",cd").Append(i).Append(",combo").Append(i);
        }

        header.Append(",in_warning,warning_count");
        header.Append(",has_boss,boss_x,boss_z,boss_fwd_x,boss_fwd_z,boss_hp,boss_action_id");
        header.Append(",has_heal_item,heal_item_x,heal_item_z");
        header.Append(",bt_node");

        return header.ToString();
    }
}
