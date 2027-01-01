# プレイログ集計（ResearchPlan.md 段階2）

Unity でプレイすると `PlayLogs/<session_id>/` にログが保存される（Assets/Script/Log/ が書き出す）。
ここのスクリプトでそれを集計し、指標の CSV とグラフを `Analysis/output/` に書き出す。

## 準備（初回のみ。作成済みなら不要）

```powershell
python -m venv Analysis/.venv
Analysis/.venv/Scripts/python -m pip install -r Analysis/requirements.txt
```

## 実行

```powershell
Analysis/.venv/Scripts/python Analysis/report.py
```

## ログの形式

`session.csv` の `ai_type` は味方の AI の種類（`BehaviorTree_RuleBased` = BTのみ、`BehaviorTree_Statistical_P03` = P03 の癖のハイブリッド）。
味方ごとに違うときは、`party_chara_ids` と同じ順にスラッシュ区切りで並ぶ。

| ファイル | 内容 |
| --- | --- |
| session.csv | 参加者 ID・熟練度・結果（Cleared / Aborted）・使った AI の種類など（1行） |
| frames.csv | 味方全員の毎フレームの状態と入力。`source` 列が Human / AI、`bt_node` 列が AI のときに動いた BT の末端ノード名。`has_heal_item` / `heal_item_x` / `heal_item_z` は最も近い回復アイテムの有無と位置（列の追加前に記録したログでは欠損値になる） |
| events.csv | 予告の発生・消滅、技の発動、被弾、回避、ノックバック、死亡、入力元の切り替え |

## 出力される指標

| ファイル | 内容 |
| --- | --- |
| reaction_times.csv | 自分が範囲内にいた予告ごとの反応時間（回避系の技 or 範囲から出るまで）と結果 |
| evade_timing_summary.csv | ボスの技ごとの、回避系の技を出した割合と、出すタイミング（予告が出てから / 攻撃が出るまで）の分位点 |
| participant_weights.csv | 参加者ごとの記録時間と、全員分をまとめるときの重み |
| action_usage.csv | 技ごとの使用回数・1分あたり回数 |
| action_by_situation.csv | ボスとの距離 × ボスが技を使っているか ごとの、技を出す頻度と技の割合（段階4の材料） |
| action_by_situation_pooled.csv | action_by_situation.csv を、重みをそろえて全員分まとめたもの |
| charge_times.csv | チャージ技を溜めた時間と終わり方（`fired` 発動 / `evade_cancel` 回避で中断 / `interrupted` その他の中断） |
| heal_pickups.csv | 回復アイテムを取った場面ごとの、向かい始めたときの HP・距離・かかった時間 |
| heal_seek_by_hp.csv | HP の区分ごとの、回復アイテムへ向かい始める頻度（取れるアイテムがあった時間1分あたり） |
| action_by_hp.csv | HP の区分 × ボスが技を使っているか ごとの、技を出す頻度と技の割合 |
| hp_summary.csv | HP の区分ごとの攻撃・回避の頻度、ボスとの距離、反応時間、被弾率など（HP で行動が変わるかの確認用） |
| hp_boss_hp_summary.csv | 自分の HP × ボスの HP の4区分ごとの、hp_summary.csv と同じ指標（ボスの残り HP で行動が変わるかの確認用） |
| punish_latency.csv | ボスの技が終わってから攻撃を始めるまでの時間 |
| movement_summary.csv | 止まっている割合、向きの変わる速さ、移動が続く時間 |
| performance_summary.csv | 被ダメージ、被弾率、反応時間の中央値、クリア時間など（「上手さ」の根拠） |
| *_hist.png | 参加者ごとの分布（人間のみ） |

HP の区分（`hp_band`）は、HP の割合が 0.5 以下なら `low`、超えていれば `high`（`HP_LOW_MAX` で変更できる）。
倒れている間は含めない。reaction_times.csv（予告が出た時点）と punish_latency.csv（ボスの技が終わった時点）にも列がある。
ボスの HP の区分（`boss_hp_band`）は、残り HP の割合が 0.15 以下なら `low`、超えていれば `high`（`BOSS_HP_LOW_MAX` で変更できる）。
ボスがいない間と倒した後は含めない。hp_boss_hp_summary.csv・reaction_times.csv・punish_latency.csv に列がある。
`hp_summary.csv` と `hp_boss_hp_summary.csv` を読むときは、`seconds` / `warnings` / `boss_openings`（元になったデータの量）が十分かを先に確認する。

### 読むときの注意

- **参加者の重み**: `participant_id` が `ALL` の行と `action_by_situation_pooled.csv` は、全員が同じ時間だけ遊んだとみなして計算する（長く遊んだ人に偏らないようにするため）。`count` / `seconds` などの量は、重みを掛ける前の実際の値
- **回避のタイミング**: `reaction_time` は「回避系の技」と「範囲から出た」の早いほうなので、もともと移動していて範囲から出たものも混ざる（`was_moving` で見分ける）。回避の技だけを見るときは `evade_time` / `evade_remaining` を使う
- **押した時刻と出た時刻**: `evade_press_time` は回避のボタンを最初に押した時刻（避けようとしたか）、`evade_time` は技が実際に出た時刻（避けられたか）。攻撃中などに押すと、押しても技は出ない
- **攻撃が出るまで**: `evade_remaining` の基準は予告が消えた瞬間。遠距離攻撃（ボスの技 203）では弾を撃った瞬間で、着弾ではない
- **チャージ**: 中断されたものは溜めるつもりだった長さが分からないため、長さの分布には `fired` だけを使う
- **回復**: 向かったが取れなかった場面は含まない。`seek_distance` が短いものは通りがかりの可能性がある

