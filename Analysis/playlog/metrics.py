"""プレイログから「人間らしさ」の指標を計算する。

どの表も source 列（Human / AI）を持つので、人間のログと AI のログを同じ関数で集計できる
（段階5の比較で、同じ定義の指標を使うため）。
"""

import numpy as np
import pandas as pd

from .load import PlayLogs

# 予告が消えた（攻撃が出た）瞬間とダメージ通知は前後しうるため、少し後までを「その予告での被弾」とみなす（秒）
HIT_WINDOW_MARGIN = 0.2

# 予告の長さが、同じ技の中央値のこの割合に満たないものは、攻撃が出る前に消えたとみなす
CANCELLED_WARNING_RATIO = 0.9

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

# 回復アイテムへ向かっているとみなす、移動入力とアイテムの方向のずれの上限（度）
HEAL_SEEK_ANGLE = 45.0

# アイテムへ向かう動きがこの秒数以内だけ途切れても（回避や攻撃を挟んでも）、向かい続けているとみなす
HEAL_SEEK_MAX_GAP = 0.5

# 回復に向かい始めたときの HP の区切り（満タンでは取れないため、1.0 は含めない）
HEAL_HP_BINS = [0, 0.25, 0.5, 0.75, 1.0]

# ボスの体の半径（m）。Boss.prefab の CharacterController の値。技が届く距離は体の表面まで測るため足す
BOSS_RADIUS = 1.5

# 移動と停止のリズムは、ボスからこの距離（m）以上のときだけで測る。
# 近くでは「攻撃するために止まった」ものが混ざり、移動の癖と区別できないため
MOVE_RHYTHM_MIN_DISTANCE = 2.5

# ボスとの距離を、自由に動けた時間のこの秒数ごとに1件として数える。
# 距離は急に変わらないため、毎フレームを1件と数えると、短い観察でもデータが多いように見えてしまう
KEEP_DISTANCE_INTERVAL = 2.0

# 移動の向きとボスの向きの差の余弦がこの値より大きければ、ボスへ近づいているとみなす（差が 60 度未満）
TOWARD_BOSS_COS = 0.5

# 全参加者をまとめた行の participant_id
ALL_PARTICIPANTS = "ALL"

KEY = ["session_id", "chara_id"]

# 連続攻撃の続きを出せる技が無いことを表す combo_index
NO_COMBO = -1

# 攻撃の場面。主力の攻撃（連続攻撃できる技）が、すぐ使えるか・続きを出せるか・クールタイム中か。
# 場面によって、攻撃するまでの時間も選ぶ技も大きく違う
MAIN_READY, MAIN_COMBO, MAIN_COOLDOWN = "ready", "combo", "cooldown"


# ---------------------------------------------------------------- 共通の前処理


def prepare_frames(logs: PlayLogs) -> pd.DataFrame:
    """frames に、前フレームからの経過時間（dt）・ボスとの距離・距離の区分・自分とボスの HP の区分・
    連続攻撃の続き（2段目以降）を出せる技のボタン（combo_index、無ければ NO_COMBO）・参加者 ID を足す"""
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

    frames["combo_index"] = NO_COMBO
    for column in frames.filter(regex=r"^combo\d+$").columns:
        frames.loc[frames[column] == 1, "combo_index"] = int(column.removeprefix("combo"))

    return _with_participant(frames, logs)


def prepare_actions(logs: PlayLogs, master: pd.DataFrame) -> pd.DataFrame:
    """発動した技のイベントに、技の名前と回避行動かどうかを付ける"""
    actions = logs.events[logs.events["type"] == "ActionStarted"].copy()
    actions["action_id"] = actions["action_id"].astype(int)
    actions = actions.merge(master[["action_id", "action_name", "UsageType", "Combo", "is_evasive"]], on="action_id", how="left")

    return _with_participant(actions, logs)


def _with_participant(df: pd.DataFrame, logs: PlayLogs) -> pd.DataFrame:
    info = logs.sessions[["session_id", "participant_id", "skill_level"]]
    return df.merge(info, on="session_id", how="left")


# ---------------------------------------------------------------- 参加者の重み


def participant_weights(frames: pd.DataFrame) -> pd.DataFrame:
    """参加者 × 入力元ごとの重み。全員が同じ時間だけ遊んだとみなすための係数（平均の記録時間 / その人の記録時間）。

    長く遊んだ人の癖に、全員をまとめた集計が偏らないようにする
    """
    seconds = frames.groupby(["participant_id", "source"])["dt"].sum().rename("seconds").reset_index()
    seconds["weight"] = seconds.groupby("source")["seconds"].transform("mean") / seconds["seconds"]

    return seconds


