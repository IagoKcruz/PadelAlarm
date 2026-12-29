using System;
using System.Globalization;
using System.IO;
using System.Linq;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Infrastructure.Storage
{
    /// <summary>
    /// Decide onde ficam config.json, sons e logs: ao lado do executavel ou, se la nao houver permissao de gravar (caso de
    /// C:\Program Files), na pasta alternativa. Depois que a grade foi para a alternativa, o app nunca volta sozinho para
    /// a do executavel, onde ficou uma grade velha.
    /// </summary>
    public sealed class PastaDeDados
    {
        private const int MidiaProtegidaContraGravacao = 19;

        private const string AvisoDePastaAlternativa =
            "A pasta do programa, {0}, não aceita gravação. A grade, os sons e o registro ficam em {1}.";

        private const string AvisoDeOutraGrade =
            "A pasta do programa, {0}, não aceita gravação, e {1} já tinha outra grade. O PadelAlarm está usando a de {1}; "
            + "a que está na pasta do programa não foi alterada.";

        private const string AvisoSemGravacao =
            "O PadelAlarm não consegue gravar em {0} nem em {1}. Nenhuma alteração é guardada até alguém "
            + " liberar a gravação em uma das duas pastas.";

        private readonly CaminhosDoApp _doExecutavel;
        private readonly CaminhosDoApp _alternativa;

        private PastaDeDados(CaminhosDoApp doExecutavel, CaminhosDoApp alternativa, bool usaAlternativa)
        {
            _doExecutavel = doExecutavel;
            _alternativa = alternativa;
            UsaAlternativa = usaAlternativa;
        }

        public bool UsaAlternativa { get; }

        /// <summary>O que registrar no log depois de Preparar; null quando os dados estao ao lado do executavel.</summary>
        public string Aviso { get; private set; }

        /// <summary>So escolhe; nada e copiado aqui.</summary>
        public static PastaDeDados Localizar(string pastaDoExecutavel, string pastaAlternativa)
        {
            CaminhosDoApp doExecutavel = new CaminhosDoApp(pastaDoExecutavel);
            CaminhosDoApp alternativa = new CaminhosDoApp(pastaAlternativa);

            // Quem ja foi para a alternativa continua nela: aberto uma vez como administrador, o programa conseguiria
            // gravar na propria pasta e apareceria com a grade velha.
            bool usaAlternativa = JaFoiUsadaPor(alternativa, pastaDoExecutavel) || !AceitaGravacao(pastaDoExecutavel);
            return new PastaDeDados(doExecutavel, alternativa, usaAlternativa);
        }

        /// <summary>
        /// Chamado com as travas de copia unica ja assumidas. Leva a grade na primeira vez e os sons sempre.
        /// </summary>
        /// <param name="liberarParaTodos">
        /// Da permissao de alterar a pasta recem-criada a todos os usuarios do Windows. Nao pode lancar excecao.
        /// </param>
        public CaminhosDoApp Preparar(Action<string> liberarParaTodos)
        {
            if (!UsaAlternativa)
            {
                return _doExecutavel;
            }

            bool haviaOutraGrade;
            try
            {
                if (!Directory.Exists(_alternativa.PastaBase))
                {
                    Directory.CreateDirectory(_alternativa.PastaBase);
                    liberarParaTodos(_alternativa.PastaBase);
                }

                haviaOutraGrade = !JaFoiUsadaPor(_alternativa, _doExecutavel.PastaBase) && TrazerGrade();
            }
            catch (Exception excecao) when (ArquivoAtomico.EhFalhaDeAcesso(excecao))
            {
                // Sem a grade na alternativa, a do executavel ao menos pode ser lida.
                return File.Exists(_alternativa.ArquivoDeConfiguracao)
                    ? AvisarNaTela(_alternativa, AvisoSemGravacao)
                    : AvisarNaTela(_doExecutavel, AvisoSemGravacao);
            }

            SonsDaAlternativa.Atualizar(_doExecutavel, _alternativa);
            if (haviaOutraGrade)
            {
                return AvisarNaTela(_alternativa, AvisoDeOutraGrade);
            }

            if (!AceitaGravacao(_alternativa.PastaBase))
            {
                return AvisarNaTela(_alternativa, AvisoSemGravacao);
            }

            Aviso = Descrever(AvisoDePastaAlternativa);
            return _alternativa;
        }

        private static bool JaFoiUsadaPor(CaminhosDoApp alternativa, string pastaDoExecutavel)
        {
            if (!File.Exists(alternativa.ArquivoDeOrigem))
            {
                return false;
            }

            string[] origens = null;
            bool lido = ArquivoAtomico.TentarSemLancar(() => origens = File.ReadAllLines(alternativa.ArquivoDeOrigem));

            // Na duvida, ja foi: o contrario abriria a grade velha do executavel.
            return !lido || origens.Any(origem => EhAMesma(origem, pastaDoExecutavel));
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

        /// <summary>Verdadeiro se a alternativa ja tinha uma grade diferente, que fica valendo.</summary>
        private bool TrazerGrade()
        {
            bool haviaOutra = false;
            if (File.Exists(_doExecutavel.ArquivoDeConfiguracao))
            {
                byte[] grade = ArquivoAtomico.Ler(_doExecutavel.ArquivoDeConfiguracao);
                if (!File.Exists(_alternativa.ArquivoDeConfiguracao))
                {
                    ArquivoAtomico.Gravar(_alternativa.ArquivoDeConfiguracao, grade);
                }
                else
                {
                    haviaOutra = !ArquivoAtomico.Ler(_alternativa.ArquivoDeConfiguracao).SequenceEqual(grade);
                }
            }

            // Sem o marcador, o app so nao sabe o que venceu enquanto estava fechado.
            ArquivoAtomico.TentarSemLancar(() =>
            {
                if (File.Exists(_doExecutavel.MarcadorDeVerificacao) && !File.Exists(_alternativa.MarcadorDeVerificacao))
                {
                    Directory.CreateDirectory(_alternativa.PastaLogs);
                    File.Copy(_doExecutavel.MarcadorDeVerificacao, _alternativa.MarcadorDeVerificacao);
                }
            });

            // Por ultimo: marca que a primeira vez terminou, e uma copia interrompida recomeca na proxima abertura.
            ArquivoAtomico.TentarSemLancar(() => File.AppendAllText(
                _alternativa.ArquivoDeOrigem, _doExecutavel.PastaBase + Environment.NewLine));
            return haviaOutra;
        }

        private CaminhosDoApp AvisarNaTela(CaminhosDoApp caminhos, string aviso)
        {
            Aviso = Descrever(aviso);
            return new CaminhosDoApp(caminhos.PastaBase, Aviso);
        }

        private string Descrever(string aviso)
        {
            return string.Format(
                CultureInfo.CurrentCulture, aviso, _doExecutavel.PastaBase, _alternativa.PastaBase);
        }
    }
}
