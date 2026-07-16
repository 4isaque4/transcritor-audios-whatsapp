# Batch Transcription and Speaker Diarization Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Permitir que o atalho aceite vários áudios, processe-os sequencialmente e mostre uma transcrição única com `Pessoa 1`, `Pessoa 2` e demais vozes detectadas localmente.

**Architecture:** O whisper.cpp passará a produzir segmentos com tempos; o sherpa-onnx produzirá intervalos de locutores; um alinhador puro combinará os dois resultados e formatará as falas. Um coordenador de lote reutilizará o fluxo unitário, continuará após falhas individuais e entregará um único documento à janela WPF existente.

**Tech Stack:** .NET 10, C# 14, WPF, FFmpeg, whisper.cpp JSON, `org.k2fsa.sherpa.onnx` 1.13.4, xUnit, PowerShell.

## Global Constraints

- Aceitar `.ogg`, `.opus`, `.mp3`, `.m4a` e `.wav`.
- Processar os arquivos na ordem recebida e um por vez.
- Mostrar todos os resultados em uma única janela flutuante.
- Rotular automaticamente `Pessoa 1`, `Pessoa 2` e assim por diante, reiniciando a numeração em cada arquivo.
- Aplicar separação de vozes também ao fluxo `Ctrl+Alt+T` do WhatsApp.
- Preservar o texto como `Pessoa 1` com aviso quando apenas a diarização falhar.
- Continuar o lote quando um arquivo falhar.
- Preservar e nunca apagar ou alterar os arquivos originais.
- Não exigir Python, conta, token, servidor ou internet depois da instalação.
- Manter somente testes essenciais e uma validação real proporcional ao risco.

---

## File Structure

- `src/WhatsAppAudioTranscriber.Core/SpeechSegments.cs`: tipos temporizados e contratos de diarização.
- `src/WhatsAppAudioTranscriber.Core/SpeakerTurnAligner.cs`: associação determinística entre texto e intervalos de voz.
- `src/WhatsAppAudioTranscriber.Core/DiarizedTranscriptFormatter.cs`: geração de blocos `Pessoa N`.
- `src/WhatsAppAudioTranscriber.Core/BatchTranscriptionCoordinator.cs`: execução sequencial e isolamento de falhas.
- `src/WhatsAppAudioTranscriber.Core/BatchTranscriptFormatter.cs`: documento único separado por nome de arquivo.
- `src/WhatsAppAudioTranscriber.Audio/WhisperJsonParser.cs`: leitura da saída JSON do whisper.cpp.
- `src/WhatsAppAudioTranscriber.Audio/SherpaSpeakerDiarizer.cs`: adaptador da API C# do sherpa-onnx.
- `src/WhatsAppAudioTranscriber.Audio/NativeDependencyLocator.cs`: caminhos dos dois modelos de diarização.
- `src/WhatsAppAudioTranscriber.App/App.xaml.cs`: seleção do modo e retenção de todos os argumentos.
- `src/WhatsAppAudioTranscriber.App/OverlayPresenter.cs`: contexto do item atual e resultado composto.
- `src/WhatsAppAudioTranscriber.App/OverlayWindow.xaml`: área rolável maior e textos em português.
- `scripts/fetch-diarization-models.ps1`: obtenção reproduzível dos modelos para montagem do pacote.
- `scripts/verify-package.ps1`: verificação das novas dependências no pacote.

---

### Task 1: Produce timestamped Whisper segments

**Files:**
- Create: `src/WhatsAppAudioTranscriber.Core/SpeechSegments.cs`
- Create: `src/WhatsAppAudioTranscriber.Audio/WhisperJsonParser.cs`
- Modify: `src/WhatsAppAudioTranscriber.Core/Contracts.cs`
- Modify: `src/WhatsAppAudioTranscriber.Audio/WhisperCppTranscriber.cs`
- Modify: `tests/WhatsAppAudioTranscriber.Audio.Tests/WhisperCppTranscriberTests.cs`
- Create: `tests/WhatsAppAudioTranscriber.Audio.Tests/WhisperJsonParserTests.cs`

