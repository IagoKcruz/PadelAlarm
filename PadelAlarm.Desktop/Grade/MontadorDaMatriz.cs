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

        public MontadorDaMatriz(IConfiguracaoService configuracaoService, IGradeService gradeService)
        {
            _configuracaoService = configuracaoService;
            _gradeService = gradeService;
        }

        public IReadOnlyList<LinhaDaMatriz> Montar()
        {
            return _configuracaoService.Atual.Grade.Horarios
                .Select(horario => new LinhaDaMatriz(
                    horario,
                    Calendario.DiasDaSemana.ToDictionary(
                        dia => dia,
                        dia => _gradeService.ObterEstadoDaCelula(horario.Id, dia))))
                .ToList();
        }

        /// <summary>Se o proximo clique no botao do cabecalho reativa, em vez de desativar.</summary>
        /// <param name="periodo">Null para o dia inteiro.</param>
        public static bool EstaDesativado(IReadOnlyList<LinhaDaMatriz> linhas, DiaDaSemana dia, PeriodoDoDia? periodo)
        {
            List<EstadoDaCelula> livres = ObterEstados(linhas, dia, periodo)
                .Where(estado => !estado.CadeadoFechado)
                .ToList();

            // Bips desligados so pelo padrao global nao contam: reativar o dia nao os traria de volta.
            return livres.Any(estado => estado.PossuiAlteracao)
                && livres.All(estado => !estado.Configuracao.PreFinalLigado && !estado.Configuracao.FinalLigado);
        }

        /// <summary>Celulas sem cadeado que, mesmo sem alteracao propria, tem algum bip desligado por heranca.</summary>
        /// <param name="periodo">Null para o dia inteiro.</param>
        public static int ContarDesligadosPorHeranca(
            IReadOnlyList<LinhaDaMatriz> linhas,
            DiaDaSemana dia,
            PeriodoDoDia? periodo)
        {
            return ObterEstados(linhas, dia, periodo).Count(estado => !estado.CadeadoFechado
                && !estado.PossuiAlteracao
                && (!estado.Configuracao.PreFinalLigado || !estado.Configuracao.FinalLigado));
        }

        public static bool PossuiHorario(IReadOnlyList<LinhaDaMatriz> linhas, DiaDaSemana dia, PeriodoDoDia? periodo)
        {
            return ObterEstados(linhas, dia, periodo).Any();
        }

        private static IEnumerable<EstadoDaCelula> ObterEstados(
            IReadOnlyList<LinhaDaMatriz> linhas,
            DiaDaSemana dia,
            PeriodoDoDia? periodo)
        {
            return linhas
                .Select(linha => linha.Estados[dia])
                .Where(estado => estado != null && (periodo == null || estado.Horario.PeriodoDoDia == periodo));
        }
    }
}
