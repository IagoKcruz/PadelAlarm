using System;
using System.IO;
using System.Linq;
using System.Text;
using NAudio.Wave;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Infrastructure.Audio
{
    /// <summary>
    /// Percorre os quadros do MP3 sem decodificar. O Media Foundation sozinho nao basta: ele toca qualquer formato que
    /// conheca, mesmo renomeado para .mp3, e pula em silencio os trechos estragados.
    /// </summary>
    internal static class InspecaoDeMp3
    {
        private const int TamanhoDaMarca = 8;

        // Blocos de informacao que programas de musica gravam depois do ultimo quadro.
        private static readonly string[] MarcasDeFim = { "TAG", "APETAGEX", "LYRICSBE" };

        /// <summary>Devolve quanto som os quadros prometem.</summary>
        public static TimeSpan Validar(string arquivo, string nome)
        {
            using (FileStream conteudo = File.OpenRead(arquivo))
            {
                Id3v2Tag.ReadTag(conteudo);
                PularZeros(conteudo);

                Mp3Frame primeiro = LerQuadro(conteudo);
                if (primeiro == null)
                {
                    throw new SomRecusadoException(
                        MotivoDaRecusaDeSom.ConteudoNaoCorrespondeAExtensao,
                        "O arquivo \"" + nome + "\" termina em .mp3, mas o conteúdo não é um som MP3. "
                            + "Mudar só o nome do arquivo não converte o som.");
                }

                // O quadro Xing/Info so descreve o arquivo, nao tem som.
                XingHeader descricao = XingHeader.LoadXingHeader(primeiro);
                long quadros = descricao == null ? 1 : 0;
                double segundos = descricao == null ? ObterSegundos(primeiro) : 0;
                while (!ChegouAoFim(conteudo))
                {
                    Mp3Frame quadro = LerQuadro(conteudo);
                    if (quadro == null)
                    {
                        throw ValidadorDeSom.CriarRecusaDeCorrompido(nome);
                    }

                    quadros++;
                    segundos += ObterSegundos(quadro);
                }

                if (quadros == 0)
                {
                    throw ValidadorDeSom.CriarRecusaDeVazio(nome);
                }

                // Alguns codificadores contam o proprio quadro Xing no total.
                if (descricao != null && quadros < descricao.Frames - 1)
                {
                    throw ValidadorDeSom.CriarRecusaDeCorrompido(nome);
                }

                return TimeSpan.FromSeconds(segundos);
            }
        }

        /// <summary>Null se nao houver um quadro inteiro exatamente na posicao atual.</summary>
        private static Mp3Frame LerQuadro(Stream conteudo)
        {
            long posicao = conteudo.Position;
            try
            {
                Mp3Frame quadro = Mp3Frame.LoadFromStream(conteudo);
                return quadro != null && quadro.FileOffset == posicao && quadro.MpegLayer == MpegLayer.Layer3
                    ? quadro
                    : null;
            }
            catch (EndOfStreamException)
            {
                return null;
            }
        }

        private static double ObterSegundos(Mp3Frame quadro)
        {
            return quadro.SampleCount / (double)quadro.SampleRate;
        }

        private static bool ChegouAoFim(Stream conteudo)
        {
            long posicao = conteudo.Position;
            byte[] marca = new byte[TamanhoDaMarca];
            int lidos = conteudo.Read(marca, 0, marca.Length);
            string texto = Encoding.ASCII.GetString(marca, 0, lidos);
            if (MarcasDeFim.Any(fim => texto.StartsWith(fim, StringComparison.Ordinal)))
            {
                return true;
            }

            conteudo.Position = posicao;
            PularZeros(conteudo);
            bool acabou = conteudo.Position == conteudo.Length;
            conteudo.Position = posicao;
            return acabou;
        }

        private static void PularZeros(Stream conteudo)
        {
            int valor = conteudo.ReadByte();
            while (valor == 0)
            {
                valor = conteudo.ReadByte();
            }

            if (valor > 0)
            {
                conteudo.Position--;
            }
        }
    }
}