def with_weight(df: pd.DataFrame, weights: pd.DataFrame) -> pd.DataFrame:
    """participant_weights の重みを weight 列として付ける"""
    return df.merge(weights[["participant_id", "source", "weight"]], on=["participant_id", "source"], how="left")


def _with_all_participants(df: pd.DataFrame) -> pd.DataFrame:
    """参加者ごとの集計と全員の集計を1つの表に並べるため、participant_id を ALL にした複製を足す"""
    return pd.concat([df, df.assign(participant_id=ALL_PARTICIPANTS)], ignore_index=True)


def _weighted_quantile(values: pd.Series, weights: pd.Series, q: float) -> float:
    valid = values.notna()
    if not valid.any():
        return np.nan

    ordered = values[valid].sort_values()
    w = weights[ordered.index].to_numpy()
    # 各データを、重みの幅を持つ区間の中央に置いて補間する（重みがすべて同じでも偏らない）
    position = (np.cumsum(w) - 0.5 * w) / w.sum()
    return float(np.interp(q, position, ordered.to_numpy()))


def _weighted_mean(values: pd.Series, weights: pd.Series) -> float:
    valid = values.notna()
    return float(np.average(values[valid].astype(float), weights=weights[valid])) if valid.any() else np.nan


# ---------------------------------------------------------------- 反応時間


def reaction_times(logs: PlayLogs, frames: pd.DataFrame, actions: pd.DataFrame) -> pd.DataFrame:
    """自分が範囲内にいた攻撃予告ごとに、最初の回避行動までの時間と結果を出す。

    回避行動 = 回避系の技（回避・ガード）の発動、または予告範囲から出たこと の早いほう。
    outcome: hit（被弾）/ avoided（回避で無効化）/ safe（当たらなかった）
    evade_time / leave_time: 予告が出てから、回避系の技を出すまで / 範囲から出るまでの時間。早いほうだけでなく両方残す
    evade_press_time: 予告が出てから、回避系の技のボタンを最初に押すまでの時間。攻撃中などで技が出なかったものも含む
    （「避けようとしたか」を表す。evade_time は「実際に出せたか」）
    evade_remaining: 回避系の技を出してから攻撃が出るまでの残り時間（人間は予告の出現ではなく、攻撃に合わせて避けるため）
    was_moving: 予告が出た時点で移動入力があったか。あれば、範囲から出たのは予告への反応とは限らない
    was_evading: 予告が出た時点で、すでに回避系の技の最中だったか
    boss_action_id: 予告が出た時点のボスの技（予告の長さは技ごとに違う）
    hp_band / boss_hp_band: 予告が出た時点の自分 / ボスの HP の区分（その予告で被弾して減る前の値）
    """
    events = logs.events
    starts = events[events["type"] == "WarningStarted"]
    ends = events[events["type"] == "WarningEnded"][KEY + ["warning_id", "time"]].rename(columns={"time": "end_time"})
    warnings = starts.merge(ends, on=KEY + ["warning_id"], how="left")
    targeted = warnings[warnings["in_area"] == 1]

    evasive_by_chara = _group_times(actions[actions["is_evasive"]], extra=["action_name"])
    pressed_by_chara = _group_times(_evasive_presses(frames, actions))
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
        press_time, _ = _first_between(pressed_by_chara.get(key), start, end)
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
                "evade_time": evade_time - start if evade_time is not None else np.nan,
                "evade_press_time": press_time - start if press_time is not None else np.nan,
                "evade_remaining": end - evade_time if evade_time is not None else np.nan,
                "leave_time": leave_time - start if leave_time is not None else np.nan,
                "outcome": _outcome(damaged_by_chara.get(key), avoided_by_chara.get(key), start, end),
            }
        )

    states = frames.assign(was_evading=(frames["acting"] == 1) & _is_evasive_slot(frames, actions, frames["action_index"]))
    return _with_participant(_with_state_at_start(pd.DataFrame(rows), states), logs)


def avoidable_warnings(reactions: pd.DataFrame) -> pd.DataFrame:
    """避けるかどうかを選ぶ必要があった予告だけを残す（統計モデルの材料）。

    次のものは、何もしなくても当たらないため、残すと「避けない」割合が実際の癖より高くなる
    - 攻撃が出る前に消えた予告
    - 予告が出たときにすでに回避中だった、または新しくボタンを押さずに無敵で避けていたもの
    """
    usual = reactions.groupby("boss_action_id")["warning_duration"].transform("median")
    is_cancelled = reactions["warning_duration"] < usual * CANCELLED_WARNING_RATIO
    was_already_safe = (reactions["was_evading"] == True) | (  # noqa: E712
        (reactions["outcome"] == "avoided") & reactions["evade_press_time"].isna()
    )
    return reactions[~is_cancelled & ~was_already_safe]


