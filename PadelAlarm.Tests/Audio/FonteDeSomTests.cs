using System;
using System.IO;
using NAudio.Wave;
using PadelAlarm.Infrastructure.Audio;
using Xunit;

namespace PadelAlarm.Tests.Audio
{
    /// <summary>So decodifica para a memoria: nada e tocado.</summary>
    public sealed class FonteDeSomTests : IDisposable
    {
        private readonly PastaTemporaria _pasta = new PastaTemporaria();

        public void Dispose()
        {
            _pasta.Dispose();
        }

        [Theory]
        [InlineData(44100, 16, 1)]
        [InlineData(48000, 16, 2)]
        [InlineData(22050, 8, 1)]
        [InlineData(44100, 24, 2)]
        public void EntregaOArquivoInteiroNoFormatoDoDispositivo(int taxa, int bits, int canais)
        {
            VerificarDuracao(new WaveFormat(taxa, bits, canais));
        }

        [Fact]
        public void WavPcmExtensivelDispensaOMediaFoundationESoltaOArquivo()
        {
            VerificarDuracao(new WaveFormatExtensible(48000, 16, 2));

            string arquivo = Path.Combine(_pasta.Sons, "som.wav");
            using (FonteDeSom fonte = new FonteDeSom(arquivo))
            {
                Assert.False(fonte.UsaMediaFoundation);
            }

            File.Delete(arquivo);
            Assert.False(File.Exists(arquivo));
        }

        [Fact]
        public void ArquivoQueNaoEAudioLancaExcecaoESoltaOArquivo()
        {
            string wav = _pasta.CriarArquivo("falso.wav");
            string mp3 = _pasta.CriarArquivo("falso.mp3");

            Assert.ThrowsAny<Exception>(() => new FonteDeSom(wav));
            Assert.ThrowsAny<Exception>(() => new FonteDeSom(mp3));
            File.Delete(wav);
        }

        [Fact]
        public void WavSemAmostrasLancaExcecao()
        {
            string arquivo = _pasta.CriarWav("vazio.wav", new WaveFormat(44100, 16, 1), 0);

            Assert.Throws<InvalidDataException>(() => new FonteDeSom(arquivo));
        }

        private void VerificarDuracao(WaveFormat formato)
        {
            string arquivo = _pasta.CriarWav("som.wav", formato, 1);
            using (FonteDeSom fonte = new FonteDeSom(arquivo))
            {
                IWaveProvider provedor = fonte.CriarProvedor(WaveFormat.CreateIeeeFloatWaveFormat(48000, 2));
                byte[] dados = new byte[19200];
                long total = 0;
                int lidos;
                while ((lidos = provedor.Read(dados, 0, dados.Length)) > 0)
                {
                    total += lidos;
                }

                double segundos = total / (double)provedor.WaveFormat.AverageBytesPerSecond;
                Assert.Equal(48000, provedor.WaveFormat.SampleRate);
                Assert.Equal(2, provedor.WaveFormat.Channels);
                Assert.InRange(segundos, 1.29, 1.31);
            }
        }
    }
}
