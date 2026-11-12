# プロジェクト概要

<!-- TODO: 1〜3行でゲームの概要を書く（ジャンル、対象プラットフォームなど） -->

- エンジン: Unity 6 (6000.x)
- 言語: C#（Unityがサポートする言語バージョンの範囲で書く）
- レンダーパイプライン: <!-- TODO: URP / HDRP / Built-in -->
- 入力: <!-- TODO: Input System (新) / Input Manager (旧) -->
- 主要パッケージ: UniTask, UniRx <!-- TODO: DI（VContainer等）、DOTween、Addressables など使っているものを追記 -->

# フォルダ構成

<!-- TODO: 実際の構成に合わせて書き換える -->
- `Assets/_Project/Scripts/` … 自作コード（機能ごとにサブフォルダ）
- `Assets/_Project/Scripts/*/` ごとに asmdef を置き、依存方向を一方向に保つ
- `Assets/Plugins/` などサードパーティ製コードは編集しない

# 設計方針（可読性・拡張性）

- 1クラス1責務。MonoBehaviour は「Unityとの接点（入力・表示・ライフサイクル）」に絞り、ロジックは素の C# クラスに切り出す
- 継承より合成。差し替えが見込まれる境界（入力、セーブ、外部サービスなど）には interface を置く
- 調整用の値やマスターデータは ScriptableObject に置き、コードに直書きしない
- static なグローバル状態やシングルトンを新しく増やさない。必要なら理由をコメントに残す
- 将来のための抽象化はしない。今必要な拡張ポイントだけを作る（YAGNI）
- 既存コードの書き方・命名と一貫させることを、一般的なベストプラクティスより優先する

# コーディング規約

- 命名: クラス・メソッド・プロパティは PascalCase、private フィールドは `_camelCase`、ローカル変数・引数は camelCase、インターフェースは `I` 接頭辞
- Inspector に出す値は `[SerializeField] private` にする。public フィールドは使わない
- 外部に公開するのは必要最小限。読み取り専用で済むものは get-only プロパティや読み取り専用インターフェースで公開する
- 1メソッドは1つのことをする。長くなったら意味のある名前のメソッドに分割する
- マジックナンバーを書かない（定数か SerializeField にする）
- コメントは「何をしているか」ではなく「なぜそうしたか」を書く。public API には `<summary>` を付ける
- Unity オブジェクト（GameObject, Component 等）に `?.` や `??` を使わない（Unity の null 判定をすり抜けるため）。`if (obj != null)` で判定する

# 非同期処理（UniTask）

- 非同期処理は `Task` ではなく `UniTask` を使う
- `async void` は使わない。投げっぱなしにする場合は `UniTaskVoid` か `.Forget()` を使う
- 非同期メソッドは原則 `CancellationToken` を引数に取り、末尾に置く
- MonoBehaviour 内では `destroyCancellationToken` を使い、オブジェクト破棄時に必ずキャンセルされるようにする
- `OperationCanceledException` を握りつぶさない。キャンセルは正常系として扱う

# リアクティブ処理（UniRx）

- 購読は必ず破棄する。MonoBehaviour では `.AddTo(this)`、素のクラスでは `CompositeDisposable` で管理し `IDisposable` を実装する
- `Subject` / `ReactiveProperty` は private に持ち、外部へは `IObservable<T>` / `IReadOnlyReactiveProperty<T>` として公開する
- 長いオペレーターチェーンは途中を意味のある名前の変数やメソッドに分けて読みやすくする
- 単純な1回限りの待ちは UniRx ではなく UniTask で書く（使い分け: 継続的なイベントの流れ = UniRx、一連の非同期手続き = UniTask）

# パフォーマンス

- `Update` などの毎フレーム処理で `GetComponent`、`Find` 系、LINQ、文字列結合、不要な new をしない
- コンポーネント参照は `Awake` でキャッシュするか SerializeField で渡す
- 頻繁に生成・破棄するオブジェクトはプール（`UnityEngine.Pool.ObjectPool<T>` など）を検討する

# 作業ルール（Claude への指示）

- 複数ファイルにまたがる変更や設計に関わる変更は、実装前に方針と変更ファイル一覧を提示して確認を取る
- 次のファイルは直接編集しない: `*.meta`, `*.unity`, `*.prefab`, `*.asset`, `ProjectSettings/`, `Packages/manifest.json`
- パッケージの追加・更新はしない。必要なら提案だけする
- Unity エディタ上での作業（コンポーネントのアタッチ、Inspector での参照設定、レイヤー設定など）が必要な場合は、変更の最後に手順として箇条書きで伝える
- コンパイルの確認は私が Unity で行う。エラーを渡したら原因を説明してから修正する
- 不明な仕様は推測で埋めず、質問する
