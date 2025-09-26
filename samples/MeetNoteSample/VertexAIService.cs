using Google.Cloud.AIPlatform.V1;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using Grpc.Core;
using Grpc.Net.Client;

// Fully qualify Protobuf types to resolve ambiguity
using ProtobufValue = Google.Protobuf.WellKnownTypes.Value;
using ProtobufStruct = Google.Protobuf.WellKnownTypes.Struct;

namespace MeetNoteSample
{
    public class VertexAIService
    {
        public async Task<string> GenerateMinutesAsync(string prompt, AppSettings settings)
        {
            try
            {
                if (string.IsNullOrEmpty(settings.GcpProjectId) || string.IsNullOrEmpty(settings.VertexAILocation) || string.IsNullOrEmpty(settings.VertexAIPublisher) || string.IsNullOrEmpty(settings.VertexAIModelId))
                {
                    return "エラー: Vertex AIの設定が不完全です。設定画面でプロジェクトID、ロケーション、モデルID等を確認してください。";
                }

                var endpoint = EndpointName.FromProjectLocationPublisherModel(settings.GcpProjectId, settings.VertexAILocation, settings.VertexAIPublisher, settings.VertexAIModelId);
                var endpointAddress = $"{settings.VertexAILocation}-aiplatform.googleapis.com";

                var handler = new HttpClientHandler();
                handler.ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator;

                var channel = GrpcChannel.ForAddress($"https://{endpointAddress}", new GrpcChannelOptions {{ HttpHandler = handler }});

                var invoker = channel.CreateCallInvoker();

                var predictionServiceClient = PredictionServiceClient.Create(invoker);

                var instances = new List<ProtobufValue>
                {
                    ProtobufValue.ForStruct(new ProtobufStruct
                    {
                        Fields =
                        {
                            { "prompt", ProtobufValue.ForString(prompt) }
                        }
                    })
                };

                var response = await predictionServiceClient.PredictAsync(endpoint, instances, null);

                var firstPrediction = response.Predictions[0];
                var content = firstPrediction.StructValue.Fields["content"].StringValue;

                return content;
            }
            catch (Exception ex)
            {
                return $"議事録の生成中にエラーが発生しました。\nプロキシ設定、認証情報(ADC)、またはGoogle Cloudプロジェクトの設定を確認してください。\n\n詳細: {ex.Message}";
            }
        }
    }
}
