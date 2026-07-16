# Transcritor local de áudios do WhatsApp

Aplicativo para Windows 11 que transcreve mensagens de voz do WhatsApp Desktop sem reproduzir o áudio e sem enviar seu conteúdo para a internet.

## Como usar no WhatsApp

1. Abra o WhatsApp Desktop oficial.
2. Posicione o mouse sobre uma mensagem de voz comum.
3. Pressione `Ctrl+Alt+T`.
4. Aguarde a janela flutuante mostrar a transcrição.

O aplicativo usa temporariamente a opção **Salvar como** do WhatsApp, converte o arquivo com FFmpeg e transcreve localmente com whisper.cpp. Os arquivos temporários são apagados ao final.

## Transcrever um arquivo salvo

1. Salve o áudio em qualquer pasta.
2. Arraste o arquivo sobre o atalho **Transcrever áudio** na Área de Trabalho.
3. Aguarde o texto aparecer na janela flutuante.

O atalho aceita arquivos `.ogg`, `.opus`, `.mp3`, `.m4a` e `.wav`. O arquivo original permanece intacto.

## Desenvolvimento

Requisitos:

- Windows 11;
- .NET SDK 10;
- Git LFS para obter o binário do FFmpeg;
- modelo `ggml-large-v3-turbo-q5_0.bin` em `vendor/models/` para executar a transcrição.

Comandos principais:

```powershell
git lfs pull
dotnet test WhatsAppAudioTranscriber.slnx
dotnet build WhatsAppAudioTranscriber.slnx -c Release
```

O modelo do Whisper não é armazenado no GitHub por causa do tamanho.

## Limites

- Não funciona com áudio expirado, indisponível ou de visualização única.
- O texto aparece em uma janela sobre o WhatsApp, não dentro do balão original.
- A versão atual usa a compilação oficial de CPU do whisper.cpp.
- Atualizações na interface do WhatsApp podem exigir ajuste na automação de **Salvar como**.

## Privacidade

O aplicativo não lê o histórico da conversa, não envia mensagens e não acessa contatos. Áudio e texto permanecem no computador; não há telemetria.