**Interfaces:**
- Produces: `TimedTextSegment(TimeSpan Start, TimeSpan End, string Text)`.
- Produces: `ISpeechTranscriber.TranscribeAsync(string wavPath, CancellationToken ct) -> Task<IReadOnlyList<TimedTextSegment>>`.
- Produces: `WhisperJsonParser.Parse(string json) -> IReadOnlyList<TimedTextSegment>`.

- [ ] **Step 1: Write parser tests that define the timestamp contract**

```csharp
[Fact]
public void Parse_Reads_Offsets_In_Milliseconds_And_Trims_Text()
{
    const string json = """
    {"transcription":[
      {"offsets":{"from":250,"to":1750},"text":" Olá "},
      {"offsets":{"from":1750,"to":3000},"text":" tudo bem? "}
    ]}
    """;

    var result = WhisperJsonParser.Parse(json);

    Assert.Equal(
        [
            new TimedTextSegment(TimeSpan.FromMilliseconds(250), TimeSpan.FromMilliseconds(1750), "Olá"),
            new TimedTextSegment(TimeSpan.FromMilliseconds(1750), TimeSpan.FromMilliseconds(3000), "tudo bem?")
        ],
        result);
}

[Fact]
public void Parse_Ignores_Empty_Segments()
{
    const string json = """{"transcription":[{"offsets":{"from":0,"to":100},"text":"   "}]}""";
    Assert.Empty(WhisperJsonParser.Parse(json));
}
```

- [ ] **Step 2: Run the parser tests and verify the expected failure**

Run: `dotnet test tests/WhatsAppAudioTranscriber.Audio.Tests/WhatsAppAudioTranscriber.Audio.Tests.csproj --filter WhisperJsonParserTests`

Expected: FAIL because `WhisperJsonParser` and `TimedTextSegment` do not exist.

- [ ] **Step 3: Add the timestamped type, contract, and JSON parser**

```csharp
public sealed record TimedTextSegment(TimeSpan Start, TimeSpan End, string Text);

public interface ISpeechTranscriber
{
    Task<IReadOnlyList<TimedTextSegment>> TranscribeAsync(string wavPath, CancellationToken ct);
}
```

```csharp
using System.Text.Json;
using WhatsAppAudioTranscriber.Core;

namespace WhatsAppAudioTranscriber.Audio;

public static class WhisperJsonParser
{
    public static IReadOnlyList<TimedTextSegment> Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        var result = new List<TimedTextSegment>();
        foreach (var item in document.RootElement.GetProperty("transcription").EnumerateArray())
        {
            var text = item.GetProperty("text").GetString()?.Trim();
            if (string.IsNullOrWhiteSpace(text)) continue;
            var offsets = item.GetProperty("offsets");
            result.Add(new TimedTextSegment(
                TimeSpan.FromMilliseconds(offsets.GetProperty("from").GetInt64()),
                TimeSpan.FromMilliseconds(offsets.GetProperty("to").GetInt64()),
                text));
        }
        return result;
    }
}
```

- [ ] **Step 4: Change whisper.cpp invocation from text output to JSON output**

Replace `-otxt` and `.txt` handling with `-oj` and `.json`. Remove `-nt`, parse the file with `WhisperJsonParser.Parse`, delete the JSON in `finally`, and treat an empty segment collection as a failed attempt.

```csharp
var outputFile = outputPrefix + ".json";
var arguments = new List<string>
{
    "-m", paths.Model,
    "-f", wavPath,
    "-l", "pt",
    "-oj",
    "-of", outputPrefix,
    "-np"
};
```

Update the scripted test runner to write this complete JSON payload:

```csharp
var json = $$"""{"transcription":[{"offsets":{"from":0,"to":1000},"text":{{JsonSerializer.Serialize(transcript)}}}]}""";
await File.WriteAllTextAsync(spec.Arguments[outputIndex] + ".json", json, ct);
```

- [ ] **Step 5: Run Audio tests**

Run: `dotnet test tests/WhatsAppAudioTranscriber.Audio.Tests/WhatsAppAudioTranscriber.Audio.Tests.csproj`

