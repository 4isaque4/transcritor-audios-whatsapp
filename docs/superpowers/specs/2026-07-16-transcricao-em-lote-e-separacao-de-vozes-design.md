# Transcrição em lote com separação de vozes

Data: 16/07/2026

## Objetivo

Permitir que o usuário arraste vários arquivos de áudio ao mesmo tempo para o atalho **Transcrever áudio** e receba todas as transcrições em uma única janela. Cada trecho deve ser identificado automaticamente como `Pessoa 1`, `Pessoa 2` e assim por diante, sem cadastrar nomes e sem enviar o áudio para serviços externos.

## Experiência do usuário

1. O usuário seleciona um ou mais arquivos e os arrasta juntos sobre **Transcrever áudio**.
2. Uma única janela flutuante aparece e informa o progresso, por exemplo `Áudio 2 de 5 — Separando as vozes`.
3. Os arquivos são processados na ordem em que foram recebidos, um por vez.
4. Ao final, a mesma janela apresenta um bloco por arquivo:

   ```text
   === reuniao.ogg ===

   Pessoa 1: Bom dia. Podemos começar?
   Pessoa 2: Sim, pode continuar.
   ```

5. O botão **Copiar** copia o resultado completo, incluindo nomes dos arquivos e identificadores das pessoas.
6. **Transcrever novamente** repete o lote original; **Fechar** encerra a janela.

Ao receber somente um arquivo, o aplicativo mantém o mesmo fluxo e formato. A numeração das pessoas recomeça em `Pessoa 1` em cada arquivo. Um áudio com uma única voz aparece como `Pessoa 1`.

## Escopo

O lote aceita os formatos já suportados: `.ogg`, `.opus`, `.mp3`, `.m4a` e `.wav`. A separação de vozes será aplicada tanto aos arquivos arrastados quanto ao áudio capturado pelo atalho atual do WhatsApp (`Ctrl+Alt+T`).

Não fazem parte desta versão:

- descobrir o nome real de quem fala;
- manter a identidade de uma pessoa entre arquivos diferentes;
- editar manualmente os rótulos;
- processar arquivos em paralelo;
- separar vozes sobrepostas em faixas de áudio independentes.

## Arquitetura

### Entrada e coordenação do lote

O modo de arquivo deixa de considerar apenas o primeiro argumento do executável e passa a validar todos os caminhos recebidos. Um coordenador de lote mantém a ordem de entrada, processa um arquivo por vez e registra para cada item o nome, o resultado ou a mensagem de erro.

O processamento sequencial limita o consumo de memória e CPU, especialmente porque a transcrição e a diarização usam modelos locais. A instância iniciada pelo atalho continua independente da instância residente do WhatsApp.

### Transcrição com tempos

O adaptador do whisper.cpp deixa de retornar apenas texto corrido e passa a produzir segmentos com início, fim e texto. A saída estruturada do whisper.cpp será lida por um componente próprio, sem depender do texto mostrado no console.

O fluxo de transcrição simples continuará consumindo esses segmentos, apenas formatando-os no final. Assim, o reconhecimento de fala continua centralizado no Whisper já usado pelo aplicativo.

### Diarização local

Um novo adaptador usa a API C# do sherpa-onnx e modelos locais de segmentação e de representação de locutor. O agrupamento estima automaticamente quantas vozes existem; não exige que o usuário informe previamente a quantidade.

O resultado da diarização é uma lista de intervalos temporais com identificadores internos de voz. Esses identificadores são convertidos, pela primeira aparição em cada arquivo, para `Pessoa 1`, `Pessoa 2` e assim por diante.

Os modelos e bibliotecas nativas necessários serão incluídos no pacote instalado. Depois da instalação, o processamento não exige conta, token, conexão com a internet, Python ou servidor externo. As licenças e origens dos novos componentes serão registradas em `THIRD-PARTY-NOTICES.md`.

Referências técnicas oficiais:

