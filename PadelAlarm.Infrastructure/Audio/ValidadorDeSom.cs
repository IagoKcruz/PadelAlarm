using System;
using System.Globalization;
using System.IO;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Infrastructure.Audio
{
    /// <summary>Criterio de aceite do item 8 de docs/mudancas-v2.md. Recusa lancando SomRecusadoException.</summary>
    internal static class ValidadorDeSom
    {
        public const long TamanhoMaximo = 10 * BytesPorMegabyte;

        private const long BytesPorMegabyte = 1024 * 1024;
        private const int SegundosMaximos = 30;

        private static readonly TimeSpan DuracaoMaxima = TimeSpan.FromSeconds(SegundosMaximos);

        // Exportar para MP3 acrescenta um pouco de silencio: um som de 30 s exatos sai com alguns centesimos a mais.
        private static readonly TimeSpan DuracaoMaximaDeMp3 = DuracaoMaxima + TimeSpan.FromMilliseconds(500);

        // O decodificador pode descartar o silencio que todo codificador de MP3 poe no comeco e no fim.
        private static readonly TimeSpan FolgaDoDecodificador = TimeSpan.FromMilliseconds(200);

        private static readonly CultureInfo Portugues = CultureInfo.GetCultureInfo("pt-BR");

        public static void ValidarExtensao(string nome)
        {
            if (!TemExtensao(nome, ".wav") && !TemExtensao(nome, ".mp3"))
            {
                throw new SomRecusadoException(
                    MotivoDaRecusaDeSom.ExtensaoNaoAceita,
                    "O arquivo \"" + nome + "\" não é de um tipo aceito. Escolha um arquivo .wav ou .mp3.");
            }
        }

        public static void ValidarTamanho(string nome, long tamanho)
        {
            if (tamanho == 0)
            {
                throw CriarRecusaDeVazio(nome);
            }

            if (tamanho > TamanhoMaximo)
            {
                throw new SomRecusadoException(
                    MotivoDaRecusaDeSom.TamanhoAcimaDoLimite,
                    "O arquivo \"" + nome + "\" é grande demais: tem "
                        + ArredondarParaCima(tamanho / (decimal)BytesPorMegabyte) + " MB e o limite é 10 MB.");
            }
        }

        /// <summary>O nome e o que o usuario escolheu; o arquivo pode ser uma copia com outro nome.</summary>
        public static void ValidarConteudo(string arquivo, string nome)
        {
            try
            {
                if (TemExtensao(nome, ".mp3"))
                {
                    ValidarMp3(arquivo, nome);
                }
                else
                {
                    InspecaoDeWav.Validar(arquivo, nome);
                    Decodificar(arquivo, nome, DuracaoMaxima);
                }
            }
            catch (Exception excecao) when (!(excecao is SomRecusadoException))
            {
                // Cada decodificador falha com um tipo diferente, e para o usuario o significado e o mesmo.
                throw CriarRecusaDeCorrompido(nome);
            }
        }

        public static void ValidarDuracao(string nome, long quadros, int quadrosPorSegundo)
        {
            // Conta em inteiros para o limite exato nao depender de arredondamento.
            if (quadros > (long)SegundosMaximos * quadrosPorSegundo)
            {
                throw new SomRecusadoException(
                    MotivoDaRecusaDeSom.DuracaoAcimaDoLimite,
                    "O som \"" + nome + "\" é comprido demais: tem "
                        + ArredondarParaCima(quadros / (decimal)quadrosPorSegundo)
                        + " segundos e o limite é 30 segundos.");
            }
        }

        public static SomRecusadoException CriarRecusaDeVazio(string nome)
        {
            return new SomRecusadoException(
                MotivoDaRecusaDeSom.ArquivoVazio,
                "O arquivo \"" + nome + "\" está vazio, não tem nenhum som dentro.");
        }

        public static SomRecusadoException CriarRecusaDeCorrompido(string nome)
        {
            return new SomRecusadoException(
                MotivoDaRecusaDeSom.ArquivoCorrompido,
                "O arquivo \"" + nome + "\" está com defeito ou incompleto e não toca até o fim. "
                    + "Copie ou baixe o arquivo de novo.");
        }

        private static void ValidarMp3(string arquivo, string nome)
        {
            TimeSpan prometido = InspecaoDeMp3.Validar(arquivo, nome);
            TimeSpan decodificado;
            try
            {
                decodificado = Decodificar(arquivo, nome, DuracaoMaximaDeMp3);
            }
            catch (Exception excecao) when (SuporteAMp3.Falta(excecao))
            {
                throw new SomRecusadoException(
                    MotivoDaRecusaDeSom.SemSuporteAMp3,
                    "Este Windows não tem suporte a MP3. Use um arquivo WAV.");
            }

            if (decodificado > DuracaoMaximaDeMp3)
            {
                // Sem dizer quanto tem: a leitura para no limite, e a duracao escrita no MP3 pode ser so estimada.
                throw new SomRecusadoException(
                    MotivoDaRecusaDeSom.DuracaoAcimaDoLimite,
                    "O som \"" + nome + "\" é comprido demais: tem mais de 30 segundos, que é o limite.");
            }

            if (decodificado < prometido - FolgaDoDecodificador)
            {
                throw CriarRecusaDeCorrompido(nome);
            }
        }

        private static TimeSpan Decodificar(string arquivo, string nome, TimeSpan limite)
        {
            using (FonteDeSom fonte = new FonteDeSom(arquivo))
            {
                TimeSpan decodificado = fonte.DecodificarAte(limite);
                if (decodificado == TimeSpan.Zero)
                {
                    throw CriarRecusaDeCorrompido(nome);
                }

                return decodificado;
            }
        }

        private static bool TemExtensao(string nome, string extensao)
        {
            return string.Equals(Path.GetExtension(nome), extensao, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Para cima, senao um arquivo pouco acima do limite apareceria como igual a ele.</summary>
        private static string ArredondarParaCima(decimal valor)
        {
            return (Math.Ceiling(valor * 10) / 10).ToString("0.#", Portugues);
        }
    }
}