Expected: PASS, including the existing CPU fallback and Portuguese integration fixture.

- [ ] **Step 6: Commit the timestamped transcription slice**

```powershell
git add src/WhatsAppAudioTranscriber.Core/SpeechSegments.cs src/WhatsAppAudioTranscriber.Core/Contracts.cs src/WhatsAppAudioTranscriber.Audio/WhisperJsonParser.cs src/WhatsAppAudioTranscriber.Audio/WhisperCppTranscriber.cs tests/WhatsAppAudioTranscriber.Audio.Tests
git commit -m "feat: return timestamped whisper segments"
```

---

### Task 2: Align transcript segments with detected speakers

**Files:**
- Modify: `src/WhatsAppAudioTranscriber.Core/SpeechSegments.cs`
- Create: `src/WhatsAppAudioTranscriber.Core/SpeakerTurnAligner.cs`
- Create: `src/WhatsAppAudioTranscriber.Core/DiarizedTranscriptFormatter.cs`
- Create: `tests/WhatsAppAudioTranscriber.Core.Tests/SpeakerTurnAlignerTests.cs`

**Interfaces:**
- Consumes: `TimedTextSegment` from Task 1.
- Produces: `SpeakerInterval(TimeSpan Start, TimeSpan End, int Speaker)`.
- Produces: `SpeakerTurn(string Label, string Text)`.
- Produces: `ISpeakerDiarizer.DiarizeAsync(string wavPath, CancellationToken ct)`.
- Produces: `SpeakerTurnAligner.Align(...) -> IReadOnlyList<SpeakerTurn>`.
- Produces: `DiarizedTranscriptFormatter.Format(...) -> string`.

- [ ] **Step 1: Write alignment tests for overlap, numbering, merging, and fallback**

```csharp
[Fact]
public void Align_Uses_Greatest_Overlap_And_Merges_Consecutive_Turns()
{
    TimedTextSegment[] text =
    [
        new(TimeSpan.Zero, TimeSpan.FromSeconds(2), "Bom dia."),
        new(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4), "Vamos começar."),
        new(TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(6), "Pode sim.")
    ];
    SpeakerInterval[] speakers =
    [
        new(TimeSpan.Zero, TimeSpan.FromSeconds(4), 7),
        new(TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(6), 3)
    ];

    var turns = SpeakerTurnAligner.Align(text, speakers);

    Assert.Equal(
        [new SpeakerTurn("Pessoa 1", "Bom dia. Vamos começar."), new SpeakerTurn("Pessoa 2", "Pode sim.")],
        turns);
}

[Fact]
public void Align_Without_Speaker_Intervals_Returns_One_Person()
{
    var turns = SpeakerTurnAligner.Align(
        [new TimedTextSegment(TimeSpan.Zero, TimeSpan.FromSeconds(1), "Teste")],
        []);
    Assert.Equal([new SpeakerTurn("Pessoa 1", "Teste")], turns);
}
```

- [ ] **Step 2: Run Core alignment tests and verify failure**

Run: `dotnet test tests/WhatsAppAudioTranscriber.Core.Tests/WhatsAppAudioTranscriber.Core.Tests.csproj --filter SpeakerTurnAlignerTests`

Expected: FAIL because the speaker types and aligner do not exist.

- [ ] **Step 3: Add speaker contracts and deterministic alignment**

```csharp
public sealed record SpeakerInterval(TimeSpan Start, TimeSpan End, int Speaker);
public sealed record SpeakerTurn(string Label, string Text);

public interface ISpeakerDiarizer
{
    Task<IReadOnlyList<SpeakerInterval>> DiarizeAsync(string wavPath, CancellationToken ct);
}
```

Implement `SpeakerTurnAligner.Align` with these exact rules:

1. Ignore empty text segments.
2. Choose the speaker interval with the largest positive overlap.
3. If there is no positive overlap, choose the interval whose midpoint is closest to the text segment midpoint.
4. If there are no intervals, use internal speaker `0` for every segment.
5. Map internal speaker IDs to `Pessoa N` in first-appearance order.
6. Concatenate consecutive text segments assigned to the same label with one space.

