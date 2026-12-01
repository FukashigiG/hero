# プロジェクト概要

このプロジェクトは、自身の所属する大学における卒業研究で取り扱うためのものになります。
卒業研究のテーマは「ビヘイビアツリーとAIによる学習を組み合わせ、人間らしい（NPCっぽさが無い）挙動をとるNPCを実装する」です。
詳細な計画は「ResearchPlan.md」に記述してあります。

# ゲーム概要
このゲームは、プレイヤーがキャラクターを操作してボスと戦うバトルアクションゲームです。
プレイヤーはキャラクターの持つ4つのアクションを使い分けることでボスの攻撃を回避し、隙に攻撃を入れるなどをして上手く立ち回ることで勝利を目指します。


- エンジン: Unity 6 (6000.4)
- 言語: C#
- レンダーパイプライン: URP（攻撃予告の表示に DecalProjector を使用）
- 入力: Input System (新)。`PlayerInput` の Send Messages 方式（`OnAction_A` などのメソッドで受ける）
- 使用ライブラリ: UniTask, UniRx（どちらも `Assets/Plugins/` に直接配置）、Cinemachine 3、AI Navigation (NavMeshAgent)、TextMeshPro

## ゲームの仕組み（コードを読む前提知識）

- パーティ制: 複数の味方キャラがいて、操作対象を切り替えられる（`PlayerContext.ChangeCtrlTarget`）。操作していない味方は NavMesh で操作キャラに追従する
- 各キャラ（味方・敵共通）は `MobContext` を中心に `MobCtrler`（行動制御）と `MobStatus`（HP・ステータス）を持つ。味方/敵/ボスの違いは `MobCtrler` の派生クラスで表す
- 各キャラは4つのアクション（A/B/X/Y）を持つ。アクションは `ActionBase` 派生クラスで、`ActionFactory` が CSV の ID から生成する
- アクションの使用タイプ（`ActionUsageType`）
  - Normal: 押した瞬間に発動。コンボ数の分だけ連続使用できる
  - Charge: 押している間チャージし、離したときにチャージ量に応じて発動
  - Press: 押している間だけ効果が続く（ガードなど）
- アクションの流れ: `Execute`（使用した瞬間）→ アニメーションイベント `ActionPoint` で `Action`（攻撃判定など）→ アニメーションイベント `ReleasePoint` またはノックバックで `OnRelease`
- 敵の攻撃予告は `DamageWarningMessage` を `MessageBroker` で発行し、`PlayerContext` が受け取って表示する
- ガジェット: 開発途中（`PlayerGadget`, `Gadget/` はまだ中身なし）

# フォルダ構成

- `Assets/Script/` … 自作コード（ここだけ編集対象）
- `Assets/Data/` … マスターデータ CSV
- `Assets/Plugins/`（UniRx, UniTask）、`Assets/Thirdparty/`、`Assets/TextMesh Pro/` … サードパーティ製。編集しない

# 設計方針（可読性・拡張性）

- 1クラス1責務。**新規に作るクラス**では、MonoBehaviour は「Unityとの接点（入力・表示・ライフサイクル）」に絞り、ロジックは素の C# クラスに切り出す
  - 既存の大きなクラス（`MobCtrler` など）を分割したほうがよいと判断した場合は、実装に混ぜずに提案として先に相談する
- 継承より合成。差し替えが見込まれる境界には interface を置く（今あるもの: 行動の入力元がプレイヤーか AI か、など）
- 将来のための抽象化はしない。今必要な拡張ポイントだけを作る（YAGNI）
- static なグローバル状態やシングルトンを新しく増やさない
  - 既存のもの（`PlayerContext.Instance`, `ActionDataReader.Instanse`, `DamageTextGen.Instance`, `PlayerUIElementManager.Instance`, `BattleManager.Instance`）と `MessageBroker.Default` は使ってよい
  - どうしても新しく必要な場合は理由をコメントに残し、実装前に相談する

## 値の置き場所

マジックナンバーは書かない。次の基準で置き場所を決める。

- キャラ・技・敵などのマスターデータ（HP、威力、射程、クールタイム、技 ID など）→ `Assets/Data/` の CSV
- プレハブやシーンごとに調整したい値（探索範囲、移動距離、演出の時間など）→ `[SerializeField]`
- 調整しない固定の値（重力加速度など）→ `const`

既存コードには直書きの値が多く残っている。触った箇所の値を上の基準に移すのはよいが、関係ない箇所まで一括で直すときは先に相談する。

# コーディング規約

既存コードはこの規約より前に書かれており、命名などが異なる。次のように扱う。

