# Repository Guidelines

## プロジェクト構成とモジュール
- `client/` Windows 11 向け WPF クライアント。音声キャプチャと gRPC 送信の UI/オーディオ処理を担当。
- `server/` Go 製リレーサーバ。gRPC 終端と Google Cloud Speech / Vertex AI 連携の実装を格納。
- `proto/` Protocol Buffers 定義と Buf 設定、生成物は `proto/gen/{go,csharp}` に配置。
- `envoy/` gRPC-Web/WS ブリッジ設定、ローカル検証用の Envoy バンドル。
- `infra/` Terraform など IaC 資材。Cloud Run や GCS バケットの雛形を管理。
- `docs/`, `scripts/`, `tools/` はアーキテクチャ資料、開発補助スクリプト、CI ユーティリティを収容。

## ビルド・テスト・開発コマンド
- `./scripts/gen_proto.sh` : Buf を用いて Go / C# のスタブを再生成。初回は `npx --yes buf generate` が呼ばれます。
- `cd server && MEETNOTE_GCP_PROJECT=dummy go run ./cmd/relay` : ローカルでリレーサーバを起動し API の疎通を確認。
- `cd server && go test ./...` : Go ユニットテスト一式を実行。新規ロジック追加時は `-cover` でカバレッジ確認。
- `dotnet build client/MeetNoteClient.sln` : クライアントのビルド検証。生成コードを更新した後は再ビルドしてください。

## コーディングスタイルと命名規約
- Go : `gofmt` と `golangci-lint run` を必須。パッケージ名は短い小文字、公開 API は PascalCase、内部関数は lowerCamelCase。
- C# : `dotnet format` で Roslyn Analyzer を解消。クラス/メソッドは PascalCase、フィールドは `_camelCase`、XAML 要素は貼付け先を示す PascalCase 名。
- Proto : `buf format` / `buf lint` を通過させ、フィールド名は snake_case、サービス名と RPC は PascalCase を維持。

## テストガイドライン
- Go テストは `*_test.go` に配置し、`Test{Unit}` 形式でシナリオごとに table-driven を採用。外部 API コールはインターフェースでモック化。
- クライアント側はテストプロジェクト準備中。UI ロジックを追加する場合は `client/Tests/` 以下に xUnit プロジェクトを作成し `dotnet test` で実行結果を共有。
- プロトコル変更時は `proto` 更新 → 生成 → `server` / `client` のテストまでを一連の確認事項として PR に記載。

## コミット・Pull Request ガイドライン
- ブランチは `feature/<topic>` から開始し、`develop` へマージするフローを維持。長期作業は細分化してください。
- コミットメッセージは命令形 + 要約 (例: `feat: add relay config loader`) を推奨。複数論点はコミットを分割。
- PR では関連 Issue をリンクし、背景・変更点・検証コマンド (`go test ./...`, `dotnet build` など) を箇条書きで記述。UI 変更はスクリーンショットも添付。
- CI が未整備の領域はローカル結果を添付し、レビュー前に差分がフォーマッタ済みか再確認してください。

## セキュリティと設定のヒント
- GCP プロジェクト ID や認証情報は環境変数で渡し、`infra/` の tfvars や `.cache/` 生成物はコミットしない。
- ローカル検証に必要なサンプル資格情報は `docs/` のドラフトに追記する形で共有し、リポジトリへ平文保存しない。
