"""プレイログから、参加者ごとの癖（ハイブリッド条件の統計モデル）を計算する。

個人のデータが少ない項目は、全員分の値を混ぜて補う:
    使う値 = (件数 × 個人の値 + PRIOR_COUNT × 全員の値) / (件数 + PRIOR_COUNT)
"""

import itertools
import re

import numpy as np
import pandas as pd

from . import metrics
from .load import PlayLogs

# 全員分の値を、何件分のデータとして混ぜるか
PRIOR_COUNT = 10

# 連続攻撃の続きだけは、混ぜる量を減らす。続きをほとんど出さない人は件数も少なく、
# 同じだけ混ぜると、すぐ続ける人の値に置き換わって癖が消えてしまう
COMBO_PRIOR_COUNT = 2

# 攻撃しないまま場面が終わったことを表す秒数。連続攻撃の受付（0.8秒）やクールタイムより十分長くする
NEVER_SECONDS = 10.0

# 全員分を合わせてもこの件数に満たないボスの技は、予告の長さが最も近い技の回避タイミングで代用する
MIN_POOLED_COUNT = 10

# 攻撃技の選び方を分ける距離（m）。6m 以上は攻撃が少なく、これより細かく分けられない
DISTANCE_BANDS = {"Near": (0.0, 2.5), "Mid": (2.5, 6.0), "Far": (6.0, np.inf)}

# 分布を表す分位点（P0, P10, ..., P100）
QUANTILES = np.linspace(0.0, 1.0, 11)
QUANTILE_COLUMNS = [f"P{round(q * 100)}" for q in QUANTILES]

# ボスの技によらない分布の BossActionID
ANY_BOSS_ACTION = 0


def build_model(logs: PlayLogs, master: pd.DataFrame) -> dict:
    """ログから、ファイル名（拡張子なし）をキーにした CSV 4つ分の表を作る"""
    all_frames = metrics.prepare_frames(logs)
    all_actions = metrics.prepare_actions(logs, master)
    frames = _human(all_frames).reset_index(drop=True)
    actions = _human(all_actions).reset_index(drop=True)
    reactions = metrics.avoidable_warnings(_human(metrics.reaction_times(logs, all_frames, all_actions)))
    boss_actions = metrics.boss_action_attacks(frames, actions, master)
    choices = attack_choices(frames, actions)

    weights = metrics.participant_weights(frames).set_index("participant_id")["weight"]
    personas = {participant: _persona_id(participant) for participant in sorted(weights.index)}

    return {
        "PersonaData": _persona_table(
            logs,
            metrics.far_stays(frames, actions, DISTANCE_BANDS["Far"][0]),
            metrics.engagements(frames, actions, master),
            choices[choices["attack_state"] == metrics.MAIN_COMBO],
            personas,
            weights,
        ),
        # 攻撃できる瞬間が無かったものは、攻撃する気が無かったのか分からないため除く
        "PersonaBossActionData": _boss_action_table(reactions, boss_actions[boss_actions["had_chance"]], personas, weights),
        "PersonaAttackChoiceData": _attack_choice_table(choices[choices["attack_state"] != metrics.MAIN_COMBO], personas, weights),
        "PersonaTimingData": _timing_table(frames, actions, master, reactions, personas, weights),
    }


def _human(df: pd.DataFrame) -> pd.DataFrame:
    return df[df["source"] == "Human"]


def _persona_id(participant_id: str) -> int:
    """参加者 ID の番号を使う（P03 → 3）。一部の参加者を除いて作っても、番号がずれないようにするため"""
    match = re.fullmatch(r"P(\d+)", participant_id)
    if match is None:
        raise ValueError(f"参加者 ID が「P + 数字」の形ではありません: {participant_id}")
    return int(match.group(1))


