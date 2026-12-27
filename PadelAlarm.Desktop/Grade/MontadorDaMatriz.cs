using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>Converte o estado dos services no que a matriz desenha.</summary>
    internal sealed class MontadorDaMatriz
    {
        private readonly IConfiguracaoService _configuracaoService;
        private readonly IGradeService _gradeService;
        private readonly IRelogio _relogio;

        public MontadorDaMatriz(
            IConfiguracaoService configuracaoService,
            IGradeService gradeService,
            IRelogio relogio)
        {
            _configuracaoService = configuracaoService;
            _gradeService = gradeService;
            _relogio = relogio;
        }

        public IReadOnlyList<LinhaDaMatriz> Montar()
        {
            ConfiguracaoDoApp configuracao = _configuracaoService.Atual;
            return configuracao.Grade.Horarios
                .Select(horario => MontarLinha(configuracao.PadraoGlobal, horario))
                .ToList();
        }

        /// <summary>Dias em que o proximo clique no cabecalho reativa, em vez de desativar.</summary>
        public static ISet<DiaDaSemana> ObterDiasDesativados(IReadOnlyList<LinhaDaMatriz> linhas)
        {
            return new HashSet<DiaDaSemana>(Calendario.DiasDaSemana.Where(dia => EstaDesativado(linhas, dia)));
        }

        private static bool EstaDesativado(IReadOnlyList<LinhaDaMatriz> linhas, DiaDaSemana dia)
        {
            List<EstadoDaCelula> livres = linhas
                .Select(linha => linha.Estados[dia])
                .Where(estado => estado != null && !estado.CadeadoFechado)
                .ToList();

            // Bips desligados so pelo padrao global nao contam: reativar o dia nao os traria de volta.
            return livres.Any(estado => estado.PossuiAlteracao)
                && livres.All(estado => !estado.Configuracao.PreFinalLigado && !estado.Configuracao.FinalLigado);
        }

        private LinhaDaMatriz MontarLinha(ConfiguracaoBip padraoGlobal, Horario horario)
        {
            ConfiguracaoBip efetiva = CascataDeConfiguracao.Resolver(padraoGlobal, horario, null, _relogio.Agora);
            bool naoCabe = AvisosDaConfiguracao.PreFinalNaoCabe(horario, efetiva);
            return new LinhaDaMatriz(
                horario,
                DescreverPreFinal(efetiva, naoCabe),
                naoCabe,
                Calendario.DiasDaSemana.ToDictionary(
                    dia => dia,
                    dia => _gradeService.ObterEstadoDaCelula(horario.Id, dia)));
        }

        private static string DescreverPreFinal(ConfiguracaoBip efetiva, bool naoCabe)
        {
            if (!efetiva.PreFinalLigado)
            {
                return "pré-final desligado";
            }

            return naoCabe
                ? "pré-final não toca"
                : "pré-final " + efetiva.MinutosPreFinal + " min antes";
        }
    }
}
