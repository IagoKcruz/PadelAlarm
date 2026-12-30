using System;
using System.Globalization;
using System.IO;
using System.Linq;
using PadelAlarm.Core;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Infrastructure.Storage
{
    /// <summary>
    /// Decide onde ficam config.json, sons e logs: ao lado do executavel ou, se la nao houver permissao de gravar (caso de
    /// C:\Program Files), na pasta alternativa. Nao guarda memoria entre aberturas: so conta o que esta no disco.
    /// </summary>
    public sealed class PastaDeDados
    {
        private const int MidiaProtegidaContraGravacao = 19;

        private readonly CaminhosDoApp _doExecutavel;
        private readonly CaminhosDoApp _alternativa;
        private readonly bool _programaAceitaGravacao;

        private PastaDeDados(string pastaDoExecutavel, string pastaAlternativa)
        {
            _doExecutavel = new CaminhosDoApp(pastaDoExecutavel);
            _alternativa = new CaminhosDoApp(pastaAlternativa);
            _programaAceitaGravacao = AceitaGravacao(pastaDoExecutavel);
            PrecisaDaTravaDosDados = !_programaAceitaGravacao || EhAMesma(pastaDoExecutavel, pastaAlternativa);
        }

        /// <summary>
        /// Outra copia do programa pode usar os mesmos dados. Vale tambem para o programa instalado na propria alternativa.
        /// </summary>
        public bool PrecisaDaTravaDosDados { get; }

        /// <summary>So examina a pasta do executavel; nada e copiado aqui.</summary>
        public static PastaDeDados Localizar(string pastaDoExecutavel, string pastaAlternativa)
        {
            return new PastaDeDados(pastaDoExecutavel, pastaAlternativa);
        }

        /// <summary>Chamado com as travas de copia unica ja assumidas.</summary>
        /// <param name="liberarParaTodos">
        /// Da permissao de alterar a pasta recem-criada a todos os usuarios do Windows. Nao pode lancar excecao.
        /// </param>
        public CaminhosDoApp Preparar(Action<string> liberarParaTodos)
        {
            if (_programaAceitaGravacao)
            {
                return HaOutraGrade() ? Avisar(_doExecutavel, Mensagens.PastaComOutraGrade) : _doExecutavel;
            }

            CaminhosDoApp emUso = null;
            bool pronta = CriarAlternativa(liberarParaTodos)
                && AceitaGravacao(_alternativa.PastaBase)
                && ArquivoAtomico.TentarSemLancar(() => emUso = TrazerDados());
            if (pronta)
            {
                return emUso;
            }

            // Sem poder gravar, ao menos os bips da grade que existir tocam.
            return Avisar(
                File.Exists(_alternativa.ArquivoDeConfiguracao) ? _alternativa : _doExecutavel, Mensagens.PastaSemGravacao);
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

        private bool CriarAlternativa(Action<string> liberarParaTodos)
        {
            return Directory.Exists(_alternativa.PastaBase) || ArquivoAtomico.TentarSemLancar(() =>
            {
                Directory.CreateDirectory(_alternativa.PastaBase);
                liberarParaTodos(_alternativa.PastaBase);
            });
        }

        private bool HaOutraGrade()
        {
            if (!File.Exists(_alternativa.ArquivoDeConfiguracao))
            {
                return false;
            }

            bool iguais = false;
            ArquivoAtomico.TentarSemLancar(
                () => iguais = File.Exists(_doExecutavel.ArquivoDeConfiguracao) && AsGradesSaoIguais());
            return !iguais;
        }

        /// <summary>
        /// Acontece se alguem mudou a grade com o programa aberto como administrador. No uso normal a da alternativa e a
        /// gravada por ultimo, entao o aviso some na abertura seguinte a qualquer alteracao.
        /// </summary>
        private bool AGradeDoProgramaEMaisNova()
        {
            bool maisNova = false;
            ArquivoAtomico.TentarSemLancar(() => maisNova = File.Exists(_doExecutavel.ArquivoDeConfiguracao)
                && File.GetLastWriteTimeUtc(_doExecutavel.ArquivoDeConfiguracao)
                    > File.GetLastWriteTimeUtc(_alternativa.ArquivoDeConfiguracao)
                && !AsGradesSaoIguais());
            return maisNova;
        }

        private bool AsGradesSaoIguais()
        {
            return File.ReadAllBytes(_alternativa.ArquivoDeConfiguracao)
                .SequenceEqual(File.ReadAllBytes(_doExecutavel.ArquivoDeConfiguracao));
        }

        /// <summary>
        /// A grade do programa e so a semente da alternativa: se ela sumiu de la e ha copia de seguranca, nada e trazido.
        /// Devolve a alternativa com o que houver a avisar.
        /// </summary>
        private CaminhosDoApp TrazerDados()
        {
            SonsDaAlternativa.Atualizar(_doExecutavel, _alternativa);
            if (File.Exists(_alternativa.ArquivoDeConfiguracao))
            {
                return AGradeDoProgramaEMaisNova() ? Avisar(_alternativa, Mensagens.PastaComGradeMaisNova) : _alternativa;
            }

            string copia = _alternativa.ListarCopiasDaConfiguracao().FirstOrDefault();
            if (copia != null)
            {
                return Avisar(_alternativa, Mensagens.PastaSemGrade, copia);
            }

            // Sem o marcador, o app so nao sabe o que venceu enquanto estava fechado.
            ArquivoAtomico.TentarSemLancar(
                () => CopiarSeFaltar(_doExecutavel.MarcadorDeVerificacao, _alternativa.MarcadorDeVerificacao));

            // Por ultimo: enquanto ele faltar, a proxima abertura recomeca a copia.
            CopiarSeFaltar(_doExecutavel.ArquivoDeConfiguracao, _alternativa.ArquivoDeConfiguracao);

            // O marcador nao serve de prova: a primeira copia, interrompida, ja o deixa la.
            return File.Exists(_alternativa.ArquivoDeConfiguracao) && _alternativa.TemRegistroDeBips()
                ? Avisar(_alternativa, Mensagens.PastaComGradeAntiga)
                : _alternativa;
        }

        private static void CopiarSeFaltar(string origem, string destino)
        {
            if (File.Exists(origem) && !File.Exists(destino))
            {
                ArquivoAtomico.Gravar(destino, ArquivoAtomico.Ler(origem));
            }
        }

        /// <summary>Nos avisos, {0} e a pasta do programa, {1} a alternativa e {2} a copia encontrada.</summary>
        private CaminhosDoApp Avisar(CaminhosDoApp caminhos, string aviso, string copia = null)
        {
            string texto = string.Format(
                CultureInfo.CurrentCulture, aviso, _doExecutavel.PastaBase, _alternativa.PastaBase, copia);
            return new CaminhosDoApp(caminhos.PastaBase, new[] { texto });
        }
    }
}
