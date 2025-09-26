# Relay サーバーモジュール

## 役割
- クライアントからの gRPC / gRPC-Web / WebSocket を終端
- Google Cloud Speech-to-Text v2 へストリーミング橋渡し
- 部分文字起こしのバッファリングと Vertex AI Gemini 呼び出し
- Cloud Storage への音声/ログ保存

## 実装ステータス
- [x] 設定ロードの雛形
- [x] gRPC サービスのスケルトン
- [ ] Speech API 連携
- [ ] Vertex AI 要約
- [ ] 認証 (OIDC / API キー)

## ローカル実行
```bash
cd server
MEETNOTE_GCP_PROJECT=dummy go run ./cmd/relay
```

## テスト
```bash
cd server
go test ./...
```

Cloud Run 用 Dockerfile は `server/Dockerfile` に配置済みです。