Use the following helpers:

```csharp
private static double Overlap(TimedTextSegment text, SpeakerInterval speaker)
    => Math.Max(0, (new[] { text.End, speaker.End }.Min() - new[] { text.Start, speaker.Start }.Max()).TotalMilliseconds);

private static double MidpointDistance(TimedTextSegment text, SpeakerInterval speaker)
{
    var textMid = text.Start + TimeSpan.FromTicks((text.End - text.Start).Ticks / 2);
    var speakerMid = speaker.Start + TimeSpan.FromTicks((speaker.End - speaker.Start).Ticks / 2);
    return Math.Abs((textMid - speakerMid).TotalMilliseconds);
}
```

- [ ] **Step 4: Add the final `Pessoa N` formatter**

```csharp
public static string Format(IReadOnlyList<SpeakerTurn> turns)
    => string.Join(Environment.NewLine, turns.Select(turn => $"{turn.Label}: {turn.Text}"));
```

- [ ] **Step 5: Run Core tests**

Run: `dotnet test tests/WhatsAppAudioTranscriber.Core.Tests/WhatsAppAudioTranscriber.Core.Tests.csproj`

Expected: PASS for overlap, nearest-speaker fallback, first-appearance numbering, merge, and empty diarization fallback.

- [ ] **Step 6: Commit the alignment slice**

```powershell
git add src/WhatsAppAudioTranscriber.Core tests/WhatsAppAudioTranscriber.Core.Tests/SpeakerTurnAlignerTests.cs
git commit -m "feat: align transcript text with speaker turns"
```

---

### Task 3: Integrate sherpa-onnx locally

**Files:**
- Modify: `src/WhatsAppAudioTranscriber.Audio/WhatsAppAudioTranscriber.Audio.csproj`
- Modify: `src/WhatsAppAudioTranscriber.Audio/NativeDependencyLocator.cs`
- Create: `src/WhatsAppAudioTranscriber.Audio/SherpaSpeakerDiarizer.cs`
- Create: `tests/WhatsAppAudioTranscriber.Audio.Tests/NativeDependencyLocatorTests.cs`
- Create: `tests/WhatsAppAudioTranscriber.Audio.Tests/SherpaSpeakerDiarizerTests.cs`

**Interfaces:**
- Consumes: `ISpeakerDiarizer` and `SpeakerInterval` from Task 2.
- Produces: `DiarizationPaths(string SegmentationModel, string EmbeddingModel)`.
- Produces: `SherpaSpeakerDiarizer(DiarizationPaths paths, float clusteringThreshold = 0.5F)`.

- [ ] **Step 1: Write dependency-path tests**

```csharp
[Fact]
public void FromAppDirectory_Resolves_Both_Diarization_Models()
{
    var paths = NativeDependencyPaths.FromAppDirectory("C:/app");
    Assert.EndsWith("vendor/diarization/segmentation/model.onnx", paths.DiarizationSegmentation.Replace('\\', '/'));
    Assert.EndsWith("vendor/diarization/embedding/3dspeaker_speech_eres2net_base_sv_zh-cn_3dspeaker_16k.onnx", paths.DiarizationEmbedding.Replace('\\', '/'));
}
```

- [ ] **Step 2: Run the dependency test and verify failure**

Run: `dotnet test tests/WhatsAppAudioTranscriber.Audio.Tests/WhatsAppAudioTranscriber.Audio.Tests.csproj --filter NativeDependencyLocatorTests`

Expected: FAIL because the diarization path properties do not exist.

- [ ] **Step 3: Add the sherpa package and dependency paths**

Add to `WhatsAppAudioTranscriber.Audio.csproj`:

```xml
<ItemGroup>
  <PackageReference Include="org.k2fsa.sherpa.onnx" Version="1.13.4" />
</ItemGroup>
```

Extend `NativeDependencyPaths` with `DiarizationSegmentation` and `DiarizationEmbedding`, resolve the exact paths from Step 1, and include both in `Validate()`.

- [ ] **Step 4: Implement the C# sherpa adapter**

Configure the official API as follows:

