using System.Text;
using WhatsAppAudioTranscriber.Core;

namespace WhatsAppAudioTranscriber.Audio;

public sealed record Pcm16Wave(int SampleRate, float[] Samples);

public static class Pcm16WaveReader
{
    public static Pcm16Wave Read(string path)
    {
        using var stream = File.OpenRead(path);
        using var reader = new BinaryReader(stream, Encoding.ASCII, leaveOpen: false);

        if (ReadId(reader) != "RIFF") throw InvalidWave();
        _ = reader.ReadUInt32();
        if (ReadId(reader) != "WAVE") throw InvalidWave();

        ushort format = 0;
        ushort channels = 0;
        ushort bitsPerSample = 0;
        int sampleRate = 0;
        byte[]? data = null;

        while (stream.Position + 8 <= stream.Length)
        {
            var id = ReadId(reader);
            var size = reader.ReadUInt32();
            var next = stream.Position + size + (size % 2);

            if (id == "fmt ")
            {
                format = reader.ReadUInt16();
                channels = reader.ReadUInt16();
                sampleRate = reader.ReadInt32();
                _ = reader.ReadUInt32();
                _ = reader.ReadUInt16();
                bitsPerSample = reader.ReadUInt16();
            }
            else if (id == "data")
            {
                data = reader.ReadBytes(checked((int)size));
            }

            stream.Position = Math.Min(next, stream.Length);
        }

        if (format != 1 || channels != 1 || bitsPerSample != 16 || sampleRate <= 0 || data is null)
            throw InvalidWave();

        var samples = new float[data.Length / 2];
        for (var i = 0; i < samples.Length; i++)
            samples[i] = BitConverter.ToInt16(data, i * 2) / 32768F;

        return new Pcm16Wave(sampleRate, samples);
    }

    private static string ReadId(BinaryReader reader)
        => Encoding.ASCII.GetString(reader.ReadBytes(4));

    private static UserFacingException InvalidWave()
        => new("Não foi possível ler o áudio preparado para separar as vozes.");
}