def _persona_table(
    logs: PlayLogs,
    far_stays: pd.DataFrame,
    engagements: pd.DataFrame,
    combo_choices: pd.DataFrame,
    personas: dict,
    weights: pd.Series,
) -> pd.DataFrame:
    """FarAttackRate: ボスから遠く離れたとき、近づく前にそこから攻撃する

    PersonaAttackChoiceData の Far は「攻撃した場合にどの技か」しか表さない。これだけで技を選ぶと、
    人がたいてい近づいてから攻撃する場面でも、遠くから届くチャージ技ばかり使ってしまう
    EngagePerSecond: ボスに攻撃が届かない所にいるとき、1秒あたりに攻めに行く回数
    ComboRate: 連続攻撃の続き（2段目以降）を出せるときに攻撃するなら、別の技に変えずに続きを出す
    """
    engage_weights = engagements["participant_id"].map(weights)
    pooled_engage = (engagements["engaged"] * engage_weights).sum() / (engagements["seconds"] * engage_weights).sum()

    rows = []
    for participant, persona_id in personas.items():
        levels = logs.sessions.loc[logs.sessions["participant_id"] == participant, "skill_level"].unique()
        if len(levels) != 1:
            raise ValueError(f"{participant} の熟練度がセッションによって違います: {sorted(levels)}")
        own_stays = far_stays[far_stays["participant_id"] == participant]
        own_combos = combo_choices[combo_choices["participant_id"] == participant]
        rows.append(
            {
                "ID": persona_id,
                "Name": participant,
                "SkillLevel": int(levels[0]),
                "FarAttackRate": _blended_rate(own_stays, far_stays, "attacked", weights),
                "EngagePerSecond": _blended_frequency(engagements[engagements["participant_id"] == participant], pooled_engage),
                "ComboRate": _blended_rate(own_combos, combo_choices, "continues_combo", weights, COMBO_PRIOR_COUNT),
            }
        )
    return pd.DataFrame(rows)


# ---------------------------------------------------------------- 個人と全員の値を混ぜる


def blend(own, count: int, pooled, prior_count: int = PRIOR_COUNT):
    """個人の値と全員の値を、件数に応じて混ぜる。割合にも分位点にも使える"""
    if count == 0:
        return pooled
    return (count * np.asarray(own) + prior_count * np.asarray(pooled)) / (count + prior_count)


def _pooled_rate(flags: pd.DataFrame, column: str, weights: pd.Series) -> float:
    return float(np.average(flags[column].astype(float), weights=flags["participant_id"].map(weights)))


def survival_quantiles(
    seconds: np.ndarray, observed: np.ndarray, weights: np.ndarray, unobserved: float = None
) -> np.ndarray:
    """打ち切りを考慮した分位点（カプラン・マイヤー法）。

    打ち切られたものは「少なくともその時間は続いた」として扱う。捨てると、長く続くものほど失われて短く偏る。
    最後まで観測できた割合を超える分位点は、unobserved にする。省略すると、観測できた最大の値にする
    """
    order = np.lexsort((~observed, seconds))  # 同じ時刻では、観測できたものを先に数える
    seconds, observed, weights = seconds[order], observed[order], weights[order]

    remaining = np.cumsum(weights[::-1])[::-1]
    survival = np.cumprod(np.where(observed, 1.0 - weights / remaining, 1.0))
    before = np.r_[1.0, survival[:-1]]
    # 各データを、分布の中で占める幅の中央に置いて補間する
    position = 1.0 - (before + survival) / 2.0

    is_complete = unobserved is None or survival[-1] <= 1e-9
    return np.interp(QUANTILES, position[observed], seconds[observed], right=None if is_complete else unobserved)


def _quantiles_by_persona(samples: pd.DataFrame, personas: dict, weights: pd.Series, fallback=None) -> dict:
    """参加者ごとの（件数, 混ぜた後の分位点）。samples は participant_id / seconds / observed を持つ表。

    fallback: 全員分の件数が足りないときに、代わりに使う全員分の分位点
    """
    pooled = fallback if fallback is not None else pooled_quantiles(samples, weights)

    result = {}
    for participant in personas:
        own = samples[samples["participant_id"] == participant]
        count = int(own["observed"].sum())
        own_quantiles = None if count == 0 else survival_quantiles(
            own["seconds"].to_numpy(float), own["observed"].to_numpy(bool), np.ones(len(own))
        )
        result[participant] = (count, blend(own_quantiles, count, pooled))
    return result


