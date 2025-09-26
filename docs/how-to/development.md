# 開発手順メモ (初稿)

## 共通前提
- Windows 11 (クライアント開発)
- macOS / Linux でもサーバ + proto の開発が可能

## 必要ツール
- Visual Studio 2022 (17.11+) with .NET 8 SDK
- Go 1.22
- Node.js 18 (Buf CLI インストール用)
- Docker Desktop
- Google Cloud SDK (`gcloud`)

## 初期セットアップ
```powershell
# Buf CLI
choco install buf

# Go 依存管理
go install google.golang.org/protobuf/cmd/protoc-gen-go@latest
go install google.golang.org/grpc/cmd/protoc-gen-go-grpc@latest

# .NET ツール
dotnet tool install --global dotnet-format
```

## コード生成
```bash
./scripts/gen_proto.sh
```

## ローカルテスト
- クライアント: `dotnet build client/WPFApp/MeetNote.Client.sln`
- サーバ: `go test ./...`
- Envoy: `docker compose -f envoy/docker-compose.yaml up`

TODO: 具体的なソリューションファイル・Docker 設定が整い次第更新します。