def _evasive_presses(frames: pd.DataFrame, actions: pd.DataFrame) -> pd.DataFrame:
    """回避系の技のボタンを押したフレーム（技が出なかったものも含む）"""
    pressed = pd.Series(False, index=frames.index)
    for slot in _evasive_slots(actions).itertuples(index=False):
        mask = 1 << int(slot.action_index)
        pressed |= (frames["chara_id"] == slot.chara_id) & ((frames["pressed"].astype(int) & mask) != 0)
    return frames[pressed]


def _is_evasive_slot(frames: pd.DataFrame, actions: pd.DataFrame, action_index: pd.Series) -> pd.Series:
    result = pd.Series(False, index=frames.index)
    for slot in _evasive_slots(actions).itertuples(index=False):
        result |= (frames["chara_id"] == slot.chara_id) & (action_index == slot.action_index)
    return result


def _evasive_slots(actions: pd.DataFrame) -> pd.DataFrame:
    # ボタンと技の対応はキャラごとに違うため、実際に出した技の記録から求める
    return actions.loc[actions["is_evasive"], ["chara_id", "action_index"]].drop_duplicates()


def _with_state_at_start(reactions: pd.DataFrame, frames: pd.DataFrame) -> pd.DataFrame:
    """予告が出た時刻の直前のフレームから、HP の区分・ボスの技・移動や回避をしていたかを付ける"""
    if reactions.empty:
        return reactions.assign(hp_band=None, boss_hp_band=None, boss_action_id=None, was_moving=None, was_evading=None)

    bands = frames[KEY + ["time", "hp_band", "boss_hp_band", "boss_action_id", "moving", "was_evading"]]
    bands = bands.rename(columns={"time": "start_time", "moving": "was_moving"}).sort_values("start_time")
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


def evade_timing_summary(reactions: pd.DataFrame, weights: pd.DataFrame) -> pd.DataFrame:
    """ボスの技ごとの、回避系の技を出すタイミング。participant_id が ALL の行は、重みをそろえた全員分。

    予告の長さが技ごとに違うため、混ぜずに分ける
    evade_rate: 範囲内にいた予告のうち、回避系の技を出した割合
    evade_time_* / evade_remaining_*: 予告が出てから / 攻撃が出るまでの時間の分位点
    """
    if reactions.empty:
        return pd.DataFrame()

    rows = []
    for key, group in _with_all_participants(with_weight(reactions, weights)).groupby(
        ["participant_id", "source", "boss_action_id"]
    ):
        row = dict(zip(["participant_id", "source", "boss_action_id"], key))
        row["warnings"] = len(group)
        row["evades"] = int(group["evade_time"].notna().sum())
        row["warning_duration_median"] = group["warning_duration"].median()
        row["evade_rate"] = _weighted_mean(group["evade_time"].notna(), group["weight"])
        for column in ["evade_time", "evade_remaining"]:
            for q in [0.25, 0.5, 0.75]:
                row[f"{column}_p{int(q * 100)}"] = _weighted_quantile(group[column], group["weight"], q)
        rows.append(row)

    return pd.DataFrame(rows)


def walk_evade_starts(reactions: pd.DataFrame, frames: pd.DataFrame) -> pd.DataFrame:
    """回避系の技を使わずに歩いて範囲から出たときの、予告が出てから歩き始めるまでの時間（walk_start_time）。

    もともと移動していたものは予告への反応か分からないため、予告が出た時点で止まっていたものだけを使う
    """
    walks = reactions[reactions["evade_time"].isna() & reactions["leave_time"].notna() & (reactions["was_moving"] == False)]  # noqa: E712
    walking = frames["moving"] & (frames["acting"] == 0)
    by_chara = {key: group for key, group in frames.assign(walking=walking).groupby(KEY)}

    rows = []
    for w in walks.itertuples(index=False):
        group = by_chara[(w.session_id, w.chara_id)]
        # 範囲から出る直前のフレームまで途切れずに続いた移動の、始まりを探す
        span = group[(group["time"] >= w.start_time) & (group["time"] < w.start_time + w.leave_time)]
        stopped = np.flatnonzero(~span["walking"].to_numpy())
        first = stopped[-1] + 1 if len(stopped) > 0 else 0
        # 移動の途切れの直後に範囲から出たものは、技やノックバックで押し出されたとみなして除く
        if first >= len(span):
            continue
        rows.append(
            {
                **{c: getattr(w, c) for c in ["session_id", "participant_id", "chara_id", "source", "warning_id"]},
                "walk_start_time": span["time"].iloc[first] - w.start_time,
            }
        )

    return pd.DataFrame(rows)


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


