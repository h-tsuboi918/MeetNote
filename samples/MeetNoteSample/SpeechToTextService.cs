using Google.Cloud.Speech.V2;
using Google.Protobuf;
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MeetNoteSample
{
    public class SpeechToTextService
    {
        public async Task<string> TranscribeAsync(string audioFilePath, AppSettings settings)
        {
            try
            {
                if (string.IsNullOrEmpty(settings.GcpProjectId) || string.IsNullOrEmpty(settings.SpeechRecognizerLocation) || string.IsNullOrEmpty(settings.SpeechRecognizerId))
                {
                    return "エラー: Speech-to-Textの設定が不完全です。設定画面でプロジェクトID、ロケーション、認識エンジンIDを確認してください。";
                }

                var speechClient = await SpeechClient.CreateAsync();

                var recognizerName = new RecognizerName(settings.GcpProjectId, settings.SpeechRecognizerLocation, settings.SpeechRecognizerId);

                var recognitionConfig = new RecognitionConfig
                {
                    Features = new RecognitionFeatures
                    {
                        DiarizationConfig = new SpeakerDiarizationConfig
                        {
                            MinSpeakerCount = 1,
                            MaxSpeakerCount = 6,
                        }
                    },
                    AutoDecodingConfig = new AutoDetectDecodingConfig(),
                };

                var audioBytes = await File.ReadAllBytesAsync(audioFilePath);
                var recognitionRequest = new RecognizeRequest
                {
                    Recognizer = recognizerName.ToString(),
                    Config = recognitionConfig,
                    Content = ByteString.CopyFrom(audioBytes),
                };

                var response = await speechClient.RecognizeAsync(recognitionRequest);

                var lastResult = response.Results.LastOrDefault();
                if (lastResult == null || !lastResult.Alternatives.Any())
                {
                    return "(音声が検出されませんでした)";
                }

                var alternative = lastResult.Alternatives[0];
                var sb = new StringBuilder();
                string currentSpeakerLabel = "";

                foreach (var word in alternative.Words)
                {
                    if (word.SpeakerLabel != currentSpeakerLabel)
                    {
                        currentSpeakerLabel = word.SpeakerLabel;
                        sb.Append("\n\nスピーカー " + currentSpeakerLabel + ": ");
                    }
                    sb.Append(word.Word + " ");
                }

                return sb.ToString().Trim();
            }
            catch (Exception ex)
            {
                return "文字起こし中にエラーが発生しました。\nプロキシ設定、認証情報(ADC)、またはGoogle Cloudプロジェクトの設定を確認してください。\n\n詳細: " + ex.Message;
            }
        }
    }
}