def _state_quantiles_by_persona(samples: pd.DataFrame, personas: dict, weights: pd.Series, prior_count: int) -> dict:
    """短い間しか続かない場面での、参加者ごとの（件数, 攻撃するまでの時間の分位点）。

    攻撃しないまま場面が終わることが多く、それも癖なので、NEVER_SECONDS として残す。
    その値が分位点に混ざると平均できないため、分位点ではなく、全員の記録を prior_count 件分の重みで本人の記録に足す
    """
    prior = samples["participant_id"].map(weights).to_numpy(float)
    prior = prior / prior.sum() * prior_count

    result = {}
    for participant in personas:
        is_own = (samples["participant_id"] == participant).to_numpy()
        quantiles = survival_quantiles(
            samples["seconds"].to_numpy(float), samples["observed"].to_numpy(bool), prior + is_own, NEVER_SECONDS
        )
        result[participant] = (int(samples.loc[is_own, "observed"].sum()), quantiles)
    return result


def pooled_quantiles(samples: pd.DataFrame, weights: pd.Series) -> np.ndarray:
    return survival_quantiles(
        samples["seconds"].to_numpy(float),
        samples["observed"].to_numpy(bool),
        samples["participant_id"].map(weights).to_numpy(float),
    )


# ---------------------------------------------------------------- ボスの技ごとの対応


def _boss_action_table(reactions: pd.DataFrame, boss_actions: pd.DataFrame, personas: dict, weights: pd.Series) -> pd.DataFrame:
    """RollRate: 回避系の技で避けようとする / WalkRate: 歩いて範囲から出る（残りは避けない）/ AttackRate: 技の最中に攻撃する

    RollRate は、技が出たかではなくボタンを押したかで数える。攻撃中などで出なかったものを「避けない」に入れると、
    AI も同じ理由で出せないことがあるため、失敗を二重に数えてしまう
    """
    reactions = reactions.assign(
        rolled=reactions["evade_press_time"].notna(),
        walked=reactions["evade_press_time"].isna() & reactions["leave_time"].notna(),
    )

    rows = []
    for boss_action_id in sorted(boss_actions["boss_action_id"].unique()):
        warned = reactions[reactions["boss_action_id"] == boss_action_id]
        acted = boss_actions[boss_actions["boss_action_id"] == boss_action_id]

        for participant, persona_id in personas.items():
            own_warned = warned[warned["participant_id"] == participant]
            own_acted = acted[acted["participant_id"] == participant]
            rows.append(
                {
                    "PersonaID": persona_id,
                    "BossActionID": int(boss_action_id),
                    "RollRate": _blended_rate(own_warned, warned, "rolled", weights),
                    "WalkRate": _blended_rate(own_warned, warned, "walked", weights),
                    "WarningCount": len(own_warned),
                    "AttackRate": _blended_rate(own_acted, acted, "attacked", weights),
                    "BossActionCount": len(own_acted),
                }
            )

    return pd.DataFrame(rows).sort_values(["PersonaID", "BossActionID"], ignore_index=True)


def _blended_rate(
    own: pd.DataFrame, everyone: pd.DataFrame, column: str, weights: pd.Series, prior_count: int = PRIOR_COUNT
) -> float:
    own_rate = own[column].mean() if len(own) > 0 else None
    return float(blend(own_rate, len(own), _pooled_rate(everyone, column, weights), prior_count))


def _blended_frequency(own: pd.DataFrame, pooled: float) -> float:
    """1秒あたりの回数。全員の頻度で PRIOR_COUNT 回起きるだけの時間を、本人の観察に足して計算する"""
    return float((own["engaged"].sum() + PRIOR_COUNT) / (own["seconds"].sum() + PRIOR_COUNT / pooled))


# ---------------------------------------------------------------- 攻撃技の選び方


