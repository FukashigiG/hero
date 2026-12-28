"""プレイログから「人間らしさ」の指標を計算する。

どの表も source 列（Human / AI）を持つので、人間のログと AI のログを同じ関数で集計できる
（段階5の比較で、同じ定義の指標を使うため）。
"""

import numpy as np
import pandas as pd

from .load import PlayLogs

# 予告が消えた（攻撃が出た）瞬間とダメージ通知は前後しうるため、少し後までを「その予告での被弾」とみなす（秒）
HIT_WINDOW_MARGIN = 0.2

# ボスの技が終わってから、この秒数以内に攻撃を始めたら「隙を突いた」とみなす
PUNISH_WINDOW = 3.0

# ボスとの距離の区切り（m）。状況ごとの技の選び方（段階4）に使う
DISTANCE_BINS = [0, 2, 4, 6, 8, 12, np.inf]

# HP の割合がこの値以下なら low、超えていれば high。
# 区分を増やすと1区分あたりのデータが足りなくなるため2つだけにする（既定値は BTのみ条件の回復しきい値と同じ）
HP_LOW_MAX = 0.5

# ボスの残り HP の割合がこの値以下なら low、超えていれば high。
# 「あと少しで倒せる」と感じる終盤を分けるための値で、自分の HP のしきい値とは意味が違うため別に持つ
BOSS_HP_LOW_MAX = 0.15

KEY = ["session_id", "chara_id"]


# ---------------------------------------------------------------- 共通の前処理


def prepare_frames(logs: PlayLogs) -> pd.DataFrame:
    """frames に、前フレームからの経過時間（dt）・ボスとの距離・距離の区分・自分とボスの HP の区分・参加者 ID を足す"""
    frames = logs.frames.sort_values(KEY + ["frame"]).copy()

    frames["dt"] = frames.groupby(KEY)["time"].diff().fillna(0.0)
    frames["boss_distance"] = np.hypot(frames["x"] - frames["boss_x"], frames["z"] - frames["boss_z"])
    frames["distance_bin"] = pd.cut(frames["boss_distance"], DISTANCE_BINS, right=False)
    # 倒れている間（HP 0）はどちらの区分にも入れない（NaN になり、集計から外れる）
    frames["hp_band"] = pd.cut(frames["hp"], [0, HP_LOW_MAX, np.inf], labels=["low", "high"])
    # ボスがいない間と、倒した後（HP 0）も同じく NaN になる
    frames["boss_hp_band"] = pd.cut(frames["boss_hp"], [0, BOSS_HP_LOW_MAX, np.inf], labels=["low", "high"])
    frames["boss_acting"] = frames["boss_action_id"].fillna(-1) != -1
    frames["moving"] = (frames["move_x"] != 0) | (frames["move_z"] != 0)

    return _with_participant(frames, logs)


def prepare_actions(logs: PlayLogs, master: pd.DataFrame) -> pd.DataFrame:
    """発動した技のイベントに、技の名前と回避行動かどうかを付ける"""
    actions = logs.events[logs.events["type"] == "ActionStarted"].copy()
    actions["action_id"] = actions["action_id"].astype(int)
    actions = actions.merge(master[["action_id", "action_name", "is_evasive"]], on="action_id", how="left")

    return _with_participant(actions, logs)


def _with_participant(df: pd.DataFrame, logs: PlayLogs) -> pd.DataFrame:
    info = logs.sessions[["session_id", "participant_id", "skill_level"]]
    return df.merge(info, on="session_id", how="left")


# ---------------------------------------------------------------- 反応時間


def reaction_times(logs: PlayLogs, frames: pd.DataFrame, actions: pd.DataFrame) -> pd.DataFrame:
    """自分が範囲内にいた攻撃予告ごとに、最初の回避行動までの時間と結果を出す。

    回避行動 = 回避系の技（回避・ガード）の発動、または予告範囲から出たこと の早いほう。
    outcome: hit（被弾）/ avoided（回避で無効化）/ safe（当たらなかった）
    hp_band / boss_hp_band: 予告が出た時点の自分 / ボスの HP の区分（その予告で被弾して減る前の値）
    """
    events = logs.events
    starts = events[events["type"] == "WarningStarted"]
    ends = events[events["type"] == "WarningEnded"][KEY + ["warning_id", "time"]].rename(columns={"time": "end_time"})
    warnings = starts.merge(ends, on=KEY + ["warning_id"], how="left")
    targeted = warnings[warnings["in_area"] == 1]

    evasive_by_chara = _group_times(actions[actions["is_evasive"]], extra=["action_name"])
    outside_by_chara = _group_times(frames[frames["in_warning"] == 0])
    damaged_by_chara = _group_times(events[events["type"] == "Damaged"])
    avoided_by_chara = _group_times(events[events["type"] == "Avoided"])

    rows = []
    for w in targeted.itertuples(index=False):
        key = (w.session_id, w.chara_id)
        start, end = w.time, w.end_time
        if np.isnan(end):
            continue  # 記録の終わりで予告が消えなかったもの

        evade_time, evade_name = _first_between(evasive_by_chara.get(key), start, end, "action_name")
        leave_time, _ = _first_between(outside_by_chara.get(key), start, end)

        response, response_time = _earliest(("action:" + str(evade_name), evade_time), ("leave", leave_time))

        rows.append(
            {
                "session_id": w.session_id,
                "chara_id": w.chara_id,
                "source": w.source,
                "warning_id": int(w.warning_id),
                "shape": w.shape,
                "start_time": start,
                "warning_duration": end - start,
                "response": response,
                "reaction_time": response_time - start if response_time is not None else np.nan,
                "outcome": _outcome(damaged_by_chara.get(key), avoided_by_chara.get(key), start, end),
            }
        )

    return _with_participant(_with_hp_bands(pd.DataFrame(rows), frames), logs)