def action_by_situation_pooled(frames: pd.DataFrame, actions: pd.DataFrame, weights: pd.DataFrame) -> pd.DataFrame:
    """action_by_situation を、重みをそろえて全員分まとめたもの。count と seconds は重みを掛ける前の実際の量"""
    situation = ["distance_bin", "boss_acting"]
    group = ["source"] + situation

    by_participant = with_weight(action_by_situation(frames, actions), weights)
    time = with_weight(
        frames.groupby(["participant_id"] + group, observed=True)["dt"].sum().rename("seconds").reset_index(), weights
    )
    # 技を1回も出さなかった参加者の時間も分母に入れるため、時間は技の表からではなく frames から出す
    time["weighted_seconds"] = time["seconds"] * time["weight"]
    time = time.groupby(group, observed=True)[["seconds", "weighted_seconds"]].sum().reset_index()

    by_participant["weighted_count"] = by_participant["count"] * by_participant["weight"]
    result = by_participant.groupby(group + ["action_name"], observed=True)[["count", "weighted_count"]].sum().reset_index()
    result = result.merge(time, on=group, how="left")
    result["rate_per_sec"] = result["weighted_count"] / result["weighted_seconds"]
    result["share"] = result["weighted_count"] / result.groupby(group, observed=True)["weighted_count"].transform("sum")

    return result.drop(columns=["weighted_count", "weighted_seconds"])


def charge_times(frames: pd.DataFrame, actions: pd.DataFrame) -> pd.DataFrame:
    """チャージ技を溜め始めてから終わるまでの時間。

    outcome: fired（離して発動）/ evade_cancel（回避系の技で中断）/ interrupted（ノックバックなどで中断）
    中断されたものは「どこまで溜めるつもりだったか」が分からないため、溜める長さの分布には fired だけを使う
    """
    fired = set(map(tuple, actions.loc[actions["UsageType"] == "Charge", KEY + ["frame"]].to_numpy()))
    evaded = set(map(tuple, actions.loc[actions["is_evasive"], KEY + ["frame"]].to_numpy()))

    rows = []
    for key, group in frames.groupby(KEY):
        charging = (group["charging"] == 1).to_numpy()
        starts = np.flatnonzero(charging & ~np.r_[False, charging[:-1]])
        ends = np.flatnonzero(charging & ~np.r_[charging[1:], False])
        seen_fired = set()

        for first, last in zip(starts, ends):
            if first == 0 or last == len(group) - 1:
                continue  # 記録の始まりか終わりで切れていて、長さが分からないもの

            # 状況は入力を反映する前に記録されるため、溜め始めたのは charging になる1つ前のフレーム、
            # 離した・中断したのは charging だった最後のフレーム
            begin, end = group.iloc[first - 1], group.iloc[last]
            event = (*key, end["frame"])
            if event in fired:
                outcome = "fired"
                seen_fired.add(event)
            else:
                outcome = "evade_cancel" if event in evaded else "interrupted"
            rows.append(_charge_row(begin, end, outcome))

        # 同じフレームで押して離すと charging のフレームが残らないため、長さ 0 として足す
        for row in group[group["frame"].isin([f[-1] for f in fired if f[:-1] == key and f not in seen_fired])].itertuples():
            state = group.loc[row.Index]
            if state["charging"] == 0:
                rows.append(_charge_row(state, state, "fired"))

    return pd.DataFrame(rows)


def _charge_row(begin: pd.Series, end: pd.Series, outcome: str) -> dict:
    columns = ["session_id", "participant_id", "chara_id", "source", "boss_distance", "boss_acting", "hp_band", "boss_hp_band"]
    return {
        **{c: begin[c] for c in columns},
        "start_time": begin["time"],
        "start_frame": begin["frame"],
        "charge_seconds": end["time"] - begin["time"],
        "outcome": outcome,
    }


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


def attack_hesitations(frames: pd.DataFrame, actions: pd.DataFrame, master: pd.DataFrame) -> pd.DataFrame:
    """攻撃できる状態になってから、攻撃を始めるまでの時間。

    attack_state: 攻撃の場面（attack_states）。場面が変わったところでも区切り、そこから測り直す

    攻撃できる状態 = 自由に動けて、ボスに隙があり（技も予告も出ていない）、届く攻撃技が使えること。
    踏み込む距離が溜め具合で変わるチャージ技は、届くかの判定には使わない
    observed: False は、攻撃する前に離れた・ボスが動いた・場面が変わったなどで打ち切られたもの（少なくともその時間はためらった）
    """
    ready = _is_boss_open(frames) & _is_free(frames) & _has_attack_in_reach(frames, actions, master)
    return _hesitation_runs(frames, actions, ready)


