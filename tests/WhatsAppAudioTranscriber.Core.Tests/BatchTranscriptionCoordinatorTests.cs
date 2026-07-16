using WhatsAppAudioTranscriber.Core;

namespace WhatsAppAudioTranscriber.Core.Tests;

public sealed class BatchTranscriptionCoordinatorTests
{
    [Fact]
    public async Task RunAsync_Continues_After_One_File_Fails_And_Preserves_Order()
    {
        var worker = new FakeFileWorker(path => path == "bad.ogg"
            ? throw new UserFacingException("arquivo inválido")
            : new TranscriptionResult($"Pessoa 1: {path}", TimeSpan.FromSeconds(1)));
        var status = new FakeBatchStatusSink();
        var sut = new BatchTranscriptionCoordinator(worker, status);

        var result = await sut.RunAsync(["a.ogg", "bad.ogg", "c.ogg"], CancellationToken.None);

        Assert.Collection(result.Items,
            item => Assert.Equal("a.ogg", item.FileName),
            item => Assert.Equal("arquivo inválido", item.Error),
            item => Assert.Equal("c.ogg", item.FileName));
        Assert.Equal(1, worker.MaxConcurrentCalls);
        Assert.Equal(["1/3:a.ogg", "2/3:bad.ogg", "3/3:c.ogg"], status.Events);
    }

    [Fact]
    public void Format_Produces_One_Document_With_File_Headers_And_Errors()
    {
        BatchItemResult[] items =
        [
            new("a.ogg", "Pessoa 1: Olá", null),
            new("b.ogg", null, "arquivo inválido")
        ];

        var text = BatchTranscriptFormatter.Format(items);

        Assert.Contains("=== a.ogg ===", text);
        Assert.Contains("Pessoa 1: Olá", text);
        Assert.Contains("=== b.ogg ===", text);
        Assert.Contains("Erro: arquivo inválido", text);
    }

    private sealed class FakeFileWorker(Func<string, TranscriptionResult> resultFactory) : IFileTranscriptionWorker
    {
        private int concurrentCalls;
        public int MaxConcurrentCalls { get; private set; }

        public async Task<TranscriptionResult> RunFileAsync(string sourcePath, CancellationToken ct)
        {
            MaxConcurrentCalls = Math.Max(MaxConcurrentCalls, Interlocked.Increment(ref concurrentCalls));
            try
            {
                await Task.Yield();
                return resultFactory(sourcePath);
            }
            finally
            {
                Interlocked.Decrement(ref concurrentCalls);
            }
        }
    }

    private sealed class FakeBatchStatusSink : IBatchStatusSink
    {
        public List<string> Events { get; } = [];

        public Task SetBatchItemAsync(int index, int total, string fileName, CancellationToken ct)
        {
            Events.Add($"{index}/{total}:{fileName}");
            return Task.CompletedTask;
        }
    }
}