def _with_hp_bands(reactions: pd.DataFrame, frames: pd.DataFrame) -> pd.DataFrame:
    """予告が出た時刻の直前のフレームから hp_band と boss_hp_band を付ける"""
    if reactions.empty:
        return reactions.assign(hp_band=None, boss_hp_band=None)

    bands = frames[KEY + ["time", "hp_band", "boss_hp_band"]].rename(columns={"time": "start_time"}).sort_values("start_time")
    return pd.merge_asof(reactions.sort_values("start_time"), bands, on="start_time", by=KEY).sort_values(
        KEY + ["start_time"], ignore_index=True
    )


def _group_times(df: pd.DataFrame, extra=None) -> dict:
    cols = ["time"] + (extra or [])
    return {key: group[cols].sort_values("time") for key, group in df.groupby(KEY)}


def _first_between(df, start, end, value_col=None):
    if df is None:
        return None, None
    hit = df[(df["time"] > start) & (df["time"] < end)]
    if hit.empty:
        return None, None
    first = hit.iloc[0]
    return first["time"], (first[value_col] if value_col else None)


def _earliest(*candidates):
    valid = [(name, t) for name, t in candidates if t is not None]
    if not valid:
        return "none", None
    return min(valid, key=lambda c: c[1])


def _outcome(damaged, avoided, start, end):
    def any_between(df):
        return df is not None and ((df["time"] >= start) & (df["time"] <= end + HIT_WINDOW_MARGIN)).any()

    if any_between(damaged):
        return "hit"
    if any_between(avoided):
        return "avoided"
    return "safe"


# ---------------------------------------------------------------- 技の使い方


def action_usage(frames: pd.DataFrame, actions: pd.DataFrame) -> pd.DataFrame:
    """技ごとの使用回数と1分あたりの回数（その入力元で動いていた時間あたり）"""
    minutes = frames.groupby(["session_id", "participant_id", "chara_id", "source"])["dt"].sum() / 60.0
    counts = actions.groupby(["session_id", "participant_id", "chara_id", "source", "action_id", "action_name"]).size()

    usage = counts.rename("count").reset_index()
    usage = usage.merge(minutes.rename("minutes").reset_index(), on=["session_id", "participant_id", "chara_id", "source"])
    usage["per_minute"] = usage["count"] / usage["minutes"]

    return usage


def action_by_situation(frames: pd.DataFrame, actions: pd.DataFrame) -> pd.DataFrame:
    """状況（ボスとの距離 × ボスが技を使っているか）ごとの技の選び方。

    rate_per_sec: その状況にいた1秒あたりに技を出した回数（いつ出すか）
    share: その状況で出した技のうち、その技が占める割合（何を出すか）
    """
    return _action_choice(frames, actions, ["distance_bin", "boss_acting"])


def _action_choice(frames: pd.DataFrame, actions: pd.DataFrame, situation_cols: list) -> pd.DataFrame:
    """situation_cols で分けた状況ごとに、技を出す頻度（rate_per_sec）と割合（share）を出す"""
    group = ["participant_id", "source"] + situation_cols

    time_in_situation = frames.groupby(group, observed=True)["dt"].sum().rename("seconds")

    # 技を出したフレームの状況（記録は入力を反映する前に書くので、同じフレームの行が「出す直前の状況」）
    situated = actions.merge(frames[KEY + ["frame"] + situation_cols], on=KEY + ["frame"], how="inner")
    counts = situated.groupby(group + ["action_name"], observed=True).size().rename("count").reset_index()

    result = counts.merge(time_in_situation.reset_index(), on=group, how="left")
    result["rate_per_sec"] = result["count"] / result["seconds"]
    result["share"] = result["count"] / result.groupby(group, observed=True)["count"].transform("sum")

    return result


