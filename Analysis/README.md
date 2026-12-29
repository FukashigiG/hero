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

| ファイル | 内容 |
| --- | --- |
| session.csv | 参加者 ID・熟練度・結果（Cleared / Aborted）・使った AI の種類など（1行） |
| frames.csv | 味方全員の毎フレームの状態と入力。`source` 列が Human / AI、`bt_node` 列が AI のときに動いた BT の末端ノード名。`has_heal_item` / `heal_item_x` / `heal_item_z` は最も近い回復アイテムの有無と位置（列の追加前に記録したログでは欠損値になる） |
| events.csv | 予告の発生・消滅、技の発動、被弾、回避、ノックバック、死亡、入力元の切り替え |

## 出力される指標

| ファイル | 内容 |
| --- | --- |
| reaction_times.csv | 自分が範囲内にいた予告ごとの反応時間（回避系の技 or 範囲から出るまで）と結果 |
| action_usage.csv | 技ごとの使用回数・1分あたり回数 |
| action_by_situation.csv | ボスとの距離 × ボスが技を使っているか ごとの、技を出す頻度と技の割合（段階4の材料） |
| action_by_hp.csv | HP の区分 × ボスが技を使っているか ごとの、技を出す頻度と技の割合 |
| hp_summary.csv | HP の区分ごとの攻撃・回避の頻度、ボスとの距離、反応時間、被弾率など（HP で行動が変わるかの確認用） |
| hp_boss_hp_summary.csv | 自分の HP × ボスの HP の4区分ごとの、hp_summary.csv と同じ指標（ボスの残り HP で行動が変わるかの確認用） |
| punish_latency.csv | ボスの技が終わってから攻撃を始めるまでの時間 |
| movement_summary.csv | 止まっている割合、向きの変わる速さ、移動が続く時間 |
| performance_summary.csv | 被ダメージ、被弾率、反応時間の中央値、クリア時間など（「上手さ」の根拠） |
| *_hist.png | 参加者ごとの分布（人間のみ） |

HP の区分（`hp_band`）は、HP の割合が 0.5 以下なら `low`、超えていれば `high`（`HP_LOW_MAX` で変更できる）。
倒れている間は含めない。reaction_times.csv（予告が出た時点）と punish_latency.csv（ボスの技が終わった時点）にも列がある。
ボスの HP の区分（`boss_hp_band`）は、残り HP の割合が 0.3 以下なら `low`、超えていれば `high`（`BOSS_HP_LOW_MAX` で変更できる）。
ボスがいない間と倒した後は含めない。hp_boss_hp_summary.csv・reaction_times.csv・punish_latency.csv に列がある。
`hp_summary.csv` と `hp_boss_hp_summary.csv` を読むときは、`seconds` / `warnings` / `boss_openings`（元になったデータの量）が十分かを先に確認する。

指標の定義やしきい値は `playlog/metrics.py` の先頭にまとめてある。