```csharp
var config = new OfflineSpeakerDiarizationConfig();
config.Segmentation.Pyannote.Model = paths.SegmentationModel;
config.Embedding.Model = paths.EmbeddingModel;
config.Clustering.Threshold = clusteringThreshold;
```

`DiarizeAsync` must create `WaveReader(wavPath)`, verify `reader.SampleRate == diarizer.SampleRate`, run `ProcessWithCallback`, return `SpeakerInterval` values from `Start`, `End`, and `Speaker`, and return a nonzero callback result when `ct.IsCancellationRequested`. Execute the synchronous native call inside `Task.Run` so the WPF dispatcher remains responsive. Dispose the native diarizer when the application exits.

- [ ] **Step 5: Add a thin adapter test around a real normalized fixture**

Mark it with `[Trait("Category", "Integration")]`. When both model files exist, call `DiarizeAsync` for `tests/fixtures/synthetic-speech-pt-16k.wav` and assert that every returned interval has `End > Start` and `Speaker >= 0`. When models are absent, return from the test before constructing the adapter; package verification in Task 6 remains the mandatory model-presence gate.

- [ ] **Step 6: Run Audio tests**

Run: `dotnet test tests/WhatsAppAudioTranscriber.Audio.Tests/WhatsAppAudioTranscriber.Audio.Tests.csproj`

Expected: PASS; the integration test runs when local models are available.

- [ ] **Step 7: Commit the sherpa adapter**

```powershell
git add src/WhatsAppAudioTranscriber.Audio tests/WhatsAppAudioTranscriber.Audio.Tests
git commit -m "feat: add local sherpa speaker diarization"
```

---

### Task 4: Compose single-file diarization and resilient batch processing

**Files:**
- Modify: `src/WhatsAppAudioTranscriber.Core/Contracts.cs`
- Modify: `src/WhatsAppAudioTranscriber.Core/TranscriptionCoordinator.cs`
- Create: `src/WhatsAppAudioTranscriber.Core/BatchTranscriptionCoordinator.cs`
- Create: `src/WhatsAppAudioTranscriber.Core/BatchTranscriptFormatter.cs`
- Modify: `tests/WhatsAppAudioTranscriber.Core.Tests/TranscriptionCoordinatorTests.cs`
- Create: `tests/WhatsAppAudioTranscriber.Core.Tests/BatchTranscriptionCoordinatorTests.cs`

**Interfaces:**
- Consumes: timestamped transcription and speaker diarization from Tasks 1-3.
- Produces: `BatchItemResult(string FileName, string? Text, string? Error)`.
- Produces: `BatchTranscriptionResult(IReadOnlyList<BatchItemResult> Items, TimeSpan Elapsed)`.
- Produces: `IBatchStatusSink.SetBatchItemAsync(int index, int total, string fileName, CancellationToken ct)`.
- Produces: `BatchTranscriptionCoordinator.RunAsync(IReadOnlyList<string> paths, CancellationToken ct)`.

- [ ] **Step 1: Rewrite coordinator tests for diarized output**

```csharp
[Fact]
public async Task RunAsync_Transcribes_Diarizes_Formats_And_Cleans_Workspace()
{
    var workspace = new FakeWorkspace();
    var sut = new TranscriptionCoordinator(
        new FakeExporter(), new FakeWorkspaceFactory(workspace), new FakeNormalizer(),
        new FakeTranscriber([new(TimeSpan.Zero, TimeSpan.FromSeconds(1), "Olá")]),
        new FakeDiarizer([new(TimeSpan.Zero, TimeSpan.FromSeconds(1), 4)]),
        new FakeStatusSink());

    var result = await sut.RunAsync(CancellationToken.None);

    Assert.Equal("Pessoa 1: Olá", result.Text);
    Assert.True(workspace.Disposed);
}
```

Add a second test where `FakeDiarizer` throws and assert the returned text is `Pessoa 1: Olá` plus a user-facing warning indicating that voices were not separated.

- [ ] **Step 2: Write batch continuation and order tests**

