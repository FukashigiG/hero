"""プレイログから参加者ごとの癖を計算し、ゲームが読む CSV を Assets/Data/ に書き出す。

使い方（プロジェクト直下で）:
    Analysis/.venv/Scripts/python Analysis/build_model.py
    Analysis/.venv/Scripts/python Analysis/build_model.py --exclude P03 --out Analysis/output/model_without_P03
"""

import argparse
from pathlib import Path

from playlog.load import DATA_ROOT, DEFAULT_LOG_ROOT, PlayLogs, load_action_master, load_logs
from playlog.model import build_model

# 小数点以下の桁数。ログの時刻と同じ細かさにする
DECIMALS = 4


def main():
    parser = argparse.ArgumentParser(description="統計モデル（参加者ごとの癖）の作成")
    parser.add_argument("--logs", type=Path, default=DEFAULT_LOG_ROOT, help="PlayLogs フォルダ")
    parser.add_argument("--out", type=Path, default=DATA_ROOT, help="出力先フォルダ")
    parser.add_argument("--exclude", nargs="*", default=[], metavar="ID", help="モデルに使わない参加者（評価用）")
    args = parser.parse_args()

    # 評価用のモデルで、ゲームが使うモデルを上書きしないようにする
    if args.exclude and args.out.resolve() == DATA_ROOT.resolve():
        parser.error("--exclude を使うときは、--out で Assets/Data 以外の出力先を指定してください")

    logs = exclude_participants(load_logs(args.logs), args.exclude)
    tables = build_model(logs, load_action_master())

    args.out.mkdir(parents=True, exist_ok=True)
    for name, table in tables.items():
        # Assets/Data の他の CSV と同じく、BOM 付き UTF-8・CRLF で書く
        table.round(DECIMALS).to_csv(args.out / f"{name}.csv", index=False, encoding="utf-8-sig", lineterminator="\r\n")
        print(f"{name}.csv: {len(table)} 行")
    print(f"出力先: {args.out}")


def exclude_participants(logs: PlayLogs, excluded: list) -> PlayLogs:
    unknown = set(excluded) - set(logs.sessions["participant_id"])
    if unknown:
        raise ValueError(f"ログに無い参加者です: {sorted(unknown)}")

    sessions = logs.sessions[~logs.sessions["participant_id"].isin(excluded)]
    kept = sessions["session_id"]
    return PlayLogs(
        sessions=sessions.reset_index(drop=True),
        frames=logs.frames[logs.frames["session_id"].isin(kept)].reset_index(drop=True),
        events=logs.events[logs.events["session_id"].isin(kept)].reset_index(drop=True),
    )


if __name__ == "__main__":
    main()