def punish_latency(frames: pd.DataFrame, actions: pd.DataFrame) -> pd.DataFrame:
    """ボスの技が終わってから、攻撃（回避系以外の技）を始めるまでの時間。PUNISH_WINDOW 内に攻撃しなければ NaN"""
    attacks = _group_times(actions[~actions["is_evasive"]])

    rows = []
    for key, group in frames.groupby(KEY):
        boss_acting = group["boss_acting"].to_numpy()
        # 前のフレームでは技を使っていて、このフレームで使っていない = ボスの技が終わった
        ended = group[np.r_[False, boss_acting[:-1] & ~boss_acting[1:]]]

        for row in ended.itertuples(index=False):
            attack_time, _ = _first_between(attacks.get(key), row.time, row.time + PUNISH_WINDOW)
            rows.append(
                {
                    "session_id": row.session_id,
                    "participant_id": row.participant_id,
                    "chara_id": row.chara_id,
                    "source": row.source,
                    "boss_end_time": row.time,
                    "boss_distance": row.boss_distance,
                    "hp_band": row.hp_band,
                    "boss_hp_band": row.boss_hp_band,
                    "latency": attack_time - row.time if attack_time is not None else np.nan,
                }
            )

    return pd.DataFrame(rows)


# ---------------------------------------------------------------- 移動


def movement_summary(frames: pd.DataFrame) -> pd.DataFrame:
    """移動の癖。自由に動ける（技の最中・ノックバック中でない）フレームだけで測る。

    idle_ratio: 動ける状態で止まっていた時間の割合
    turn_speed_deg: 移動中の向きの変わる速さ（度/秒）の平均。小さいほど滑らか
    move_burst_mean: 移動入力が途切れずに続いた時間の平均（秒）
    """
    free = _free_frames(frames)

    rows = []
    for (session_id, participant_id, chara_id, source), group in free.groupby(
        ["session_id", "participant_id", "chara_id", "source"]
    ):
        seconds = group["dt"].sum()
        idle_seconds = group.loc[~group["moving"], "dt"].sum()

        rows.append(
            {
                "session_id": session_id,
                "participant_id": participant_id,
                "chara_id": chara_id,
                "source": source,
                "free_seconds": seconds,
                "idle_ratio": idle_seconds / seconds if seconds > 0 else np.nan,
                "turn_speed_deg": _mean_turn_speed(group),
                "move_burst_mean": _mean_burst_length(group),
            }
        )

    return pd.DataFrame(rows)


def _free_frames(frames: pd.DataFrame) -> pd.DataFrame:
    """自由に動ける（生きていて、技の最中・ノックバック中・チャージ中でない）フレーム"""
    return frames[(frames["alive"] == 1) & (frames["actable"] == 1) & (frames["acting"] == 0) & (frames["charging"] == 0)]


def _mean_turn_speed(group: pd.DataFrame) -> float:
    angle = np.degrees(np.arctan2(group["move_z"], group["move_x"]))
    turn = (angle.diff() + 180) % 360 - 180  # -180～180 に折り返す
    # 連続して動いていたフレーム同士だけを比べる（止まる・動き出すときの向きの飛びを除く）
    both_moving = group["moving"] & group["moving"].shift(fill_value=False)
    valid = both_moving & (group["dt"] > 0)

    if not valid.any():
        return np.nan
    return float((turn[valid].abs() / group["dt"][valid]).mean())


def _mean_burst_length(group: pd.DataFrame) -> float:
    run_id = (group["moving"] != group["moving"].shift()).cumsum()
    bursts = group[group["moving"]].groupby(run_id[group["moving"]])["dt"].sum()

    return float(bursts.mean()) if not bursts.empty else np.nan


# ---------------------------------------------------------------- HP による違い


def action_by_hp(frames: pd.DataFrame, actions: pd.DataFrame) -> pd.DataFrame:
    """HP の区分 × ボスが技を使っているか ごとの技の選び方。列の意味は action_by_situation と同じ。

    データが細かく分かれすぎるため、ボスとの距離とは掛け合わせない
    """
    return _action_choice(frames, actions, ["hp_band", "boss_acting"])


def hp_summary(frames: pd.DataFrame, actions: pd.DataFrame, reactions: pd.DataFrame, punish: pd.DataFrame) -> pd.DataFrame:
    """自分の HP の区分ごとの攻め方・避け方。列の意味は _summary_by_bands を参照"""
    return _summary_by_bands(frames, actions, reactions, punish, ["hp_band"])