```csharp
[Fact]
public async Task RunAsync_Continues_After_One_File_Fails_And_Preserves_Order()
{
    var worker = new FakeFileWorker(path => path == "bad.ogg"
        ? throw new UserFacingException("arquivo inválido")
        : new TranscriptionResult($"Pessoa 1: {path}", TimeSpan.FromSeconds(1)));
    var sut = new BatchTranscriptionCoordinator(worker, new FakeBatchStatusSink());

    var result = await sut.RunAsync(["a.ogg", "bad.ogg", "c.ogg"], CancellationToken.None);

    Assert.Collection(result.Items,
        item => Assert.Equal("a.ogg", item.FileName),
        item => Assert.Equal("arquivo inválido", item.Error),
        item => Assert.Equal("c.ogg", item.FileName));
    Assert.Equal(1, worker.MaxConcurrentCalls);
}
```

- [ ] **Step 3: Run Core tests and verify failures**

Run: `dotnet test tests/WhatsAppAudioTranscriber.Core.Tests/WhatsAppAudioTranscriber.Core.Tests.csproj`

Expected: FAIL due to the changed transcriber contract and absent batch types.

- [ ] **Step 4: Add diarization to the single-file pipeline**

After normalization, report the new `TranscriptionStage.Diarizing`, run the Whisper transcriber and speaker diarizer on the same WAV, align the results, and format them. Catch only diarization failures so a valid Whisper transcript is preserved. Do not catch `OperationCanceledException`.

Use this warning format:

```text
Aviso: não foi possível separar as vozes com segurança.

Pessoa 1: <texto reconhecido>
```

- [ ] **Step 5: Implement the sequential batch coordinator and formatter**

For each path, call `SetBatchItemAsync(index + 1, paths.Count, Path.GetFileName(path), ct)`, await the unit worker before starting the next item, catch `UserFacingException` and ordinary exceptions into that item, and allow cancellation to escape immediately.

Format the combined document exactly as:

```csharp
public static string Format(IReadOnlyList<BatchItemResult> items)
    => string.Join(
        Environment.NewLine + Environment.NewLine,
        items.Select(item => $"=== {item.FileName} ==={Environment.NewLine}{Environment.NewLine}" +
            (item.Error is null ? item.Text : $"Erro: {item.Error}")));
```

- [ ] **Step 6: Run Core tests**

Run: `dotnet test tests/WhatsAppAudioTranscriber.Core.Tests/WhatsAppAudioTranscriber.Core.Tests.csproj`

Expected: PASS for unit transcription, diarization fallback, ordered batch, isolated error, and sequential execution.

- [ ] **Step 7: Commit the orchestration slice**

```powershell
git add src/WhatsAppAudioTranscriber.Core tests/WhatsAppAudioTranscriber.Core.Tests
git commit -m "feat: process audio batches sequentially"
```

---

### Task 5: Connect all input files to one WPF overlay

**Files:**
- Modify: `src/WhatsAppAudioTranscriber.App/App.xaml.cs`
- Modify: `src/WhatsAppAudioTranscriber.App/OverlayPresenter.cs`
- Modify: `src/WhatsAppAudioTranscriber.App/OverlayWindow.xaml`
- Modify: `src/WhatsAppAudioTranscriber.App/OverlayWindow.xaml.cs`
- Modify: `tests/WhatsAppAudioTranscriber.App.Tests/OverlayPresenterTests.cs`
- Create: `tests/WhatsAppAudioTranscriber.App.Tests/AudioInputArgumentsTests.cs`
- Create: `src/WhatsAppAudioTranscriber.App/AudioInputArguments.cs`

**Interfaces:**
- Consumes: `BatchTranscriptionCoordinator` and `IBatchStatusSink` from Task 4.
- Produces: `AudioInputArguments.Collect(IEnumerable<string> args) -> IReadOnlyList<string>`.
- Produces: `OverlayPresenter.SetBatchItemAsync(...)`.

- [ ] **Step 1: Write argument and batch-progress presenter tests**

