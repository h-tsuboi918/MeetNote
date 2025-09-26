package main

import (
    "context"
    "log"
    "net"
    "net/http"
    "os"
    "time"

    "github.com/meetnote/meetnote/server/internal/config"
    "github.com/meetnote/meetnote/server/internal/transport"
    "google.golang.org/grpc"
)

func main() {
    ctx := context.Background()

    cfg, err := config.Load()
    if err != nil {
        log.Fatalf("config load failed: %v", err)
    }

    srv := transport.NewRelayServer(cfg)

    grpcServer := grpc.NewServer()
    srv.Register(grpcServer)

    lis, err := net.Listen("tcp", cfg.GRPCListenAddr)
    if err != nil {
        log.Fatalf("failed to listen on %s: %v", cfg.GRPCListenAddr, err)
    }

    go func() {
        mux := http.NewServeMux()
        mux.HandleFunc("/healthz", func(w http.ResponseWriter, r *http.Request) {
            w.WriteHeader(http.StatusOK)
            _, _ = w.Write([]byte("ok"))
        })

        httpServer := &http.Server{
            Addr:              cfg.HTTPListenAddr,
            Handler:           mux,
            ReadHeaderTimeout: 5 * time.Second,
        }

        if err := httpServer.ListenAndServe(); err != nil && err != http.ErrServerClosed {
            log.Printf("http server stopped: %v", err)
        }
    }()

    log.Printf("gRPC listening on %s", cfg.GRPCListenAddr)

    if err := grpcServer.Serve(lis); err != nil {
        log.Printf("grpc server stopped: %v", err)
        os.Exit(1)
    }

    <-ctx.Done()
}
