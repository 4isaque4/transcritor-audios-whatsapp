# Transcritor local de audios do WhatsApp

Aplicativo para Windows 11 que transcreve mensagens de voz do WhatsApp Desktop sem reproduzir o audio e sem enviar seu conteudo para a internet.

## Como usar

1. Abra o WhatsApp Desktop oficial.
2. Posicione o mouse sobre uma mensagem de voz comum.
3. Pressione `Ctrl+Alt+T`.
4. Aguarde a janela flutuante mostrar a transcricao.

O aplicativo usa temporariamente a opcao `Salvar como` do WhatsApp, converte o arquivo com FFmpeg e transcreve localmente com whisper.cpp. Os arquivos temporarios sao apagados ao final.

## Transcrever um arquivo salvo

1. Salve o audio em qualquer pasta.
2. Arraste o arquivo sobre o atalho **Transcrever audio** na Area de Trabalho.
3. Aguarde o texto aparecer na janela flutuante.

O atalho aceita arquivos `.ogg`, `.opus`, `.mp3`, `.m4a` e `.wav`. O arquivo original permanece intacto.

## Limites

- Nao funciona com audio expirado, indisponivel ou de visualizacao unica.
- O texto aparece em uma janela sobre o WhatsApp, nao dentro do balao original.
- A versao atual usa a compilacao oficial de CPU do whisper.cpp. A integracao esta preparada para uma compilacao Vulkan futura.
- Atualizacoes na interface do WhatsApp podem exigir ajuste na automacao de `Salvar como`.

## Privacidade

O aplicativo nao le o historico da conversa, nao envia mensagens e nao acessa contatos. Audio e texto permanecem no computador; nao ha telemetria.