def boss_action_hesitations(frames: pd.DataFrame, actions: pd.DataFrame, master: pd.DataFrame) -> pd.DataFrame:
    """attack_hesitations の、ボスの技の最中のもの。

    技の最中に攻撃するかどうかは boss_action_attacks で別に数えるため、実際に攻撃した技だけで測る。
    攻撃しなかった技を含めると、攻撃しない割合を二重に数えてしまう
    """
    attacks = _press_frames(frames, actions)
    attacked_actions = pd.Series(False, index=frames.index)
    for key, group in frames.groupby(KEY):
        attacked = group["frame"].isin(attacks.get(key, set())).to_numpy()
        for first, last in _true_runs(group["boss_acting"].to_numpy(), group["boss_action_id"].to_numpy()):
            attacked_actions[group.index[first : last + 1]] = attacked[first : last + 1].any()

    ready = attacked_actions & _is_free(frames) & _has_attack_in_reach(frames, actions, master)
    return _hesitation_runs(frames, actions, ready)


def _hesitation_runs(frames: pd.DataFrame, actions: pd.DataFrame, ready: pd.Series) -> pd.DataFrame:
    """ready が続く間を1件として、攻撃を始めるまでの時間を測る。攻撃の場面が変わったところでも区切る"""
    attacks = _press_frames(frames, actions)

    rows = []
    for key, group in frames.assign(ready=ready, attack_state=attack_states(frames, actions)).groupby(KEY):
        attacked = group["frame"].isin(attacks.get(key, set())).to_numpy()
        time = group["time"].to_numpy()
        state = group["attack_state"].to_numpy()
        for first, last in _true_runs(group["ready"].to_numpy(), state):
            # 技は状況を記録した後に出るため、攻撃を始めたフレームは「攻撃できる状態」の最後の行になる
            row = _duration_row(group.iloc[first], time[last] - time[first], bool(attacked[last]))
            rows.append({**row, "attack_state": state[first]})

    return pd.DataFrame(rows)


def boss_action_attacks(frames: pd.DataFrame, actions: pd.DataFrame, master: pd.DataFrame) -> pd.DataFrame:
    """ボスの技1回ごとに、その最中に攻撃を始めたか（attacked）。倒れていた場面は除く。

    had_chance: その最中に、自由に動けて攻撃技が届く瞬間があったか（実際に攻撃したものも含む）。
    False のものは、攻撃する気があったかどうかが分からない
    """
    attacks = _press_frames(frames, actions)
    ready = _is_free(frames) & _has_attack_in_reach(frames, actions, master)

    rows = []
    for key, group in frames.assign(ready=ready).groupby(KEY):
        is_ready = group["ready"].to_numpy()
        attacked = group["frame"].isin(attacks.get(key, set())).to_numpy()
        boss_action = group["boss_action_id"].to_numpy()
        for first, last in _true_runs(group["boss_acting"].to_numpy(), boss_action):
            if group.iloc[first]["alive"] != 1:
                continue
            rows.append(
                {
                    **{c: group.iloc[first][c] for c in ["session_id", "participant_id", "chara_id", "source"]},
                    "boss_action_id": int(boss_action[first]),
                    "start_time": group.iloc[first]["time"],
                    "attacked": bool(attacked[first : last + 1].any()),
                    "had_chance": bool((is_ready | attacked)[first : last + 1].any()),
                }
            )

    return pd.DataFrame(rows)


def engagements(frames: pd.DataFrame, actions: pd.DataFrame, master: pd.DataFrame) -> pd.DataFrame:
    """ボスに攻撃が届かない所にいた区間ごとに、そこから攻めに行ったか（engaged）と、それまでの時間（seconds）。

    区間 = 自由に動けて、ボスに隙があり、使える攻撃技があるのに、どれも届かない間。
    攻めに行った = ボスへ近づき続けて、そのまま攻撃した。遠くから撃つチャージ技は far_stays で数えるため含めない
    """
    is_waiting = (
        _is_boss_open(frames)
        & _is_free(frames)
        & _has_ready_attack(frames, actions)
        & ~_has_attack_in_reach(frames, actions, master)
    )
    approaching = _is_approaching_to_attack(frames, actions)

    rows = []
    for _, group in frames.assign(waiting=is_waiting & ~approaching, approaching=approaching).groupby(KEY):
        starts_approach = group["approaching"].to_numpy()
        for first, last in _true_runs(group["waiting"].to_numpy()):
            is_engaged = last + 1 < len(group) and bool(starts_approach[last + 1])
            rows.append(
                {
                    "participant_id": group.iloc[first]["participant_id"],
                    "seconds": group["dt"].iloc[first : last + 1].sum(),
                    "engaged": is_engaged,
                }
            )

    return pd.DataFrame(rows)