- [Diarização no sherpa-onnx](https://k2-fsa.github.io/sherpa/onnx/speaker-diarization/index.html)
- [Exemplo oficial da API C#](https://k2-fsa.github.io/sherpa/onnx/speaker-diarization/csharp.html)

### Alinhamento entre fala e pessoa

Um componente independente combina os segmentos temporizados do Whisper com os intervalos do sherpa-onnx. Cada segmento de texto é associado à voz com maior sobreposição temporal. Segmentos consecutivos da mesma pessoa são reunidos em um único parágrafo para evitar a repetição excessiva dos rótulos.

Quando um trecho não tiver interseção suficiente com nenhum intervalo detectado, ele será associado à pessoa temporalmente mais próxima. Se nenhuma voz utilizável for encontrada no arquivo inteiro, a transcrição será preservada sob `Pessoa 1` e a janela indicará que não foi possível distinguir as vozes com segurança.

### Apresentação

A janela flutuante atual continua sendo a única interface. Ela passa a aceitar um resultado composto e a exibir:

- progresso geral e o nome do arquivo atual;
- todos os blocos concluídos na ordem de entrada;
- uma mensagem localizada dentro do bloco de qualquer arquivo que falhar;
- um único conjunto de botões para copiar, repetir o lote e fechar.

O texto será rolável, permitindo lotes e transcrições maiores sem criar outras janelas.

## Fluxo de dados

Para cada arquivo:

1. validar o caminho, a extensão e o tamanho;
2. copiar o original para uma pasta temporária;
3. normalizar a cópia em WAV mono de 16 kHz com FFmpeg;
4. obter segmentos temporizados com whisper.cpp;
5. obter intervalos de locutores com sherpa-onnx;
6. alinhar texto e intervalos e gerar os rótulos `Pessoa N`;
7. acrescentar o bloco formatado ao resultado do lote;
8. apagar somente os arquivos temporários.

O arquivo original nunca será modificado nem apagado.

## Tratamento de erros

- Caminhos inválidos, formatos não aceitos e arquivos vazios geram um bloco de erro para aquele item.
- Uma falha em um arquivo não interrompe os demais.
- Se o Whisper falhar, o bloco informa que não foi possível transcrever o arquivo.
- Se apenas a diarização falhar, o texto reconhecido é preservado como `Pessoa 1`, acompanhado de um aviso de que as vozes não puderam ser separadas.
- Dependências ou modelos ausentes são informados de forma simples e orientam a reinstalação.
- O cancelamento pelo fechamento da janela interrompe o item atual e não inicia os próximos.

## Desempenho e privacidade

Transcrição e diarização serão executadas localmente e sequencialmente. A etapa adicional de separação de vozes torna o processo mais demorado que a versão atual, mas evita picos causados por vários modelos processando arquivos em paralelo.

Nenhum áudio, trecho transcrito ou impressão vocal será enviado pela rede ou preservado após o encerramento do processamento temporário.

## Testes e validação

Serão mantidos testes essenciais e focados:

- coleta e ordenação de vários caminhos recebidos pelo executável;
- continuidade do lote quando um item falha;
- alinhamento de segmentos por maior sobreposição temporal;
- numeração por ordem de aparição e reinício em cada arquivo;
- formatação de um resultado único com vários nomes de arquivo;
- comportamento de fallback quando a diarização não encontra uma voz utilizável.

A validação final inclui compilação Release, execução da suíte existente e testes reais instalados com:

- um arquivo com uma pessoa;
- um arquivo com duas pessoas;
- vários arquivos arrastados ao mesmo tempo;
- um lote contendo um arquivo inválido entre arquivos válidos;
- o atalho `Ctrl+Alt+T` do WhatsApp.

O critério de aceite é obter uma única janela, preservar todos os originais, continuar após falhas individuais e produzir rótulos de pessoas coerentes com as mudanças de voz audíveis.