## 統計モデルの作成（ResearchPlan.md 段階4）

人間のログから参加者ごとの癖を計算し、ゲームが読む CSV を `Assets/Data/` に書き出す。
この CSV は手で編集しない（ログを足したら作り直す）。

```powershell
Analysis/.venv/Scripts/python Analysis/build_model.py
```

評価用に一部の参加者を除いて作るときは、ゲームのモデルを上書きしないよう出力先を変える。

```powershell
Analysis/.venv/Scripts/python Analysis/build_model.py --exclude P03 --out Analysis/output/model_without_P03
```

| ファイル | 内容 |
| --- | --- |
| PersonaData.csv | 癖の一覧。`ID` は参加者 ID の番号（P03 → 3）。`FarAttackRate` は、ボスから 6m 以上離れたときに、近づく前にそこから攻撃する割合。`EngagePerSecond` は、攻撃が届かない所にいてボスに隙があるとき、1 秒あたりに攻めに行く回数。`ComboRate` は、連続攻撃の続き（2 段目以降）を出せるときに攻撃するなら、別の技に変えずに続きを出す割合 |
| PersonaBossActionData.csv | ボスの技ごとの、回避技で避けようとする割合（`RollRate`、ボタンを押したかで数え、攻撃中などで出なかったものも含む）、歩いて避ける割合（`WalkRate`、残りは避けない）、技の最中に攻撃する割合（`AttackRate`、攻撃できる瞬間があったものだけで数える） |
| PersonaAttackChoiceData.csv | 距離（Near: 2.5m 未満 / Mid: 6m 未満 / Far: 6m 以上）× ボスが技中か × 主力の攻撃（連続攻撃できる技＝通常攻撃）が使えるか（`MainReady`）ごとの、攻撃技の割合。連続攻撃の続きを出せる状態だったものは除く（`ComboRate` で扱う）。チャージ技は溜め始めた時点の状況で数える |
| PersonaTimingData.csv | 時間や距離などの分布（P0～P100 の分位点）。`BossActionID` は EvadeRoll 以外では 0 |

`Kind` の意味：

| Kind | 内容 |
| --- | --- |
| EvadeRoll | 予告が出てから回避技のボタンを最初に押すまで（秒）。技が出なかったものも含む |
| EvadeWalk | 歩いて避けるときの、予告が出てから歩き始めるまで（秒）。予告が出た時点で止まっていた場面だけで測り、ボスの技では分けない |
| AttackHesitation | ボスに隙があり、技が届いて使える状態になってから攻撃するまで（秒）。主力の攻撃がすぐ使えるときだけで測る |
| CooldownHesitation | 同じく、主力の攻撃がクールタイム中で、別の攻撃技が届くときの、攻撃するまで（秒） |
| AttackHesitationActing / CooldownHesitationActing / ComboHesitationActing | 上の 3 つの、ボスの技の最中のもの。攻撃するかどうかは `AttackRate` で決めるため、実際に攻撃した技だけで測る |
| ComboHesitation | 同じく、連続攻撃の続き（2 段目以降）を出せる状態になってから攻撃するまで（秒） |
| Charge | チャージ技を溜める時間（秒） |
| HealSeekHp | 回復アイテムへ向かい始めた HP の割合 |
| MoveRun / MoveStop | 移動し続ける / 止まり続ける時間（秒）。ボスから 2.5m 以上離れているときだけで測る |
| KeepDistanceOpen / KeepDistanceActing | ボスが技を使っていない / 使っている間の、ボスとの距離（m）。自由に動ける時間 2 秒を 1 件と数え、攻撃するために近づいていた途中は除く |

- **避ける必要がなかった予告**: 攻撃が出る前に消えたものと、すでに回避中だったものは、避け方の割合と時刻に使わない（`metrics.avoidable_warnings`）
- **個人のデータが少ない項目**: 全員分の値を 10 件分混ぜて補う（`playlog/model.py` の `PRIOR_COUNT`）。`SampleCount` などの件数は、混ぜる前の本人の件数
- **連続攻撃の続き**: `ComboRate` と ComboHesitation だけは、混ぜる量を 2 件分に減らす（`COMBO_PRIOR_COUNT`）。続きをほとんど出さない人の癖が消えないようにするため
- **攻撃しなかった場面**: ComboHesitation と CooldownHesitation では、攻撃しないまま場面が終わった割合を 10 秒（`NEVER_SECONDS`）で表す
- **打ち切り**: AttackHesitation・MoveRun・MoveStop は、途中で攻撃や被弾などに遮られたものを「少なくともその時間は続いた」として扱う（カプラン・マイヤー法）。`SampleCount` には最後まで測れたものだけを数える。遮られたものが多い人では、長いほうの分位点が実際より短めになる

指標の定義やしきい値は `playlog/metrics.py` の先頭にまとめてある。
