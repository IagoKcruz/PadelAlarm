using System;
using System.Globalization;
using System.IO;
using System.Linq;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Infrastructure.Storage
{
    /// <summary>
    /// Decide onde ficam config.json, sons e logs: ao lado do executavel ou, se la nao houver permissao de gravar (caso de
    /// C:\Program Files), na pasta alternativa.
    /// </summary>
    public sealed class PastaDeDados
    {
        private const int MidiaProtegidaContraGravacao = 19;

        private const string AvisoDePastaAlternativa =
            "A pasta do programa, {0}, não aceita gravação. A grade, os sons e o registro ficam em {1}.";

        private const string AvisoDeConfiguracaoIgnorada =
            "A pasta do programa, {0}, não aceita gravação. A grade, os sons e o registro ficam em {1}, que já tinha uma "
            + "grade; a que está na pasta do programa não é usada.";

        private readonly CaminhosDoApp _doExecutavel;
        private readonly CaminhosDoApp _alternativa;

        private PastaDeDados(CaminhosDoApp doExecutavel, CaminhosDoApp alternativa, bool usaAlternativa)
        {
            _doExecutavel = doExecutavel;
            _alternativa = alternativa;
            UsaAlternativa = usaAlternativa;
        }

        /// <summary>
        /// A mesma em toda abertura deste executavel. Serve para a InstanciaUnica, que precisa dela antes de Preparar.
        /// </summary>
        public string Escolhida
        {
            get { return (UsaAlternativa ? _alternativa : _doExecutavel).PastaBase; }
        }

        /// <summary>O que registrar no log depois de Preparar; null quando os dados estao ao lado do executavel.</summary>
        public string Aviso { get; private set; }

        private bool UsaAlternativa { get; }

        /// <summary>So escolhe; nada e copiado aqui.</summary>
        public static PastaDeDados Localizar(string pastaDoExecutavel, string pastaAlternativa)
        {
            CaminhosDoApp doExecutavel = new CaminhosDoApp(pastaDoExecutavel);
            CaminhosDoApp alternativa = new CaminhosDoApp(pastaAlternativa);

            // Quem ja foi para a alternativa continua nela: aberto uma vez como administrador, o programa conseguiria
            // gravar na propria pasta e apareceria sem a grade.
            bool usaAlternativa = JaFoiUsadaPor(alternativa, pastaDoExecutavel) || !AceitaGravacao(pastaDoExecutavel);
            return new PastaDeDados(doExecutavel, alternativa, usaAlternativa);
        }

        /// <summary>
        /// Chamado com a InstanciaUnica ja assumida. Na primeira vez na alternativa, leva a grade e os sons. Devolve a
        /// pasta a usar: se nao conseguir levar tudo, a do executavel, onde a grade ao menos pode ser lida.
        /// </summary>
        public string Preparar()
        {
            if (!UsaAlternativa)
            {
                return Escolhida;
            }

            try
            {
                bool primeiraVez = !JaFoiUsadaPor(_alternativa, _doExecutavel.PastaBase);
                bool ignoraConfiguracao = primeiraVez
                    && File.Exists(_alternativa.ArquivoDeConfiguracao)
                    && File.Exists(_doExecutavel.ArquivoDeConfiguracao);
                TrazerDados();
                if (primeiraVez)
                {
                    File.AppendAllText(_alternativa.ArquivoDeOrigem, _doExecutavel.PastaBase + Environment.NewLine);
                }

                Aviso = string.Format(
                    CultureInfo.CurrentCulture,
                    ignoraConfiguracao ? AvisoDeConfiguracaoIgnorada : AvisoDePastaAlternativa,
                    _doExecutavel.PastaBase,
                    _alternativa.PastaBase);
                return Escolhida;
            }
            catch (Exception excecao) when (ArquivoAtomico.EhFalhaDeAcesso(excecao))
            {
                return _doExecutavel.PastaBase;
            }
        }

        private static bool JaFoiUsadaPor(CaminhosDoApp alternativa, string pastaDoExecutavel)
        {
            try
            {
                return File.Exists(alternativa.ArquivoDeOrigem)
                    && File.ReadAllLines(alternativa.ArquivoDeOrigem).Any(linha => EhAMesma(linha, pastaDoExecutavel));
            }
            catch (Exception excecao) when (ArquivoAtomico.EhFalhaDeAcesso(excecao))
            {
                return false;
            }
        }

        private static bool EhAMesma(string primeira, string segunda)
        {
            return string.Equals(
                primeira.TrimEnd('\\', '/'), segunda.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// So falta de permissao conta. Disco cheio ou arquivo preso passam, e trocar de pasta por isso dividiria a grade
        /// em duas.
        /// </summary>
        private static bool AceitaGravacao(string pasta)
        {
            string teste = Path.Combine(pasta, "teste-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                // DeleteOnClose exige tambem a permissao de apagar, sem a qual a troca do config.json falharia.
                ArquivoAtomico.Tentar(() =>
                {
                    using (FileStream arquivo = new FileStream(
                        teste, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose))
                    {
                        arquivo.WriteByte(0);
                    }
                });
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
            catch (IOException excecao)
            {
                return (excecao.HResult & 0xFFFF) != MidiaProtegidaContraGravacao;
            }
        }

        private void TrazerDados()
        {
            Directory.CreateDirectory(_alternativa.PastaBase);
            if (File.Exists(_alternativa.ArquivoDeConfiguracao))
            {
                return;
            }

            if (Directory.Exists(_doExecutavel.PastaSons))
            {
                foreach (string som in Directory.GetFiles(_doExecutavel.PastaSons))
                {
                    CopiarSeFaltar(som, Path.Combine(_alternativa.PastaSons, Path.GetFileName(som)));
                }
            }

            // Por ultimo: e ele que marca que a copia terminou.
            if (File.Exists(_doExecutavel.ArquivoDeConfiguracao))
            {
                CopiarSeFaltar(_doExecutavel.ArquivoDeConfiguracao, _alternativa.ArquivoDeConfiguracao);
            }
        }

        private static void CopiarSeFaltar(string origem, string destino)
        {
            if (!File.Exists(destino))
            {
                ArquivoAtomico.Gravar(destino, ArquivoAtomico.Ler(origem));
            }
        }
    }
}
