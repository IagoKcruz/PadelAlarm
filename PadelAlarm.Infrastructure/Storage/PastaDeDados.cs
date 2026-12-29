using System;
using System.Collections.Generic;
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

        // Em todos os textos, {0} e a pasta do programa e {1} a alternativa.
        private const string RegistroDaAlternativa =
            "A pasta do programa, {0}, não aceita gravação. A grade, os sons e o registro ficam em {1}.";

        private const string AvisoDeGradeNaoLevada =
            "O PadelAlarm não consegue gravar em {0} nem levar a grade para {1}. Nenhuma alteração é guardada até alguém "
            + "liberar a gravação em uma das duas pastas.";

        private const string AvisoDeAlternativaSemGravacao =
            "O PadelAlarm não consegue gravar em {1}, onde está a grade. Nenhuma alteração é guardada até alguém liberar a "
            + "gravação nessa pasta.";

        private const string AvisoDeOutraGrade =
            "A pasta do programa, {0}, não aceita gravação, e {1} já tinha outra grade. O PadelAlarm está usando a de {1}; "
            + "a que está na pasta do programa não foi alterada.";

        private const string AvisoDeOrigemIlegivel =
            "O PadelAlarm está usando a grade de {1}, mas não conseguiu conferir se ela é desta cópia do programa. Confira os "
            + "horários.";

        private const string AvisoDeMudancaIncompleta =
            "A mudança dos dados para {1} não terminou. Desligue o PadelAlarm e abra de novo; se este aviso continuar, "
            + "confira a permissão dessa pasta.";

        private readonly CaminhosDoApp _doExecutavel;
        private readonly CaminhosDoApp _alternativa;

        /// <summary>Se este executavel ja mudou os dados para a alternativa; null se nao foi possivel saber.</summary>
        private readonly bool? _jaMudou;

        private PastaDeDados(CaminhosDoApp doExecutavel, CaminhosDoApp alternativa)
        {
            _doExecutavel = doExecutavel;
            _alternativa = alternativa;
            if (!EhAMesma(doExecutavel.PastaBase, alternativa.PastaBase))
            {
                // Quem ja mudou continua la: aberto uma vez como administrador, o programa conseguiria gravar na propria
                // pasta e apareceria com a grade velha.
                _jaMudou = VerificarSeJaMudou();
                UsaAlternativa = _jaMudou != false || !AceitaGravacao(doExecutavel.PastaBase);
            }
        }

        public bool UsaAlternativa { get; }

        /// <summary>So escolhe; nada e copiado aqui.</summary>
        public static PastaDeDados Localizar(string pastaDoExecutavel, string pastaAlternativa)
        {
            return new PastaDeDados(new CaminhosDoApp(pastaDoExecutavel), new CaminhosDoApp(pastaAlternativa));
        }

        /// <summary>
        /// Chamado com as travas de copia unica ja assumidas. Leva a grade na primeira vez e os sons sempre.
        /// </summary>
        /// <param name="liberarParaTodos">
        /// Da permissao de alterar a pasta recem-criada a todos os usuarios do Windows. Nao pode lancar excecao.
        /// </param>
        /// <param name="registro">O que anotar no log: os avisos da tela e a pasta em uso, se nao for a do programa.</param>
        public CaminhosDoApp Preparar(Action<string> liberarParaTodos, out IReadOnlyList<string> registro)
        {
            if (!UsaAlternativa)
            {
                registro = Array.Empty<string>();
                return _doExecutavel;
            }

            List<string> avisos = new List<string>();
            bool aceitaGravacao = CriarAlternativa(liberarParaTodos) && AceitaGravacao(_alternativa.PastaBase);
            if (_jaMudou == null)
            {
                avisos.Add(AvisoDeOrigemIlegivel);
            }
            else if (_jaMudou == false)
            {
                if (HaOutraGrade())
                {
                    avisos.Add(AvisoDeOutraGrade);
                }

                if (!aceitaGravacao || !ArquivoAtomico.TentarSemLancar(TrazerDados))
                {
                    if (!File.Exists(_alternativa.ArquivoDeConfiguracao) && File.Exists(_doExecutavel.ArquivoDeConfiguracao))
                    {
                        // A do executavel ao menos pode ser lida.
                        registro = Descrever(AvisoDeGradeNaoLevada);
                        return new CaminhosDoApp(_doExecutavel.PastaBase, registro);
                    }

                    if (aceitaGravacao)
                    {
                        avisos.Add(AvisoDeMudancaIncompleta);
                    }
                }
            }

            if (aceitaGravacao)
            {
                SonsDaAlternativa.Atualizar(_doExecutavel, _alternativa);
            }
            else
            {
                avisos.Add(AvisoDeAlternativaSemGravacao);
            }

            registro = Descrever(avisos.Concat(new[] { RegistroDaAlternativa }).ToArray());
            return new CaminhosDoApp(_alternativa.PastaBase, Descrever(avisos.ToArray()));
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

        private bool? VerificarSeJaMudou()
        {
            if (!File.Exists(_alternativa.ArquivoDeOrigem))
            {
                return false;
            }

            string[] origens = null;
            return ArquivoAtomico.TentarSemLancar(() => origens = File.ReadAllLines(_alternativa.ArquivoDeOrigem))
                ? origens.Any(origem => EhAMesma(origem, _doExecutavel.PastaBase))
                : (bool?)null;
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
            if (!File.Exists(_alternativa.ArquivoDeConfiguracao) || !File.Exists(_doExecutavel.ArquivoDeConfiguracao))
            {
                return false;
            }

            bool iguais = false;
            ArquivoAtomico.TentarSemLancar(() => iguais = File.ReadAllBytes(_alternativa.ArquivoDeConfiguracao)
                .SequenceEqual(File.ReadAllBytes(_doExecutavel.ArquivoDeConfiguracao)));
            return !iguais;
        }

        private void TrazerDados()
        {
            CopiarSeFaltar(_doExecutavel.ArquivoDeConfiguracao, _alternativa.ArquivoDeConfiguracao);
            CopiarSeFaltar(_doExecutavel.MarcadorDeVerificacao, _alternativa.MarcadorDeVerificacao);

            // Por ultimo: marca que a mudanca terminou. Interrompida antes daqui, ela recomeca na proxima abertura.
            File.AppendAllText(_alternativa.ArquivoDeOrigem, _doExecutavel.PastaBase + Environment.NewLine);
        }

        private static void CopiarSeFaltar(string origem, string destino)
        {
            if (File.Exists(origem) && !File.Exists(destino))
            {
                ArquivoAtomico.Gravar(destino, ArquivoAtomico.Ler(origem));
            }
        }

        private string[] Descrever(params string[] textos)
        {
            return textos
                .Select(texto => string.Format(
                    CultureInfo.CurrentCulture, texto, _doExecutavel.PastaBase, _alternativa.PastaBase))
                .ToArray();
        }
    }
}
