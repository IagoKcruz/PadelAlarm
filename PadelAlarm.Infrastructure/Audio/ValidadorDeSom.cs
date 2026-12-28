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

        private static readonly CultureInfo Portugues = CultureInfo.GetCultureInfo("pt-BR");

        public static void ValidarExtensao(string nome)
        {
            if (!EhWav(nome))
            {
                throw new SomRecusadoException(
                    MotivoDaRecusaDeSom.ExtensaoNaoAceita,
                    "O arquivo \"" + nome + "\" não é de um tipo aceito. Escolha um arquivo .wav.");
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
                InspecaoDeWav.Validar(arquivo, nome);
                using (FonteDeSom fonte = new FonteDeSom(arquivo))
                {
                    if (fonte.DecodificarTudo() == TimeSpan.Zero)
                    {
                        throw CriarRecusaDeCorrompido(nome);
                    }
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

        private static bool EhWav(string nome)
        {
            return string.Equals(Path.GetExtension(nome), ".wav", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Para cima, senao um arquivo pouco acima do limite apareceria como igual a ele.</summary>
        private static string ArredondarParaCima(decimal valor)
        {
            return (Math.Ceiling(valor * 10) / 10).ToString("0.#", Portugues);
        }
    }
}
