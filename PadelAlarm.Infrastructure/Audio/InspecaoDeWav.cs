using System.IO;
using System.Text;
using NAudio.Wave;
using PadelAlarm.Core;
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
                    Modelo.Preencher(Mensagens.SomWavComOutroConteudo, nome));
            }
        }

        private static void ValidarFormato(WaveFormat formato, string nome)
        {
            if (!FormatoDeWav.EhPcm(formato))
            {
                throw new SomRecusadoException(
                    MotivoDaRecusaDeSom.CodificacaoNaoAceita,
                    Modelo.Preencher(Mensagens.SomWavDeTipoNaoAceito, nome));
            }

            if (formato.BitsPerSample != 8 && formato.BitsPerSample != 16)
            {
                throw new SomRecusadoException(
                    MotivoDaRecusaDeSom.BitsNaoAceitos,
                    Modelo.Preencher(Mensagens.SomWavComBitsNaoAceitos, nome, formato.BitsPerSample));
            }

            if (formato.Channels != 1 && formato.Channels != 2)
            {
                throw new SomRecusadoException(
                    MotivoDaRecusaDeSom.CanaisNaoAceitos,
                    Modelo.Preencher(Mensagens.SomWavComCanaisNaoAceitos, nome, formato.Channels));
            }

            if (formato.SampleRate < TaxaMinima || formato.SampleRate > TaxaMaxima)
            {
                throw new SomRecusadoException(
                    MotivoDaRecusaDeSom.TaxaForaDoLimite,
                    Modelo.Preencher(Mensagens.SomWavComTaxaNaoAceita, nome, formato.SampleRate));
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
