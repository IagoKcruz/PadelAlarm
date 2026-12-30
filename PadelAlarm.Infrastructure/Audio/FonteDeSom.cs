using System;
using System.IO;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using PadelAlarm.Core;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Infrastructure.Audio
{
    /// <summary>Le o arquivo de som e o converte para o formato do dispositivo.</summary>
    internal sealed class FonteDeSom : IDisposable
    {
        private const int QuadrosPorLeitura = 4096;

        // O WasapiOut para o dispositivo sem conferir se o buffer esvaziou: sem esta folga o fim do som seria cortado.
        private static readonly TimeSpan SilencioNoFim = TimeSpan.FromMilliseconds(300);

        // O Media Foundation reabre o arquivo pelo caminho a cada trecho: sem isto, substituir um MP3 durante o bip
        // misturaria o som antigo com o novo.
        private readonly FileStream _trava;
        private readonly WaveStream _leitor;

        public FonteDeSom(string arquivo)
        {
            _trava = File.OpenRead(arquivo);
            try
            {
                _leitor = Abrir(arquivo);
            }
            catch
            {
                _trava.Dispose();
                throw;
            }
        }

        public long Posicao
        {
            get { return _leitor.Position; }
        }

        /// <summary>Para os testes garantirem que WAV PCM toca em um Windows sem Media Foundation.</summary>
        internal bool UsaMediaFoundation
        {
            get { return _leitor is MediaFoundationReader; }
        }

        public IWaveProvider CriarProvedor(WaveFormat formatoDoDispositivo)
        {
            ISampleProvider amostras = _leitor.ToSampleProvider();

            // Converter aqui evita depender da conversao automatica do Windows 7, que nao pudemos testar.
            if (amostras.WaveFormat.SampleRate != formatoDoDispositivo.SampleRate)
            {
                amostras = new WdlResamplingSampleProvider(amostras, formatoDoDispositivo.SampleRate);
            }

            if (amostras.WaveFormat.Channels == 1 && formatoDoDispositivo.Channels == 2)
            {
                amostras = new MonoToStereoSampleProvider(amostras);
            }

            return new OffsetSampleProvider(amostras) { LeadOut = SilencioNoFim }.ToWaveProvider();
        }

        /// <summary>Decodifica sem tocar, ate o fim ou ate passar do limite, e devolve quanto som saiu.</summary>
        public TimeSpan DecodificarAte(TimeSpan limite)
        {
            byte[] dados = new byte[_leitor.WaveFormat.BlockAlign * QuadrosPorLeitura];
            TimeSpan decodificado = TimeSpan.Zero;
            long total = 0;
            int lidos;
            while (decodificado <= limite && (lidos = _leitor.Read(dados, 0, dados.Length)) > 0)
            {
                total += lidos;
                decodificado = TimeSpan.FromSeconds(
                    (double)total / _leitor.WaveFormat.BlockAlign / _leitor.WaveFormat.SampleRate);
            }

            return decodificado;
        }

        public void Dispose()
        {
            _leitor.Dispose();
            _trava.Dispose();
        }

        private static WaveStream Abrir(string arquivo)
        {
            if (!string.Equals(Path.GetExtension(arquivo), ".wav", StringComparison.OrdinalIgnoreCase))
            {
                return new MediaFoundationReader(arquivo);
            }

            WaveFileReader leitor = new WaveFileReader(arquivo);
            if (leitor.Length == 0)
            {
                leitor.Dispose();
                throw new InvalidDataException(Modelo.Preencher(Mensagens.ArquivoDeSomVazio, Path.GetFileName(arquivo)));
            }

            WaveFormatEncoding codificacao = leitor.WaveFormat.Encoding;
            if (codificacao == WaveFormatEncoding.Pcm || codificacao == WaveFormatEncoding.IeeeFloat)
            {
                return leitor;
            }

            if (FormatoDeWav.EhPcm(leitor.WaveFormat))
            {
                return new LeitorDeWavEstendido(leitor);
            }

            leitor.Dispose();
            return new MediaFoundationReader(arquivo);
        }
    }
}
