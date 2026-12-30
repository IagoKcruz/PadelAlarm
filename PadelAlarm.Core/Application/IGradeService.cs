using System;
using System.Collections.Generic;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    /// <summary>
    /// Regras da grade. Toda alteracao ja sai gravada. Para listar horarios use IConfiguracaoService.Atual.Grade.
    /// Celula com cadeado fechado nunca muda: o que mexeria so nela lanca CelulaTravadaException, e o que mexe em varias
    /// pula as travadas e diz quantas foram no ResultadoDoLote. So DefinirCadeado a libera.
    /// </summary>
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

        /// <summary>
        /// Muda o molde; os dias com periodo proprio e as celulas travadas ficam como estao. Lanca
        /// HorarioSobrepostoException.
        /// </summary>
        ResultadoDoLote AtualizarHorario(int horarioId, TimeSpan inicio, TimeSpan fim);

        /// <summary>
        /// Da ao dia um periodo proprio, que vale toda semana ate VoltarAoMolde. Lanca HorarioSobrepostoException, ou
        /// CelulaTravadaException.
        /// </summary>
        void AlterarHorarioNoDia(int horarioId, DiaDaSemana dia, TimeSpan inicio, TimeSpan fim);

        /// <summary>
        /// Desfaz o periodo e os minutos proprios do dia, sem mexer nos bips ligados e desligados. Lanca
        /// CelulaTravadaException, ou HorarioSobrepostoException se o lugar no molde estiver ocupado naquele dia.
        /// </summary>
        void VoltarAoMolde(int horarioId, DiaDaSemana dia);

        /// <summary>Lanca CelulaTravadaException, com os dias, se algum dia dele estiver com cadeado fechado.</summary>
        void RemoverHorario(int horarioId);

        /// <summary>
        /// Botao "configurar para os dias da semana". Os horarios pedidos voltam ao molde nos 7 dias, sem os ajustes
        /// proprios de cada dia, menos nas celulas travadas; os outros horarios nao mudam. Lanca
        /// HorarioSobrepostoException, sem gravar nada, se em algum dia o lugar do molde estiver ocupado.
        /// </summary>
        ResultadoDoLote ReplicarParaSemana(IReadOnlyCollection<int> horarioIds);

        /// <summary>O que ReplicarParaSemana faria, sem gravar. Lanca HorarioSobrepostoException nos mesmos casos.</summary>
        AlcanceDaReplicacao PreverReplicacao(IReadOnlyCollection<int> horarioIds);

        /// <summary>
        /// Menu de 3 pontinhos. Parametro null significa nao mexer naquele campo. Com aplicarEmTodos, vale para
        /// todos os horarios em todos os dias, menos nas celulas com cadeado fechado.
        /// </summary>
        ResultadoDoLote ConfigurarPreFinal(int horarioId, bool? preFinalLigado, int? minutosPreFinal, bool aplicarEmTodos);

        /// <summary>
        /// Dialogo do bip. Sem escopo, muda so a celula: ligar e desligar vale ate o dia acabar, e os minutos valem ate
        /// VoltarAoMolde; lanca CelulaTravadaException. Com escopo, grava de forma permanente em todas as celulas dele,
        /// menos nas travadas, sem mexer no periodo proprio de cada dia; se todas estiverem travadas, nao grava nada.
        /// </summary>
        ResultadoDoLote AplicarBip(int horarioId, DiaDaSemana dia, AlteracaoDeBip alteracao);

        /// <summary>O que AplicarBip alcancaria com este escopo, sem gravar. Zerado se a alteracao nao tiver escopo.</summary>
        ResultadoDoLote PreverEscopo(int horarioId, AlteracaoDeBip alteracao);

        /// <summary>
        /// Remove as sobrescritas do horario, que volta a herdar o padrao global. As celulas travadas ficam como estao.
        /// </summary>
        ResultadoDoLote RestaurarPadraoDoHorario(int horarioId);

        /// <summary>Situacao efetiva da celula para a tela, ou null se o horario nao foi replicado para o dia.</summary>
        EstadoDaCelula ObterEstadoDaCelula(int horarioId, DiaDaSemana dia);

        /// <summary>Vale ate o dia acabar; para manter, feche o cadeado depois. Lanca CelulaTravadaException.</summary>
        void DefinirBipDaCelula(int horarioId, DiaDaSemana dia, TipoBip tipo, bool ligado);

        /// <summary>Checkbox "todos os bips" da celula. Lanca CelulaTravadaException.</summary>
        void DefinirTodosOsBipsDaCelula(int horarioId, DiaDaSemana dia, bool ligado);

        /// <summary>
        /// Fechar guarda o que a celula mostra: bips, minutos, inicio e fim. Abrir desfaz tudo o que o cadeado guardou; o
        /// periodo e os minutos que o dia ja tinha de proprio antes voltam a valer. Lanca HorarioSobrepostoException se,
        /// ao abrir, o lugar do dia estiver ocupado.
        /// </summary>
        void DefinirCadeado(int horarioId, DiaDaSemana dia, bool fechado);

        /// <summary>Clique na coluna do dia.</summary>
        ResultadoDoLote DesativarDia(DiaDaSemana dia);

        /// <summary>Desfaz as alteracoes temporarias do dia.</summary>
        ResultadoDoLote ReativarDia(DiaDaSemana dia);

        /// <summary>
        /// DesativarDia so para a manha ou a tarde, pelo inicio efetivo naquele dia. A noite nao e aceita.
        /// </summary>
        ResultadoDoLote DesativarPeriodo(DiaDaSemana dia, PeriodoDoDia periodo);

        /// <summary>ReativarDia so para a manha ou a tarde.</summary>
        ResultadoDoLote ReativarPeriodo(DiaDaSemana dia, PeriodoDoDia periodo);

        /// <summary>
        /// Limpa as alteracoes temporarias vencidas, contadas em Alteradas. Idempotente: pode ser chamado a cada tick
        /// e na abertura do app, sem precisar acertar a meia-noite em ponto.
        /// </summary>
        ResultadoDoLote AplicarReset();

        /// <summary>Bips que devem tocar no intervalo (depoisDe, ate], em ordem, ja com a cascata aplicada.</summary>
        IReadOnlyList<Bip> ObterBips(DateTime depoisDe, DateTime ate);
    }
}