def _attack_choice_table(attacks: pd.DataFrame, personas: dict, weights: pd.Series) -> pd.DataFrame:
    """attacks には1段目だけを渡す。続きはほとんど同じ技なので、混ぜるとその技を選ぶ割合が実際より高くなる

    主力の攻撃が使えたか（MainReady）でも分ける。クールタイム中に出した別の技を混ぜると、
    使えるときにも別の技を選びすぎてしまう
    """
    action_ids = sorted(attacks["action_id"].unique())

    rows = []
    for band, boss_acting, main_ready in itertools.product(DISTANCE_BANDS, [False, True], [False, True]):
        in_state = attacks[(attacks["attack_state"] == metrics.MAIN_READY) == main_ready]
        in_band = in_state[in_state["band"] == band]
        cell = in_band[in_band["boss_acting"] == boss_acting]
        # この状況で誰も攻撃していなければ、ボスが技中か、それでも無ければ距離も問わない割合で補う
        everyone = next(table for table in (cell, in_band, in_state) if len(table) > 0)
        pooled = _choice_shares(everyone, action_ids, weights)

        for participant, persona_id in personas.items():
            own = cell[cell["participant_id"] == participant]
            shares = blend(_choice_shares(own, action_ids, weights) if len(own) > 0 else None, len(own), pooled)
            for action_id, share in zip(action_ids, shares):
                rows.append(
                    {
                        "PersonaID": persona_id,
                        "DistanceBand": band,
                        "BossActing": int(boss_acting),
                        "MainReady": int(main_ready),
                        "ActionID": int(action_id),
                        "Share": share,
                        "SampleCount": len(own),
                    }
                )

    return pd.DataFrame(rows).sort_values("PersonaID", kind="stable", ignore_index=True)


def attack_choices(frames: pd.DataFrame, actions: pd.DataFrame) -> pd.DataFrame:
    """攻撃ごとの、ボタンを押した時点の状況と技。チャージ技は発動ではなく溜め始めた時点の状況を使う

    attack_state: 攻撃の場面（metrics.attack_states）
    continues_combo: 連続攻撃の続きを出したか（False なら1段目か、別の技に変えたもの）
    """
    attacks = actions[~actions["is_evasive"]]
    press = metrics.KEY + ["frame", "action_id", "action_index"]

    charges = metrics.charge_times(frames, actions)
    charges = charges[charges["outcome"] == "fired"].rename(columns={"start_frame": "frame"})
    charge_ids = attacks.loc[attacks["UsageType"] == "Charge", ["chara_id", "action_id", "action_index"]].drop_duplicates()
    charges = charges.merge(charge_ids, on="chara_id", how="inner")

    presses = pd.concat([attacks.loc[attacks["UsageType"] != "Charge", press], charges[press]], ignore_index=True)
    state = ["participant_id", "boss_distance", "boss_acting", "combo_index", "attack_state"]
    states = frames.assign(attack_state=metrics.attack_states(frames, actions))[metrics.KEY + ["frame"] + state]
    result = presses.merge(states, on=metrics.KEY + ["frame"], how="inner")

    edges = [low for low, _ in DISTANCE_BANDS.values()] + [np.inf]
    result["band"] = pd.cut(result["boss_distance"], edges, labels=list(DISTANCE_BANDS), right=False).astype(str)
    result["continues_combo"] = result["combo_index"] == result["action_index"]

    return result


def _choice_shares(attacks: pd.DataFrame, action_ids: list, weights: pd.Series) -> np.ndarray:
    weight = attacks["participant_id"].map(weights)
    total = np.array([weight[attacks["action_id"] == action_id].sum() for action_id in action_ids])
    return total / total.sum()


# ---------------------------------------------------------------- 時間などの分布


