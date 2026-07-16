# Atalho para transcrever arquivos de áudio

Data: 16/07/2026

## Objetivo

Permitir que o usuário transcreva um arquivo de áudio sem depender do WhatsApp ou do Codex. O usuário arrasta o arquivo sobre um atalho chamado **Transcrever áudio** e recebe o texto na mesma janela flutuante do aplicativo atual.

## Experiência do usuário

1. O usuário salva o áudio em qualquer pasta.
2. Arrasta o arquivo sobre o atalho **Transcrever áudio** na Área de Trabalho.
3. A janela flutuante mostra o andamento da preparação e da transcrição.
4. Ao concluir, a janela mostra o texto e os botões **Copiar** e **Fechar**.

O arquivo original não é alterado nem apagado.

## Arquivos aceitos

- `.ogg`
- `.opus`
- `.mp3`
- `.m4a`
- `.wav`

O aplicativo rejeita outros formatos com uma mensagem simples na janela flutuante. Também informa quando o arquivo não existe ou está vazio.

## Arquitetura

O executável atual ganhará um modo de transcrição por arquivo. Quando iniciado com um caminho de áudio como argumento, ele não registra o atalho global nem cria o ícone da bandeja. Assim, esse processo pode funcionar em paralelo com a instância principal já aberta.

O modo por arquivo reutiliza:

- a validação das dependências locais;
- o espaço de trabalho temporário;
- a normalização com FFmpeg;
- a transcrição com whisper.cpp;
- a janela flutuante e o botão de copiar.

O fluxo do WhatsApp e o atalho `Ctrl+Alt+T` permanecem inalterados.

## Dados e privacidade

O arquivo recebido é copiado para uma pasta temporária antes do processamento. Apenas essa cópia e os arquivos intermediários são apagados ao final. O áudio original permanece no local escolhido pelo usuário. Nenhum conteúdo é enviado para a internet.

## Atalho do Windows

O instalador local criará `Transcrever áudio.lnk` na Área de Trabalho. O destino será o executável instalado, configurado para receber o arquivo arrastado como argumento. O atalho existente do menu Iniciar será preservado.

## Erros

A janela flutuante apresentará mensagens claras para:

- arquivo ausente;
- extensão não aceita;
- arquivo vazio;
- falha na preparação;
- falha na transcrição.

Nenhuma falha deve apagar ou modificar o arquivo original.

## Testes e validação

- Testes unitários para validação de caminho e extensão.
- Teste do fluxo por arquivo garantindo que o exportador do WhatsApp não seja usado.
- Teste de preservação do arquivo original.
- Testes do modo de inicialização com e sem argumento.
- Compilação Release sem erros ou avisos.
- Teste real arrastando um `.ogg` sobre o atalho instalado e verificando a janela flutuante.
