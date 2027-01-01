"""プレイログ（PlayLogs/<session_id>/ の CSV）とマスターデータの読み込み。

Unity 側の書き出し: Assets/Script/Log/（FrameLogFormatter, EventLogFormatter, PlayLogSession）
"""

from dataclasses import dataclass
from pathlib import Path

import pandas as pd

PROJECT_ROOT = Path(__file__).resolve().parents[2]
DEFAULT_LOG_ROOT = PROJECT_ROOT / "PlayLogs"
DATA_ROOT = PROJECT_ROOT / "Assets" / "Data"

# 回避行動として扱う技のクラス（ActionClassData.csv の ClassName）
EVASIVE_ACTION_CLASSES = {"Act_Rolling", "Act_Guard"}


@dataclass
class PlayLogs:
    """全セッションを結合したログ。どの表にも session_id 列が付く"""

    sessions: pd.DataFrame
    frames: pd.DataFrame
    events: pd.DataFrame


def load_logs(log_root: Path = DEFAULT_LOG_ROOT) -> PlayLogs:
    """log_root 以下の全セッションを読み込む。session.csv が無いもの（記録中に異常終了したもの）は飛ばす"""
    sessions, frames, events = [], [], []

    for session_dir in sorted(p for p in Path(log_root).iterdir() if p.is_dir()):
        session_file = session_dir / "session.csv"
        if not session_file.exists():
            print(f"[skip] session.csv がありません: {session_dir.name}")
            continue

        session = _read_csv(session_file)
        session_id = session.loc[0, "session_id"]

        frame = _read_csv(session_dir / "frames.csv")
        event = _read_csv(session_dir / "events.csv")
        frame.insert(0, "session_id", session_id)
        event.insert(0, "session_id", session_id)

        sessions.append(session)
        frames.append(frame)
        events.append(event)

    if not sessions:
        raise FileNotFoundError(f"セッションが見つかりません: {log_root}")

    return PlayLogs(
        sessions=pd.concat(sessions, ignore_index=True),
        frames=pd.concat(frames, ignore_index=True),
        events=pd.concat(events, ignore_index=True),
    )


def load_action_master() -> pd.DataFrame:
    """ActionData.csv に ActionClassData.csv を結合し、回避行動かどうか（is_evasive）を付ける"""
    actions = _read_csv(DATA_ROOT / "ActionData.csv")
    classes = _read_csv(DATA_ROOT / "ActionClassData.csv")

    merged = actions.merge(
        classes[["ID", "ClassName", "UsageType", "Combo"]].rename(columns={"ID": "ActTypeID"}),
        on="ActTypeID",
        how="left",
    )
    merged["is_evasive"] = merged["ClassName"].isin(EVASIVE_ACTION_CLASSES)

    return merged.rename(columns={"ID": "action_id", "Name": "action_name"})


def _read_csv(path: Path) -> pd.DataFrame:
    # Unity 側もマスターデータも UTF-8（BOM 付き）
    return pd.read_csv(path, encoding="utf-8-sig")