def far_stays(frames: pd.DataFrame, actions: pd.DataFrame, far_distance: float) -> pd.DataFrame:
    """ボスから far_distance 以上離れていた区間ごとに、近づく前にそこから攻撃を始めたか（attacked）。

    自由に動けて、使える攻撃技がある瞬間が無かった区間は、攻撃する気があったか分からないため除く
    """
    attacks = _press_frames(frames, actions)
    is_far = (frames["has_boss"] == 1) & (frames["boss_hp"] > 0) & (frames["alive"] == 1)
    is_far &= frames["boss_distance"] >= far_distance
    ready = _is_free(frames) & _has_ready_attack(frames, actions)

    rows = []
    for key, group in frames.assign(is_far=is_far, ready=ready).groupby(KEY):
        is_ready = group["ready"].to_numpy()
        attacked = group["frame"].isin(attacks.get(key, set())).to_numpy()
        for first, last in _true_runs(group["is_far"].to_numpy()):
            has_attacked = bool(attacked[first : last + 1].any())
            if not has_attacked and not is_ready[first : last + 1].any():
                continue
            rows.append({"participant_id": group.iloc[first]["participant_id"], "attacked": has_attacked})

    return pd.DataFrame(rows)


def _has_ready_attack(frames: pd.DataFrame, actions: pd.DataFrame) -> pd.Series:
    """使える攻撃技があるか（届くかは問わない）"""
    slots = actions.loc[~actions["is_evasive"], ["chara_id", "action_index"]].drop_duplicates()

    result = pd.Series(False, index=frames.index)
    for slot in slots.itertuples(index=False):
        index = int(slot.action_index)
        is_ready = (frames[f"cd{index}"] <= 0) | (frames[f"combo{index}"] == 1)
        result |= (frames["chara_id"] == slot.chara_id) & is_ready
    return result


def attack_states(frames: pd.DataFrame, actions: pd.DataFrame) -> pd.Series:
    """フレームごとの攻撃の場面（MAIN_READY / MAIN_COMBO / MAIN_COOLDOWN）。主力の攻撃が無いキャラは MAIN_READY にする"""
    slots = actions.loc[~actions["is_evasive"] & (actions["Combo"] > 1), ["chara_id", "action_index"]].drop_duplicates()

    result = pd.Series(MAIN_READY, index=frames.index)
    for slot in slots.itertuples(index=False):
        index = int(slot.action_index)
        is_chara = frames["chara_id"] == slot.chara_id
        result[is_chara & (frames[f"cd{index}"] > 0)] = MAIN_COOLDOWN
        result[is_chara & (frames[f"combo{index}"] == 1)] = MAIN_COMBO
    return result


def _press_frames(frames: pd.DataFrame, actions: pd.DataFrame) -> dict:
    """キャラごとの、攻撃のボタンを押したフレーム。チャージ技は発動ではなく溜め始めたフレームにする"""
    attacks = actions[~actions["is_evasive"] & (actions["UsageType"] != "Charge")]
    result = {key: set(group["frame"]) for key, group in attacks.groupby(KEY)}

    for charge in charge_times(frames, actions).itertuples(index=False):
        result.setdefault((charge.session_id, charge.chara_id), set()).add(charge.start_frame)

    return result


def _has_attack_in_reach(frames: pd.DataFrame, actions: pd.DataFrame, master: pd.DataFrame) -> pd.Series:
    """使える攻撃技（チャージ技を除く）のどれかがボスに届くか"""
    # ボタンと技の対応はキャラごとに違うため、実際に出した技の記録から求める
    slots = actions[["chara_id", "action_index", "action_id"]].drop_duplicates()
    slots = slots.merge(master[["action_id", "Reach", "UsageType", "is_evasive"]], on="action_id")
    slots = slots[~slots["is_evasive"] & (slots["UsageType"] != "Charge")]

    result = pd.Series(False, index=frames.index)
    for slot in slots.itertuples(index=False):
        i = int(slot.action_index)
        is_ready = (frames[f"cd{i}"] <= 0) | (frames[f"combo{i}"] == 1)
        in_reach = frames["boss_distance"] <= slot.Reach + BOSS_RADIUS
        result |= (frames["chara_id"] == slot.chara_id) & is_ready & in_reach
    return result


def _is_boss_open(frames: pd.DataFrame) -> pd.Series:
    """ボスに隙があるか（RuleBasedBehaviorStyle.AllowsAttack と同じ判定に、ボスが生きていることを加えたもの）"""
    return (frames["has_boss"] == 1) & (frames["boss_hp"] > 0) & ~frames["boss_acting"] & (frames["warning_count"] == 0)