def hp_boss_hp_summary(
    frames: pd.DataFrame, actions: pd.DataFrame, reactions: pd.DataFrame, punish: pd.DataFrame
) -> pd.DataFrame:
    """自分の HP × ボスの HP の4区分ごとの攻め方・避け方。列の意味は _summary_by_bands を参照。

    終盤は自分の HP も減っていることが多く、ボスの HP だけで分けると
    「ボスが瀕死だから攻める」と「自分が瀕死だから守る」が混ざるため、掛け合わせて分ける
    """
    return _summary_by_bands(frames, actions, reactions, punish, ["hp_band", "boss_hp_band"])


def _summary_by_bands(
    frames: pd.DataFrame, actions: pd.DataFrame, reactions: pd.DataFrame, punish: pd.DataFrame, band_cols: list
) -> pd.DataFrame:
    """参加者 × 入力元 × band_cols の区分ごとに、攻め方・避け方の指標を並べる（HP で行動が変わるかを見るため）。

    seconds / warnings / boss_openings: それぞれの指標の元になったデータの量。少なければ差があっても当てにしない
    attacks_in_boss_action_per_minute: ボスが技を使っている間1分あたりの攻撃回数（リスクを取る度合い）
    punish_rate: ボスの技が終わってから PUNISH_WINDOW 内に攻撃した割合
    """
    group = ["participant_id", "source"] + band_cols

    def seconds_of(df):
        return df.groupby(group, observed=True)["dt"].sum()

    situated = actions.merge(frames[KEY + ["frame", "boss_acting"] + band_cols], on=KEY + ["frame"], how="inner")
    attacks = situated[~situated["is_evasive"]]
    free = _free_frames(frames)

    def count_of(df):
        return df.groupby(group, observed=True).size()

    summary = pd.DataFrame({"seconds": seconds_of(frames)})
    boss_seconds = seconds_of(frames[frames["boss_acting"]])

    def per_minute(df, seconds):
        # 1回も出していない区分は、欠損ではなく 0 回とする
        return count_of(df).reindex(summary.index, fill_value=0) / (seconds.reindex(summary.index) / 60.0)

    summary["attacks_per_minute"] = per_minute(attacks, summary["seconds"])
    summary["attacks_in_boss_action_per_minute"] = per_minute(attacks[attacks["boss_acting"]], boss_seconds)
    summary["evasions_per_minute"] = per_minute(situated[situated["is_evasive"]], summary["seconds"])
    summary["boss_distance_median"] = frames.groupby(group, observed=True)["boss_distance"].median()
    summary["idle_ratio"] = seconds_of(free[~free["moving"]]).reindex(summary.index, fill_value=0) / seconds_of(free)

    if not reactions.empty:
        by_hp = reactions.groupby(group, observed=True)
        summary["warnings"] = by_hp.size()
        summary["reaction_time_median"] = by_hp["reaction_time"].median()
        summary["hit_rate"] = by_hp["outcome"].agg(lambda o: (o == "hit").mean())

    if not punish.empty:
        by_hp = punish.groupby(group, observed=True)["latency"]
        summary["boss_openings"] = by_hp.size()
        summary["punish_rate"] = by_hp.agg(lambda s: s.notna().mean())
        summary["punish_latency_median"] = by_hp.median()

    return summary.reset_index()


# ---------------------------------------------------------------- 上手さ


def performance_summary(logs: PlayLogs, frames: pd.DataFrame, reactions: pd.DataFrame) -> pd.DataFrame:
    """セッション × キャラ × 入力元ごとの上手さの指標（「上手いAI」の根拠に使う）"""
    events = logs.events
    group = ["session_id", "chara_id", "source"]

    seconds = frames.groupby(group)["dt"].sum().rename("seconds")
    damage = events[events["type"] == "Damaged"].groupby(group)["amount"].agg(["sum", "count"])
    damage.columns = ["damage_total", "damaged_count"]
    avoided = events[events["type"] == "Avoided"].groupby(group).size().rename("avoided_count")
    knockback = events[events["type"] == "KnockedBack"].groupby(group).size().rename("knockback_count")
    died = events[events["type"] == "Died"].groupby(group).size().rename("died")

    targeted = reactions.groupby(group).agg(
        targeted_warnings=("warning_id", "count"),
        hit_rate=("outcome", lambda o: (o == "hit").mean()),
        reaction_time_median=("reaction_time", "median"),
    )

    summary = pd.concat([seconds, damage, avoided, knockback, died, targeted], axis=1).reset_index()
    count_cols = ["damage_total", "damaged_count", "avoided_count", "knockback_count", "died"]
    summary[count_cols] = summary[count_cols].fillna(0)
    summary["damage_per_minute"] = summary["damage_total"] / (summary["seconds"] / 60.0)

    sessions = logs.sessions.copy()
    sessions["clear_time"] = np.where(
        sessions["result"] == "Cleared", sessions["end_time"] - sessions["start_time"], np.nan
    )
    return summary.merge(
        sessions[["session_id", "participant_id", "skill_level", "result", "clear_time"]], on="session_id", how="left"
    )
