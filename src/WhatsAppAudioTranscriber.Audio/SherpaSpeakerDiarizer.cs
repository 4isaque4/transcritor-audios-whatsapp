using SherpaOnnx;
using WhatsAppAudioTranscriber.Core;

namespace WhatsAppAudioTranscriber.Audio;

public sealed record DiarizationPaths(string SegmentationModel, string EmbeddingModel);

public sealed class SherpaSpeakerDiarizer : ISpeakerDiarizer, IDisposable
{
    private readonly OfflineSpeakerDiarization diarizer;

    public SherpaSpeakerDiarizer(DiarizationPaths paths, float clusteringThreshold = 0.5F)
    {
        var config = new OfflineSpeakerDiarizationConfig();
        config.Segmentation.Pyannote.Model = paths.SegmentationModel;
        config.Embedding.Model = paths.EmbeddingModel;
        config.Clustering.Threshold = clusteringThreshold;
        diarizer = new OfflineSpeakerDiarization(config);
    }

    public Task<IReadOnlyList<SpeakerInterval>> DiarizeAsync(string wavPath, CancellationToken ct)
        => Task.Run<IReadOnlyList<SpeakerInterval>>(() =>
        {
            ct.ThrowIfCancellationRequested();
            var reader = Pcm16WaveReader.Read(wavPath);
            if (reader.SampleRate != diarizer.SampleRate)
                throw new UserFacingException($"O áudio precisa ter {diarizer.SampleRate} Hz para separar as vozes.");

            var callbackHandler = (int processed, int total, IntPtr argument)
                => ct.IsCancellationRequested ? 1 : 0;
            var callback = new OfflineSpeakerDiarizationProgressCallback(callbackHandler);
            var segments = diarizer.ProcessWithCallback(reader.Samples, callback, IntPtr.Zero);
            ct.ThrowIfCancellationRequested();

            return segments
                .Select(segment => new SpeakerInterval(
                    TimeSpan.FromSeconds(segment.Start),
                    TimeSpan.FromSeconds(segment.End),
                    segment.Speaker))
                .ToArray();
        }, ct);

    public void Dispose() => diarizer.Dispose();
}
