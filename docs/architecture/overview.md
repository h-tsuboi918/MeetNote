# アーキテクチャ概要 (A 案)

- クライアント (Windows / .NET 8 / WPF)
  - WASAPI によるマイク・ループバック入力の同時キャプチャ
  - WebRTC APM (AEC/NS/AGC) を P/Invoke で適用
  - 単一ミックスを gRPC / gRPC-Web / WebSocket / バッチの優先順で Google Cloud Speech v2 へ送信
  - ローカルにローテーション WAV とメタデータを保存
- 中継サーバ (Go / Cloud Run)
  - クライアントトランスポートを受け、Speech v2 ストリーミング API に橋渡し
  - Vertex AI Gemini によるリアルタイム要約・確定議事録生成
  - Cloud Storage への音声ファイル暗号化保存
- Envoy プロキシ
  - gRPC-Web / WebSocket → gRPC ブリッジ
  - mTLS / 証明書差し替え対応
- インフラ
  - Cloud Run, Cloud Storage, Secret Manager, Cloud Logging/Monitoring
  - Terraform モジュールで展開

主要コンポーネント間の詳細なシーケンスは `docs/architecture/sequence-client-server.md` (TODO) に記載予定です。
