using System.IO;
using System.Text;
using NAudio.Wave;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Infrastructure.Audio
{
    /// <summary>Confere o cabecalho do WAV e se as amostras que ele promete estao mesmo no arquivo.</summary>
    internal static class InspecaoDeWav
    {
        private const int TaxaMinima = 8000;
        private const int TaxaMaxima = 48000;
        private const int QuadrosPorLeitura = 4096;
        private const int TamanhoDoCabecalho = 12;

        public static void Validar(string arquivo, string nome)
        {
            using (FileStream conteudo = File.OpenRead(arquivo))
            {
                ValidarAssinatura(conteudo, nome);
                conteudo.Position = 0;

                using (WaveFileReader leitor = new WaveFileReader(conteudo))
                {
                    WaveFormat formato = leitor.WaveFormat;
                    ValidarFormato(formato, nome);
                    if (leitor.Length < formato.BlockAlign)
                    {
                        throw ValidadorDeSom.CriarRecusaDeVazio(nome);
                    }

                    ValidadorDeSom.ValidarDuracao(nome, leitor.Length / formato.BlockAlign, formato.SampleRate);
                    if (ContarBytes(leitor) != leitor.Length)
                    {
                        throw ValidadorDeSom.CriarRecusaDeCorrompido(nome);
                    }
                }
            }
        }

        private static void ValidarAssinatura(Stream conteudo, string nome)
        {
            byte[] cabecalho = new byte[TamanhoDoCabecalho];
            int lidos = conteudo.Read(cabecalho, 0, cabecalho.Length);
            if (lidos < cabecalho.Length
                || Encoding.ASCII.GetString(cabecalho, 0, 4) != "RIFF"
                || Encoding.ASCII.GetString(cabecalho, 8, 4) != "WAVE")
            {
                throw new SomRecusadoException(
                    MotivoDaRecusaDeSom.ConteudoNaoCorrespondeAExtensao,
                    "O arquivo \"" + nome + "\" termina em .wav, mas o conteúdo não é um som WAV. "
                        + "Mudar só o nome do arquivo não converte o som.");
            }
        }

        private static void ValidarFormato(WaveFormat formato, string nome)
        {
            if (!FormatoDeWav.EhPcm(formato))
            {
                throw new SomRecusadoException(
                    MotivoDaRecusaDeSom.CodificacaoNaoAceita,
                    "O arquivo \"" + nome + "\" é um WAV de um tipo que o programa não aceita. "
                        + "Salve o som de novo como WAV PCM de 16 bits.");
            }

            if (formato.BitsPerSample != 8 && formato.BitsPerSample != 16)
            {
                throw new SomRecusadoException(
                    MotivoDaRecusaDeSom.BitsNaoAceitos,
                    "O arquivo \"" + nome + "\" é um WAV de " + formato.BitsPerSample
                        + " bits, e o programa só aceita 8 ou 16 bits. Salve o som de novo em 16 bits.");
            }

            if (formato.Channels != 1 && formato.Channels != 2)
            {
                throw new SomRecusadoException(
                    MotivoDaRecusaDeSom.CanaisNaoAceitos,
                    "O arquivo \"" + nome + "\" tem " + formato.Channels
                        + " canais de som, e o programa só aceita mono ou estéreo (1 ou 2 canais).");
            }

            if (formato.SampleRate < TaxaMinima || formato.SampleRate > TaxaMaxima)
            {
                throw new SomRecusadoException(
                    MotivoDaRecusaDeSom.TaxaForaDoLimite,
                    "O arquivo \"" + nome + "\" tem taxa de " + formato.SampleRate
                        + " Hz, e o programa só aceita de 8000 a 48000 Hz. Salve o som de novo em 44100 Hz.");
            }

            if (formato.BlockAlign != formato.Channels * formato.BitsPerSample / 8)
            {
                throw ValidadorDeSom.CriarRecusaDeCorrompido(nome);
            }
        }

        private static long ContarBytes(WaveStream leitor)
        {
            byte[] dados = new byte[leitor.WaveFormat.BlockAlign * QuadrosPorLeitura];
            long total = 0;
            int lidos;
            while ((lidos = leitor.Read(dados, 0, dados.Length)) > 0)
            {
                total += lidos;
            }

            return total;
        }
    }
}
