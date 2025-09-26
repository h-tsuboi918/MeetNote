package config

import (
    "fmt"
    "os"
)

// Config は中継サーバの基本設定です。
type Config struct {
    GRPCListenAddr string
    HTTPListenAddr string
    GoogleProject  string
    GoogleRegion   string
}

// Load は環境変数から設定を読み込みます。
func Load() (*Config, error) {
    cfg := &Config{
        GRPCListenAddr: getEnv("MEETNOTE_GRPC_ADDR", ":8080"),
        HTTPListenAddr: getEnv("MEETNOTE_HTTP_ADDR", ":8090"),
        GoogleProject:  os.Getenv("MEETNOTE_GCP_PROJECT"),
        GoogleRegion:   getEnv("MEETNOTE_GCP_REGION", "asia-northeast1"),
    }

    if cfg.GoogleProject == "" {
        return nil, fmt.Errorf("MEETNOTE_GCP_PROJECT is required")
    }

    return cfg, nil
}

func getEnv(key, fallback string) string {
    if v := os.Getenv(key); v != "" {
        return v
    }
    return fallback
}