def _true_runs(flags: np.ndarray, values: np.ndarray = None) -> list:
    """True が続く区間の（最初の位置, 最後の位置）。values を渡すと、値が変わったところでも区切る"""
    changed = np.r_[True, flags[1:] != flags[:-1]]
    if values is not None:
        changed |= np.r_[True, values[1:] != values[:-1]]
    starts = np.flatnonzero(changed)
    ends = np.r_[starts[1:], len(flags)] - 1
    return [(first, last) for first, last in zip(starts, ends) if flags[first]]


def _duration_row(state: pd.Series, seconds: float, observed: bool) -> dict:
    return {
        **{c: state[c] for c in ["session_id", "participant_id", "chara_id", "source"]},
        "start_time": state["time"],
        "seconds": seconds,
        "observed": observed,
    }


# ---------------------------------------------------------------- 移動


def move_rhythm(frames: pd.DataFrame) -> pd.DataFrame:
    """自由に動ける間の、移動し続けた時間（moving = True）と止まり続けた時間（False）。

    observed: False は、技を出した・被弾したなどで打ち切られたもの（少なくともその時間は続いた）
    """
    usable = _is_free(frames) & (frames["boss_distance"] >= MOVE_RHYTHM_MIN_DISTANCE)

    rows = []
    for _, group in frames.assign(usable=usable).groupby(KEY):
        is_usable = group["usable"].to_numpy()
        time = group["time"].to_numpy()
        for first, last in _true_runs(is_usable, group["moving"].to_numpy()):
            if last == len(group) - 1:
                continue
            # 入力は次のフレームの記録まで続いたとみなす
            row = _duration_row(group.iloc[first], time[last + 1] - time[first], bool(is_usable[last + 1]))
            rows.append({**row, "moving": bool(group.iloc[first]["moving"])})

    return pd.DataFrame(rows)


