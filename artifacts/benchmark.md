# Local transcription benchmark

- Date: 2026-07-16
- Engine: official whisper.cpp v1.8.1 Windows x64 CPU build
- Model: ggml-large-v3-turbo-q5_0.bin
- Input: locally generated phrase "Teste de transcricao local", PCM mono 16 kHz
- Result: correct phrase recognized
- Wall-clock time: 25.27 seconds, including model load
- GPU: the official release binary is CPU-only; Vulkan acceleration remains a supported adapter path but was not validated because the Vulkan development kit is not installed.