def _timing_table(
    frames: pd.DataFrame,
    actions: pd.DataFrame,
    master: pd.DataFrame,
    reactions: pd.DataFrame,
    personas: dict,
    weights: pd.Series,
) -> pd.DataFrame:
    charges = metrics.charge_times(frames, actions)
    pickups = metrics.heal_pickups(frames)
    rhythm = metrics.move_rhythm(frames)
    distances = metrics.keep_distances(frames, actions)
    hesitations = metrics.attack_hesitations(frames, actions, master)
    acting_hesitations = metrics.boss_action_hesitations(frames, actions, master)

    samples = {
        # 立ち止まっていた場面は少ないため、ボスの技ごとには分けない
        "EvadeWalk": _observed(metrics.walk_evade_starts(reactions, frames), "walk_start_time"),
        "AttackHesitation": hesitations[hesitations["attack_state"] == metrics.MAIN_READY],
        "AttackHesitationActing": acting_hesitations[acting_hesitations["attack_state"] == metrics.MAIN_READY],
        "Charge": _observed(charges[charges["outcome"] == "fired"], "charge_seconds"),
        # 満タンでは回復アイテムを取れないため、満タンで通りかかったものは除く
        "HealSeekHp": _observed(pickups[pickups["seek_hp"] < 1], "seek_hp"),
        "MoveRun": rhythm[rhythm["moving"]],
        "MoveStop": rhythm[~rhythm["moving"]],
        # ボスが技を使うと離れる人が多いため、分けて計算する
        "KeepDistanceOpen": distances[~distances["boss_acting"]],
        "KeepDistanceActing": distances[distances["boss_acting"]],
    }

    rows = _evade_timing_rows(reactions, personas, weights)
    for kind, table in samples.items():
        rows += _timing_rows(kind, ANY_BOSS_ACTION, _quantiles_by_persona(table, personas, weights), personas)

    short_states = {
        "ComboHesitation": (metrics.MAIN_COMBO, COMBO_PRIOR_COUNT),
        "CooldownHesitation": (metrics.MAIN_COOLDOWN, PRIOR_COUNT),
    }
    for kind, (state, prior_count) in short_states.items():
        for name, table in {kind: hesitations, f"{kind}Acting": acting_hesitations}.items():
            table = table[table["attack_state"] == state]
            quantiles = _state_quantiles_by_persona(table, personas, weights, prior_count)
            rows += _timing_rows(name, ANY_BOSS_ACTION, quantiles, personas)

    return pd.DataFrame(rows).sort_values("PersonaID", kind="stable", ignore_index=True)


def _evade_timing_rows(reactions: pd.DataFrame, personas: dict, weights: pd.Series) -> list:
    evades = _observed(reactions.dropna(subset=["evade_press_time"]), "evade_press_time")
    duration = reactions.groupby("boss_action_id")["warning_duration"].median()
    counts = evades.groupby("boss_action_id").size().reindex(duration.index, fill_value=0)
    enough = counts[counts >= MIN_POOLED_COUNT].index

    rows = []
    for boss_action_id in duration.index:
        fallback = None
        if boss_action_id not in enough:
            substitute = (duration[enough] - duration[boss_action_id]).abs().idxmin()
            print(f"[補完] ボスの技 {int(boss_action_id)} の回避は {counts[boss_action_id]} 件だけなので、"
                  f"技 {int(substitute)} のタイミングを使います")
            fallback = pooled_quantiles(evades[evades["boss_action_id"] == substitute], weights)

        table = evades[evades["boss_action_id"] == boss_action_id]
        rows += _timing_rows("EvadeRoll", int(boss_action_id), _quantiles_by_persona(table, personas, weights, fallback), personas)
    return rows


def _observed(df: pd.DataFrame, column: str) -> pd.DataFrame:
    """打ち切りの無い値の表を、分位点の計算に渡せる形にする"""
    return df.assign(seconds=df[column], observed=True)


def _timing_rows(kind: str, boss_action_id: int, quantiles: dict, personas: dict) -> list:
    return [
        {
            "PersonaID": personas[participant],
            "Kind": kind,
            "BossActionID": boss_action_id,
            "SampleCount": count,
            **dict(zip(QUANTILE_COLUMNS, values)),
        }
        for participant, (count, values) in quantiles.items()
    ]
