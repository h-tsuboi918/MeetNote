package transport

import (
    "context"

    meetingpb "github.com/meetnote/meetnote/proto/gen/go/meetnote/v1alpha"
    "github.com/meetnote/meetnote/server/internal/config"
    "google.golang.org/grpc"
)

// RelayServer は gRPC サーバ実装の薄いラッパーです。
type RelayServer struct {
    cfg *config.Config
    meetingpb.UnimplementedMeetingRelayServiceServer
}

// NewRelayServer は構造体を初期化します。
func NewRelayServer(cfg *config.Config) *RelayServer {
    return &RelayServer{cfg: cfg}
}

// Register は gRPC サーバへサービスを登録します。
func (s *RelayServer) Register(grpcServer *grpc.Server) {
    meetingpb.RegisterMeetingRelayServiceServer(grpcServer, s)
}

// AudioStream は TODO: Google Cloud Speech へのブリッジを実装予定です。
func (s *RelayServer) AudioStream(stream meetingpb.MeetingRelayService_AudioStreamServer) error {
    for {
        chunk, err := stream.Recv()
        if err != nil {
            return err
        }

        _ = chunk // TODO: Speech API へストリーミング

        if err := stream.Send(&meetingpb.TranscriptionEvent{
            Event: &meetingpb.TranscriptionEvent_Control{
                Control: &meetingpb.ControlMessage{
                    Type:   meetingpb.ControlMessage_ACK,
                    Detail: "chunk received",
                },
            },
        }); err != nil {
            return err
        }
    }
}

// 健康チェックなどで利用予定。
func (s *RelayServer) Ping(ctx context.Context) error {
    _ = ctx
    return nil
}
