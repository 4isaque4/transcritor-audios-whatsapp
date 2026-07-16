# Drag-and-Drop Audio Transcription Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Criar um atalho de Área de Trabalho que transcreva localmente qualquer áudio suportado arrastado sobre ele e mostre o resultado na janela flutuante.

**Architecture:** O executável atual aceitará um caminho de arquivo como argumento. Nesse modo ele ignora o singleton, não registra hotkey ou bandeja e executa a normalização e o Whisper diretamente sobre uma cópia temporária, reutilizando a janela flutuante existente.

**Tech Stack:** .NET 10, WPF, FFmpeg, whisper.cpp, PowerShell/WScript shortcut.

## Global Constraints

- Aceitar `.ogg`, `.opus`, `.mp3`, `.m4a` e `.wav`.
- Preservar o arquivo original.
- Mostrar resultado na janela flutuante com Copiar e Fechar.
- Funcionar em paralelo com a instância da bandeja.
- Não enviar áudio ou texto para a internet.

---

### Task 1: Modo de transcrição por arquivo

**Files:**
- Create: `src/WhatsAppAudioTranscriber.Core/LocalAudioFile.cs`
- Modify: `src/WhatsAppAudioTranscriber.Core/TranscriptionCoordinator.cs`
- Modify: `src/WhatsAppAudioTranscriber.App/App.xaml.cs`
- Test: `tests/WhatsAppAudioTranscriber.Core.Tests/LocalAudioFileTests.cs`

**Interfaces:**
- Produces: `LocalAudioFile.Validate(string path) -> string`
- Produces: `TranscriptionCoordinator.RunFileAsync(string sourcePath, CancellationToken ct) -> Task<TranscriptionResult>`

- [ ] **Step 1: Escrever o teste essencial**

```csharp
[Theory]
[InlineData("audio.ogg")]
[InlineData("audio.opus")]
[InlineData("audio.mp3")]
[InlineData("audio.m4a")]
[InlineData("audio.wav")]
public void Validate_Accepts_Supported_Extensions(string name)
{
    var path = CreateNonEmptyFile(name);
    Assert.Equal(path, LocalAudioFile.Validate(path));
}
```

- [ ] **Step 2: Confirmar que o teste falha**

Run: `dotnet test tests/WhatsAppAudioTranscriber.Core.Tests/WhatsAppAudioTranscriber.Core.Tests.csproj`

Expected: falha porque `LocalAudioFile` ainda não existe.

- [ ] **Step 3: Implementar validação e fluxo direto**

```csharp
public static class LocalAudioFile
{
    private static readonly HashSet<string> Extensions =
        new(StringComparer.OrdinalIgnoreCase) { ".ogg", ".opus", ".mp3", ".m4a", ".wav" };

    public static string Validate(string path)
    {
        var fullPath = Path.GetFullPath(path);
        if (!File.Exists(fullPath) || new FileInfo(fullPath).Length == 0)
            throw new UserFacingException("O arquivo de audio nao foi encontrado ou esta vazio.");
        if (!Extensions.Contains(Path.GetExtension(fullPath)))
            throw new UserFacingException("Escolha um arquivo OGG, OPUS, MP3, M4A ou WAV.");
        return fullPath;
    }
}
```

Adicionar `RunFileAsync` para copiar o arquivo validado ao workspace temporário, normalizar, transcrever e limpar o workspace. No `App.OnStartup`, quando `e.Args.Length == 1`, iniciar esse fluxo sem mutex, hotkey ou bandeja e mostrar o resultado no `OverlayPresenter`.

- [ ] **Step 4: Executar os testes existentes**

Run: `dotnet test WhatsAppAudioTranscriber.slnx`

Expected: todos aprovados.

### Task 2: Atalho, instalação e prova real

**Files:**
- Modify: `scripts/install-local.ps1`
- Modify: `README.md`

**Interfaces:**
- Produces: `%USERPROFILE%\Desktop\Transcrever áudio.lnk`

- [ ] **Step 1: Criar o atalho de arrastar arquivo**

Adicionar ao instalador um `.lnk` na Área de Trabalho apontando para `WhatsAppAudioTranscriber.App.exe`, com descrição `Arraste um arquivo de audio para transcrever localmente`.

- [ ] **Step 2: Publicar e instalar**

Run:

```powershell
dotnet publish src\WhatsAppAudioTranscriber.App\WhatsAppAudioTranscriber.App.csproj -c Release -r win-x64 --self-contained true -o artifacts\publish-v1
.\scripts\verify-package.ps1 -PublishDir .\artifacts\publish-v1
.\scripts\install-local.ps1 -PublishDir .\artifacts\publish-v1
```

Expected: aplicativo e os dois atalhos instalados.

- [ ] **Step 3: Validar com áudio real**

Arrastar um `.ogg` para `Transcrever áudio.lnk` e confirmar que a janela flutuante exibe o texto, enquanto o arquivo original mantém tamanho e hash.

- [ ] **Step 4: Verificação final**

Run: `dotnet test WhatsAppAudioTranscriber.slnx && dotnet build WhatsAppAudioTranscriber.slnx -c Release`

Expected: zero falhas, zero erros e zero avisos.
