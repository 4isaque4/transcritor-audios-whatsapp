using WhatsAppAudioTranscriber.Audio;

namespace WhatsAppAudioTranscriber.Audio.Tests;

public sealed class NativeDependencyLocatorTests
{
    [Fact]
    public void FromAppDirectory_Resolves_Both_Diarization_Models()
    {
        var paths = NativeDependencyPaths.FromAppDirectory("C:/app");

        Assert.EndsWith(
            "vendor/diarization/segmentation/model.onnx",
            paths.DiarizationSegmentation.Replace('\\', '/'));
        Assert.EndsWith(
            "vendor/diarization/embedding/3dspeaker_speech_eres2net_base_sv_zh-cn_3dspeaker_16k.onnx",
            paths.DiarizationEmbedding.Replace('\\', '/'));
    }
}
