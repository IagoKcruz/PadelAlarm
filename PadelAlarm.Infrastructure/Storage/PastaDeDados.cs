using System;
using System.Globalization;
using System.IO;
using System.Linq;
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

        // {0} e a pasta do programa, {1} a alternativa e {2} a copia encontrada.
        private const string AvisoDeOutraGrade =
            "Esta cópia do PadelAlarm usa a grade de {0}, e há outra em {1}. Se o programa foi aberto como administrador, "
            + "desligue e abra normalmente.";

        private const string AvisoDeGradeAusente =
            "O config.json não está em {1}, e o PadelAlarm começou com a configuração padrão. Há uma cópia da grade em {2}.";

        private const string AvisoSemGravacao =
            "Nenhuma alteração será guardada: o PadelAlarm não consegue gravar em {0} nem usar {1}. Libere a gravação em {1} "
            + "e abra o programa de novo.";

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
                return HaOutraGrade() ? Avisar(_doExecutavel, AvisoDeOutraGrade) : _doExecutavel;
            }

            string copia = null;
            bool pronta = CriarAlternativa(liberarParaTodos)
                && AceitaGravacao(_alternativa.PastaBase)
                && ArquivoAtomico.TentarSemLancar(() => copia = TrazerDados());
            if (pronta)
            {
                return copia == null ? _alternativa : Avisar(_alternativa, AvisoDeGradeAusente, copia);
            }

            // Sem poder gravar, ao menos os bips da grade que existir tocam.
            return Avisar(
                File.Exists(_alternativa.ArquivoDeConfiguracao) ? _alternativa : _doExecutavel, AvisoSemGravacao);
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
            ArquivoAtomico.TentarSemLancar(() => iguais = File.Exists(_doExecutavel.ArquivoDeConfiguracao)
                && File.ReadAllBytes(_alternativa.ArquivoDeConfiguracao)
                    .SequenceEqual(File.ReadAllBytes(_doExecutavel.ArquivoDeConfiguracao)));
            return !iguais;
        }

        /// <summary>
        /// A grade do programa e so a semente da alternativa. Devolve a copia de seguranca mais nova se a grade sumiu de la,
        /// caso em que nada e trazido.
        /// </summary>
        private string TrazerDados()
        {
            SonsDaAlternativa.Atualizar(_doExecutavel, _alternativa);
            if (File.Exists(_alternativa.ArquivoDeConfiguracao))
            {
                return null;
            }

            string copia = _alternativa.ListarCopiasDaConfiguracao()
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .FirstOrDefault();
            if (copia == null)
            {
                // Sem o marcador, o app so nao sabe o que venceu enquanto estava fechado.
                ArquivoAtomico.TentarSemLancar(
                    () => CopiarSeFaltar(_doExecutavel.MarcadorDeVerificacao, _alternativa.MarcadorDeVerificacao));

                // Por ultimo: enquanto ele faltar, a proxima abertura recomeca a copia.
                CopiarSeFaltar(_doExecutavel.ArquivoDeConfiguracao, _alternativa.ArquivoDeConfiguracao);
            }

            return copia;
        }

        private static void CopiarSeFaltar(string origem, string destino)
        {
            if (File.Exists(origem) && !File.Exists(destino))
            {
                ArquivoAtomico.Gravar(destino, ArquivoAtomico.Ler(origem));
            }
        }

        private CaminhosDoApp Avisar(CaminhosDoApp caminhos, string aviso, string copia = null)
        {
            string texto = string.Format(
                CultureInfo.CurrentCulture, aviso, _doExecutavel.PastaBase, _alternativa.PastaBase, copia);
            return new CaminhosDoApp(caminhos.PastaBase, new[] { texto });
        }
    }
}
