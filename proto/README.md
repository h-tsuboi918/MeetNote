# Proto モジュール

- `buf.yaml`: Lint / Breaking 設定
- `buf.gen.yaml`: Go, C#, gRPC-Web のコード生成パイプライン
- `meetnote/v1alpha/meeting.proto`: 音声ストリーミング API 定義

## コード生成
```bash
cd ..
./scripts/gen_proto.sh
```

出力先
- `proto/gen/go`: Go サーバ/クライアント用
- `proto/gen/csharp`: .NET クライアント用
- `proto/gen/web`: gRPC-Web クライアント用 TypeScript

生成物はリポジトリにコミットしない方針を想定しています（`.gitignore` 済み）。
