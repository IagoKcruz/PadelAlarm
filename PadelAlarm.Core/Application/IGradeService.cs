using System;
using System.Collections.Generic;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    /// <summary>Regras da grade. Toda alteracao ja sai gravada. Para listar horarios use IConfiguracaoService.Atual.Grade.</summary>
    public interface IGradeService
    {
        /// <summary>
        /// Antecipa a validacao de AdicionarHorario e AtualizarHorario: confere o molde e tambem os dias com horario
        /// proprio. Devolve null se o periodo estiver livre.
        /// </summary>
        ConflitoDeHorario ObterConflito(TimeSpan inicio, TimeSpan fim, int? horarioIdIgnorado = null);

        /// <summary>Antecipa a validacao de AlterarHorarioNoDia. Devolve null se o periodo estiver livre.</summary>
        ConflitoDeHorario ObterConflitoNoDia(int horarioId, DiaDaSemana dia, TimeSpan inicio, TimeSpan fim);

        /// <summary>Entra so na grade base; toca depois de ReplicarParaSemana. Lanca HorarioSobrepostoException.</summary>
        Horario AdicionarHorario(TimeSpan inicio, TimeSpan fim);

        /// <summary>Muda o molde; os dias com periodo proprio ficam como estao. Lanca HorarioSobrepostoException.</summary>
        void AtualizarHorario(int horarioId, TimeSpan inicio, TimeSpan fim);

        /// <summary>
        /// Da ao dia um periodo proprio, que vale toda semana ate VoltarAoMolde, com cadeado aberto ou fechado.
        /// Lanca HorarioSobrepostoException.
        /// </summary>
        void AlterarHorarioNoDia(int horarioId, DiaDaSemana dia, TimeSpan inicio, TimeSpan fim);

        /// <summary>
        /// Desfaz o periodo e os minutos proprios do dia. Funciona com o cadeado fechado e nao mexe nele nem nos bips
        /// ligados e desligados. Lanca HorarioSobrepostoException se o lugar no molde estiver ocupado naquele dia.
        /// </summary>
        void VoltarAoMolde(int horarioId, DiaDaSemana dia);

        void RemoverHorario(int horarioId);

        /// <summary>Botao "configurar para os dias da semana". Preserva as celulas que ja existem.</summary>
        void ReplicarParaSemana();

        /// <summary>
        /// Menu de 3 pontinhos. Parametro null significa nao mexer naquele campo. Com aplicarEmTodos, vale para
        /// todos os horarios em todos os dias, inclusive nas celulas com cadeado fechado.
        /// </summary>
        void ConfigurarPreFinal(int horarioId, bool? preFinalLigado, int? minutosPreFinal, bool aplicarEmTodos);

        /// <summary>
        /// Dialogo do bip. Sem escopo, muda so a celula: ligar e desligar segue o cadeado, e os minutos valem ate
        /// VoltarAoMolde. Com escopo, grava de forma permanente em todas as celulas dele, inclusive nas travadas, sem
        /// mexer nos cadeados nem no periodo proprio de cada dia.
        /// </summary>
        void AplicarBip(int horarioId, DiaDaSemana dia, AlteracaoDeBip alteracao);

        /// <summary>Remove as sobrescritas do horario, que volta a herdar o padrao global.</summary>
        void RestaurarPadraoDoHorario(int horarioId);

        /// <summary>Situacao efetiva da celula para a tela, ou null se o horario nao foi replicado para o dia.</summary>
        EstadoDaCelula ObterEstadoDaCelula(int horarioId, DiaDaSemana dia);

        /// <summary>Temporaria sem cadeado; persistente com o cadeado fechado.</summary>
        void DefinirBipDaCelula(int horarioId, DiaDaSemana dia, TipoBip tipo, bool ligado);

        /// <summary>Checkbox "todos os bips" da celula.</summary>
        void DefinirTodosOsBipsDaCelula(int horarioId, DiaDaSemana dia, bool ligado);

        /// <summary>Fechar torna a alteracao persistente; abrir faz a celula voltar a herdar do horario.</summary>
        void DefinirCadeado(int horarioId, DiaDaSemana dia, bool fechado);

        /// <summary>Clique na coluna do dia. Devolve quantas celulas ficaram de fora por estarem com cadeado.</summary>
        int DesativarDia(DiaDaSemana dia);

        /// <summary>Desfaz as alteracoes temporarias do dia. Devolve quantas celulas ficaram de fora por cadeado.</summary>
        int ReativarDia(DiaDaSemana dia);

        /// <summary>
        /// DesativarDia so para a manha ou a tarde, pelo inicio efetivo naquele dia. A noite nao e aceita. Devolve
        /// quantas celulas do periodo ficaram de fora por estarem com cadeado.
        /// </summary>
        int DesativarPeriodo(DiaDaSemana dia, PeriodoDoDia periodo);

        /// <summary>ReativarDia so para a manha ou a tarde.</summary>
        int ReativarPeriodo(DiaDaSemana dia, PeriodoDoDia periodo);

        /// <summary>
        /// Limpa as alteracoes temporarias vencidas e devolve quantas eram. Idempotente: pode ser chamado a cada tick
        /// e na abertura do app, sem precisar acertar a meia-noite em ponto.
        /// </summary>
        int AplicarReset();

        /// <summary>Bips que devem tocar no intervalo (depoisDe, ate], em ordem, ja com a cascata aplicada.</summary>
        IReadOnlyList<Bip> ObterBips(DateTime depoisDe, DateTime ate);
    }
}