```csharp
[Fact]
public void Collect_Preserves_All_Nonempty_Arguments_In_Order()
{
    Assert.Equal(["a.ogg", "b.mp3", "c.wav"], AudioInputArguments.Collect(["a.ogg", " ", "b.mp3", "c.wav"]));
}

[Fact]
public async Task ReportAsync_Prefixes_Stage_With_Current_Batch_Item()
{
    var view = new FakeView();
    var presenter = new OverlayPresenter(view, new FakeClipboard());
    await presenter.SetBatchItemAsync(2, 5, "reuniao.ogg", CancellationToken.None);
    await presenter.ReportAsync(TranscriptionStage.Diarizing, null, CancellationToken.None);
    Assert.Equal("Áudio 2 de 5 — reuniao.ogg — Separando as vozes...", view.Status);
}
```

- [ ] **Step 2: Run App tests and verify failure**

Run: `dotnet test tests/WhatsAppAudioTranscriber.App.Tests/WhatsAppAudioTranscriber.App.Tests.csproj`

Expected: FAIL because the argument collector, `Diarizing` stage, and batch status method do not exist.

- [ ] **Step 3: Retain all startup paths and wire batch retry**

Replace `private string? directFilePath` with `private IReadOnlyList<string> directFilePaths = []`. In `OnStartup`, assign `AudioInputArguments.Collect(e.Args)`. Use resident mode only when the collection is empty. In direct mode, call `TriggerFilesAsync(directFilePaths)` and make **Transcrever novamente** reuse the same immutable list.

Construct one `SherpaSpeakerDiarizer`, pass it to `TranscriptionCoordinator`, wrap that coordinator in `BatchTranscriptionCoordinator`, and dispose the diarizer from `OnExit`.

- [ ] **Step 4: Display batch progress and one combined result**

Add `Diarizing => "Separando as vozes..."` to the presenter. Store optional batch index, total, and file name; when present, prefix every stage status with `Áudio {index} de {total} — {fileName} — `. At completion call:

```csharp
var result = await batchCoordinator.RunAsync(paths, currentRun.Token);
await presenter.ShowResultAsync(BatchTranscriptFormatter.Format(result.Items), result.Elapsed);
```

The copy operation continues copying `currentText`, which is now the entire combined document.

- [ ] **Step 5: Keep the overlay single and usable for long results**

In XAML set `Width="560"`, `MaxHeight="720"`, `TranscriptText MaxHeight="500"`, keep `VerticalScrollBarVisibility="Auto"`, and change the title to `Transcrição dos áudios`. Do not create another `Window` or one overlay per file.

On direct-mode close, cancel `currentRun` before `Shutdown`; on resident-mode close, preserve the current hide behavior.

- [ ] **Step 6: Run App and full unit tests**

Run: `dotnet test WhatsAppAudioTranscriber.slnx`

Expected: PASS with all existing tests plus argument collection and batch progress tests.

- [ ] **Step 7: Commit the WPF batch experience**

```powershell
git add src/WhatsAppAudioTranscriber.App tests/WhatsAppAudioTranscriber.App.Tests
git commit -m "feat: show multi-file transcription in one window"
```

---

### Task 6: Package models, install, validate, and publish

**Files:**
- Create: `scripts/fetch-diarization-models.ps1`
- Modify: `src/WhatsAppAudioTranscriber.App/WhatsAppAudioTranscriber.App.csproj`
- Modify: `scripts/verify-package.ps1`
- Modify: `scripts/install-local.ps1`
- Modify: `.gitignore`
- Modify: `README.md`
- Modify: `THIRD-PARTY-NOTICES.md`
- Create: `vendor/diarization/NOTICE.txt`

**Interfaces:**
- Produces: `vendor/diarization/segmentation/model.onnx`.
- Produces: `vendor/diarization/embedding/3dspeaker_speech_eres2net_base_sv_zh-cn_3dspeaker_16k.onnx`.
- Produces: a self-contained `win-x64` package containing both models and sherpa native runtime.

- [ ] **Step 1: Add a reproducible model-fetch script**

The script must create the two target directories, skip files already present and nonempty, and download from these official release assets:

