"""プレイログを集計し、指標の CSV とグラフを output/ に書き出す。

使い方（プロジェクト直下で）:
    Analysis/.venv/Scripts/python Analysis/report.py
    Analysis/.venv/Scripts/python Analysis/report.py --logs PlayLogs --out Analysis/output
"""

import argparse
from pathlib import Path

import matplotlib

matplotlib.use("Agg")  # 画面を出さずにファイルへ描く
import matplotlib.pyplot as plt  # noqa: E402

from playlog import metrics  # noqa: E402
from playlog.load import DEFAULT_LOG_ROOT, load_action_master, load_logs  # noqa: E402

DEFAULT_OUTPUT = Path(__file__).resolve().parent / "output"


def main():
    parser = argparse.ArgumentParser(description="プレイログの集計")
    parser.add_argument("--logs", type=Path, default=DEFAULT_LOG_ROOT, help="PlayLogs フォルダ")
    parser.add_argument("--out", type=Path, default=DEFAULT_OUTPUT, help="出力先フォルダ")
    args = parser.parse_args()

    logs = load_logs(args.logs)
    master = load_action_master()
    frames = metrics.prepare_frames(logs)
    actions = metrics.prepare_actions(logs, master)

    weights = metrics.participant_weights(frames)
    reactions = metrics.reaction_times(logs, frames, actions)
    punish = metrics.punish_latency(frames, actions)
    charges = metrics.charge_times(frames, actions)
    pickups = metrics.heal_pickups(frames)
    tables = {
        "participant_weights": weights,
        "reaction_times": reactions,
        "evade_timing_summary": metrics.evade_timing_summary(reactions, weights),
        "action_usage": metrics.action_usage(frames, actions),
        "action_by_situation": metrics.action_by_situation(frames, actions),
        "action_by_situation_pooled": metrics.action_by_situation_pooled(frames, actions, weights),
        "charge_times": charges,
        "heal_pickups": pickups,
        "heal_seek_by_hp": metrics.heal_seek_by_hp(frames, pickups, weights),
        "action_by_hp": metrics.action_by_hp(frames, actions),
        "hp_summary": metrics.hp_summary(frames, actions, reactions, punish),
        "hp_boss_hp_summary": metrics.hp_boss_hp_summary(frames, actions, reactions, punish),
        "punish_latency": punish,
        "movement_summary": metrics.movement_summary(frames),
        "performance_summary": metrics.performance_summary(logs, frames, reactions),
    }

    args.out.mkdir(parents=True, exist_ok=True)
    for name, table in tables.items():
        # Excel で開いても文字化けしないよう BOM 付きで書く
        table.to_csv(args.out / f"{name}.csv", index=False, encoding="utf-8-sig")

    plot_histogram_by_participant(reactions.dropna(subset=["reaction_time"]), "reaction_time",
                                  "Reaction time to warning (s)", args.out / "reaction_time_hist.png")
    plot_histogram_by_participant(frames[frames["alive"] == 1].dropna(subset=["boss_distance"]), "boss_distance",
                                  "Distance to boss (m)", args.out / "boss_distance_hist.png")
    plot_histogram_by_participant(punish.dropna(subset=["latency"]), "latency",
                                  "Attack latency after boss action (s)", args.out / "punish_latency_hist.png")
    plot_histogram_by_participant(reactions.dropna(subset=["evade_remaining"]), "evade_remaining",
                                  "Time left before attack when evading (s)", args.out / "evade_remaining_hist.png")
    if not charges.empty:
        plot_histogram_by_participant(charges[charges["outcome"] == "fired"], "charge_seconds",
                                      "Charge duration (s)", args.out / "charge_time_hist.png")

    print(f"セッション数: {len(logs.sessions)}  出力先: {args.out}")


def plot_histogram_by_participant(df, column, label, path, source="Human"):
    """入力元（既定は人間）について、参加者ごとの分布を重ねて描く"""
    df = df[df["source"] == source]
    fig, ax = plt.subplots(figsize=(7, 4))

    if df.empty:
        ax.text(0.5, 0.5, "no data", ha="center", va="center")
    else:
        bins = 30
        for participant, group in df.groupby("participant_id"):
            ax.hist(group[column], bins=bins, range=(df[column].min(), df[column].max()),
                    density=True, histtype="step", label=str(participant))
        ax.legend(title="participant")

    ax.set_xlabel(label)
    ax.set_ylabel("density")
    ax.set_title(f"{label} [{source}]")
    fig.tight_layout()
    fig.savefig(path, dpi=120)
    plt.close(fig)


if __name__ == "__main__":
    main()