- **新規ファイル**: この規約に従う
- **既存ファイルの編集**: そのファイル内の書き方に合わせる（1ファイル内で命名を混在させない）
- 既存の命名や綴り（`Difinition`, `GadgedBase`, `Instanse` など）は勝手に直さない。直すべきと思ったら提案する

規約:

- 命名: クラス・メソッド・プロパティは PascalCase、private フィールドは `_camelCase`、ローカル変数・引数は camelCase、インターフェースは `I` 接頭辞
- Inspector に出す値は `[SerializeField] private` にする。public フィールドは使わない
- 外部に公開するのは必要最小限。読み取り専用で済むものは get-only プロパティや読み取り専用インターフェースで公開する
- 1メソッドは1つのことをする。長くなったら意味のある名前のメソッドに分割する
- コメントは「何をしているか」ではなく「なぜそうしたか」を書く。public API には `<summary>` を付ける
- Unity オブジェクト（GameObject, Component 等）に `?.` や `??` を使わない（Unity の null 判定をすり抜けるため）。`if (obj != null)` で判定する
- 使っていない `using` は書かない

## ファイル形式

- `.cs` と `.csv` は **UTF-8（BOM 付き）・改行 CRLF** で保存する（Shift-JIS で保存しない）
- CSV は1行目がヘッダー。パーサはカンマで単純分割しているため、値にカンマや改行を含めない
- CSV に列を追加・変更するときは、対応する `Assets/Script/CSV/` のローダーも合わせて修正する

# 非同期処理（UniTask）

- 非同期処理は `Task` ではなく `UniTask` を使う
- `async void` は使わない。投げっぱなしにする場合は `UniTaskVoid` か `.Forget()` を使う
- 非同期メソッドは原則 `CancellationToken` を引数に取り、末尾に置く
- MonoBehaviour 内では `destroyCancellationToken` を使い、オブジェクト破棄時に必ずキャンセルされるようにする（既存コードの `GetCancellationTokenOnDestroy()` も同等なのでそのままでよい）
- 素の C# クラス（`ActionBase` 派生など）は自分でトークンを作らず、持ち主の MonoBehaviour から引数で受け取る
- `while (true)` のループは必ずトークンで止まるようにする
- `OperationCanceledException` を握りつぶさない。キャンセルは正常系として扱う

# リアクティブ処理（UniRx）

- 購読は必ず破棄する。MonoBehaviour では `.AddTo(this)`、素のクラスでは `CompositeDisposable` で管理し `IDisposable` を実装する
- `Subject` / `ReactiveProperty` は private に持ち、外部へは `IObservable<T>` / `IReadOnlyReactiveProperty<T>` として公開する
- 長いオペレーターチェーンは途中を意味のある名前の変数やメソッドに分けて読みやすくする
- 単純な1回限りの待ちは UniRx ではなく UniTask で書く（使い分け: 継続的なイベントの流れ = UniRx、一連の非同期手続き = UniTask）

# パフォーマンス

- `Update` などの毎フレーム処理で `GetComponent`、`Find` 系、LINQ、文字列結合、不要な new をしない
- Animator のパラメータやステート名は `Animator.StringToHash` でキャッシュする。Input System のアクションも `actions["Move"]` を毎フレーム引かずにキャッシュする
- コンポーネント参照は `Awake` でキャッシュするか SerializeField で渡す
- 頻繁に生成・破棄するオブジェクト（敵、ダメージテキスト、攻撃予告など）はプール（`UnityEngine.Pool.ObjectPool<T>` など）を検討する

# 作業ルール（Claude への指示）

- 応答（説明・質問・報告・確認など）は日本語で行う
- 複数ファイルにまたがる変更や設計に関わる変更は、実装前に方針と変更ファイル一覧を提示して確認を取る
- 次のファイルは直接編集しない: `*.meta`, `*.unity`, `*.prefab`, `*.asset`, `*.inputactions`, `*.controller`, `*.anim`, `*.mat`, `ProjectSettings/`, `Packages/manifest.json`
- パッケージやプラグインの追加・更新はしない。必要なら提案だけする
- Unity エディタ上での作業（コンポーネントのアタッチ、Inspector での参照設定、レイヤー設定、アニメーションイベントの設定など）が必要な場合は、変更の最後に手順として箇条書きで伝える
- コンパイルの確認は私が Unity で行う。エラーを渡したら原因を説明してから修正する
- 不明な仕様は推測で埋めず、質問する
- 作業中に依頼と関係ない不具合を見つけたら、勝手に直さず報告する
