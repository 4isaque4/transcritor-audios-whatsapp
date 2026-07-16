# Third-party notices

This package contains:

- **FFmpeg 8.1.2 essentials build** from the Windows provider linked by the official FFmpeg download page. This build reports GPL components enabled. Exact source, version, and hashes are recorded in `vendor/ffmpeg/NOTICE.txt`.
- **whisper.cpp v1.8.1** official Windows x64 release, distributed under the MIT License. Exact source and hashes are recorded in `vendor/whisper/NOTICE.txt`.
- **Whisper large-v3-turbo Q5_0 model**, obtained from the model location referenced by whisper.cpp. Exact source and hash are recorded in `vendor/models/NOTICE.txt`.
- **sherpa-onnx 1.13.4**, pacote e runtime C# distribuídos sob a licença Apache-2.0.
- **sherpa-onnx pyannote segmentation 3.0** e **3D-Speaker ERes2Net**, modelos locais usados para estimar quem falou em cada intervalo. Fontes e hashes são registrados em `vendor/diarization/NOTICE.txt`.

The application itself does not transmit audio, transcripts, analytics, or telemetry.