def keep_distances(frames: pd.DataFrame, actions: pd.DataFrame) -> pd.DataFrame:
    """自由に動ける間の、ボスとの距離（seconds 列に距離 m を入れる。分位点の計算を時間の分布と共通にするため）。

    攻撃するために近づいていた途中は、保ちたい距離ではないため除く。
    boss_acting: ボスが技を使っていたか
    """
    is_usable = _is_free(frames) & (frames["has_boss"] == 1) & (frames["boss_hp"] > 0)
    usable = frames[is_usable & ~_is_approaching_to_attack(frames, actions)]

    samples = []
    for _, group in usable.groupby(KEY + ["boss_acting"]):
        slot = (group["dt"].cumsum() // KEEP_DISTANCE_INTERVAL).astype(int)
        samples.append(group[~slot.duplicated()])

    result = pd.concat(samples, ignore_index=True)[["participant_id", "boss_acting", "boss_distance"]]
    return result.rename(columns={"boss_distance": "seconds"}).assign(observed=True)


def _is_approaching_to_attack(frames: pd.DataFrame, actions: pd.DataFrame) -> pd.Series:
    """ボスへ近づき続けて、そのまま攻撃した区間か"""
    to_boss_x, to_boss_z = frames["boss_x"] - frames["x"], frames["boss_z"] - frames["z"]
    lengths = np.hypot(to_boss_x, to_boss_z) * np.hypot(frames["move_x"], frames["move_z"])
    along = to_boss_x * frames["move_x"] + to_boss_z * frames["move_z"]
    toward = _is_free(frames) & frames["moving"] & (along > lengths * TOWARD_BOSS_COS)
    attacks = _press_frames(frames, actions)

    result = pd.Series(False, index=frames.index)
    for key, group in frames.assign(toward=toward).groupby(KEY):
        attacked = group["frame"].isin(attacks.get(key, set())).to_numpy()
        for first, last in _true_runs(group["toward"].to_numpy()):
            # 攻撃の直前に向きがずれたり止まったりすることがあるため、次のフレームで攻撃したものも含める
            if attacked[first : last + 2].any():
                result.loc[group.index[first : last + 1]] = True
    return result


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
    return frames[_is_free(frames)]


def _is_free(frames: pd.DataFrame) -> pd.Series:
    return (frames["alive"] == 1) & (frames["actable"] == 1) & (frames["acting"] == 0) & (frames["charging"] == 0)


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


# ---------------------------------------------------------------- 回復


def heal_pickups(frames: pd.DataFrame) -> pd.DataFrame:
    """回復アイテムを取った場面ごとに、いつ・どの HP で向かい始めたかを出す。

    向かい始め = 取った時点からさかのぼって、アイテムへ向かう移動が（HEAL_SEEK_MAX_GAP を超えて）途切れるまで
    seek_hp: 向かい始めたときの HP の割合（IAllyBehaviorStyle.GetHealSeekHpRate の材料）
    seek_distance: 向かい始めたときのアイテムまでの距離。短いものは、通りがかりに取った可能性がある
    向かったが取れなかった（味方に先に取られた、やめた）場面は、ログから区別できないため含まない
    """
    rows = []
    for _, group in frames.groupby(KEY):
        hp = group["hp"].to_numpy()
        # HP が増えるのは回復アイテムを取ったときだけ
        for picked in np.flatnonzero(np.diff(hp) > 0) + 1:
            before = group.iloc[picked - 1]
            if before["has_heal_item"] != 1:
                continue  # 回復アイテムの列が無い古いログ

            start = group.iloc[_seek_start(group, picked - 1)]
            rows.append(
                {
                    **{c: before[c] for c in ["session_id", "participant_id", "chara_id", "source"]},
                    "picked_time": group.iloc[picked]["time"],
                    "picked_hp": before["hp"],
                    "seek_start_time": start["time"],
                    "seek_seconds": group.iloc[picked]["time"] - start["time"],
                    "seek_hp": start["hp"],
                    "seek_distance": np.hypot(start["heal_item_x"] - start["x"], start["heal_item_z"] - start["z"]),
                }
            )

    return pd.DataFrame(rows)


def _seek_start(group: pd.DataFrame, last: int) -> int:
    """last の行からさかのぼり、同じアイテムへ向かい始めた行の位置を返す"""
    item = group.iloc[last][["heal_item_x", "heal_item_z"]].to_numpy(dtype=float)
    time = group["time"].to_numpy()
    to_x, to_z = item[0] - group["x"].to_numpy(), item[1] - group["z"].to_numpy()
    move_x, move_z = group["move_x"].to_numpy(), group["move_z"].to_numpy()
    same_item = (group["heal_item_x"].to_numpy() == item[0]) & (group["heal_item_z"].to_numpy() == item[1])

    with np.errstate(invalid="ignore", divide="ignore"):
        cos = (to_x * move_x + to_z * move_z) / (np.hypot(to_x, to_z) * np.hypot(move_x, move_z))
    toward = cos >= np.cos(np.radians(HEAL_SEEK_ANGLE))  # 止まっている間は NaN なので False になる

    start = last
    for i in range(last, -1, -1):
        if not same_item[i] or time[start] - time[i] > HEAL_SEEK_MAX_GAP:
            break
        if toward[i]:
            start = i
    return start


def heal_seek_by_hp(frames: pd.DataFrame, pickups: pd.DataFrame, weights: pd.DataFrame) -> pd.DataFrame:
    """HP の区分ごとの、回復アイテムへ向かい始める頻度。participant_id が ALL の行は、重みをそろえた全員分。

    取った場面の HP だけを見ると、その HP でいる時間が長いほど多く見えるため、
    「取れるアイテムがあり、HP が満タンでない」時間（available_seconds）1分あたりの回数で比べる
    """
    group = ["participant_id", "source", "hp_bin"]

    def hp_bin(hp):
        return pd.cut(hp, HEAL_HP_BINS)

    available = frames[(frames["alive"] == 1) & (frames["has_heal_item"] == 1) & (frames["hp"] < 1)]
    available = available.assign(hp_bin=hp_bin(available["hp"]))
    result = available.groupby(group, observed=True)["dt"].sum().rename("available_seconds").to_frame()

    if pickups.empty:
        result["seeks"] = 0
    else:
        # 満タンで向かい始め、途中で被弾してから取ったものは、分母に対応する時間が無いため除く
        started = pickups[pickups["seek_hp"] < 1]
        started = started.assign(hp_bin=hp_bin(started["seek_hp"]))
        result["seeks"] = started.groupby(group, observed=True).size().reindex(result.index, fill_value=0)

    result = with_weight(result.reset_index(), weights)
    pooled = result.assign(
        participant_id=ALL_PARTICIPANTS, weighted_seeks=result["seeks"] * result["weight"],
        weighted_seconds=result["available_seconds"] * result["weight"],
    ).groupby(group, observed=True)[["available_seconds", "seeks", "weighted_seeks", "weighted_seconds"]].sum().reset_index()

    result["seeks_per_minute"] = result["seeks"] / (result["available_seconds"] / 60.0)
    pooled["seeks_per_minute"] = pooled["weighted_seeks"] / (pooled["weighted_seconds"] / 60.0)
    columns = group + ["available_seconds", "seeks", "seeks_per_minute"]

    return pd.concat([result[columns], pooled[columns]], ignore_index=True)