```powershell
$segmentationUrl = 'https://github.com/k2-fsa/sherpa-onnx/releases/download/speaker-segmentation-models/sherpa-onnx-pyannote-segmentation-3-0.tar.bz2'
$embeddingUrl = 'https://github.com/k2-fsa/sherpa-onnx/releases/download/speaker-recongition-models/3dspeaker_speech_eres2net_base_sv_zh-cn_3dspeaker_16k.onnx'
```

Download the segmentation archive under `scratch/diarization-download`, extract it with Windows `tar -xf`, copy its `model.onnx` to the required segmentation path, download the embedding model directly, and remove only the scratch download directory after both final files are confirmed nonempty.

- [ ] **Step 2: Fetch the models and record provenance**

Run: `powershell -ExecutionPolicy Bypass -File scripts/fetch-diarization-models.ps1`

Expected: both ONNX files exist. Record their URLs, byte sizes, and SHA-256 hashes in `vendor/diarization/NOTICE.txt`. Add `vendor/diarization/**/*.onnx` to `.gitignore`; the public repository stores the fetch script and notice, not the model binaries.

- [ ] **Step 3: Include local runtime assets in publish output**

Add linked content to the App project:

```xml
<ItemGroup>
  <Content Include="..\..\vendor\**\*" Link="vendor\%(RecursiveDir)%(Filename)%(Extension)" CopyToOutputDirectory="PreserveNewest" CopyToPublishDirectory="PreserveNewest" />
  <Content Include="..\..\THIRD-PARTY-NOTICES.md" Link="THIRD-PARTY-NOTICES.md" CopyToOutputDirectory="PreserveNewest" CopyToPublishDirectory="PreserveNewest" />
</ItemGroup>
```

Update `verify-package.ps1` to require both ONNX paths plus the sherpa native DLL brought by NuGet. Keep the privacy scan that rejects audio and transcript artifacts.

- [ ] **Step 4: Update Portuguese usage and dependency notices**

Document selecting and dragging several files together, one combined window, `Pessoa N`, sequential processing, and the fact that separation is an estimate. Add sherpa-onnx 1.13.4 and the two official model sources to `THIRD-PARTY-NOTICES.md`. Update the desktop shortcut description to `Arraste um ou mais arquivos de áudio para transcrever e separar as vozes localmente`.

- [ ] **Step 5: Run clean verification before publishing**

Run:

```powershell
dotnet test WhatsAppAudioTranscriber.slnx
dotnet build WhatsAppAudioTranscriber.slnx -c Release
dotnet publish src/WhatsAppAudioTranscriber.App/WhatsAppAudioTranscriber.App.csproj -c Release -r win-x64 --self-contained true -o artifacts/publish-batch
powershell -ExecutionPolicy Bypass -File scripts/verify-package.ps1 -PublishDir artifacts/publish-batch
```

Expected: every test passes, build has zero warnings and errors, and package verification reports success.

- [ ] **Step 6: Install and perform real acceptance checks**

Before testing, calculate hashes for every source audio. Install with:

```powershell
powershell -ExecutionPolicy Bypass -File scripts/install-local.ps1 -PublishDir artifacts/publish-batch
```

Perform these checks against the installed **Transcrever áudio** shortcut:

1. One single-speaker file produces `Pessoa 1`.
2. One two-speaker file produces at least `Pessoa 1` and `Pessoa 2` at audible turn changes.
3. Three selected files produce one window with three filename headers in input order.
4. A batch with one invalid item continues to the next valid item and shows `Erro:` only in the failed block.
5. `Ctrl+Alt+T` still captures one WhatsApp voice message and produces speaker labels.
6. Source hashes after all checks equal their hashes from before the checks.

- [ ] **Step 7: Inspect the final diff and commit release changes**

```powershell
git diff --check
git status --short
git add scripts src/WhatsAppAudioTranscriber.App/WhatsAppAudioTranscriber.App.csproj .gitignore README.md THIRD-PARTY-NOTICES.md vendor/diarization/NOTICE.txt
git commit -m "chore: package local diarization models"
```

- [ ] **Step 8: Push the verified update to the public repository**

Run: `git push origin main`

Expected: local `main` and `origin/main` point to the same final commit and the working tree is clean.
