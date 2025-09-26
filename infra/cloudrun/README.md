# Cloud Run デプロイ方針 (ドラフト)

## 構成
- Cloud Run サービス `meetnote-relay`
- VPC コネクタ (企業ネットワークと接続する場合)
- Cloud Storage バケット `meetnote-audio-<env>`
- Secret Manager: Google サービスアカウント鍵 (Workload Identity Federation 推奨)

## デプロイ手順 (概要)
1. Terraform で IAM / Storage / Secret を作成
2. `gcloud builds submit server/` で Container Build を作成
3. `gcloud run deploy` で Cloud Run に配置
4. Envoy (もしくは API Gateway) を介して外部公開

詳細な Terraform モジュールは `infra/cloudrun/main.tf` (TODO) に追加します。
