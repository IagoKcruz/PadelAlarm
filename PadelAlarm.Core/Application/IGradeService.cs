using System;
using System.Collections.Generic;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    /// <summary>Regras da grade. Toda alteracao ja sai gravada. Para listar horarios use IConfiguracaoService.Atual.Grade.</summary>
    public interface IGradeService
    {
        /// <summary>Devolve o horario que conflita com o periodo, ou null se ele estiver livre.</summary>
        Horario ObterConflito(TimeSpan inicio, TimeSpan fim, int? horarioIdIgnorado = null);

        /// <summary>Entra so na grade base; toca depois de ReplicarParaSemana. Lanca HorarioSobrepostoException.</summary>
        Horario AdicionarHorario(TimeSpan inicio, TimeSpan fim);

        /// <summary>Lanca HorarioSobrepostoException.</summary>
        void AtualizarHorario(int horarioId, TimeSpan inicio, TimeSpan fim);

        void RemoverHorario(int horarioId);

        /// <summary>Botao "configurar para os dias da semana". Preserva as celulas que ja existem.</summary>
        void ReplicarParaSemana();

        /// <summary>
        /// Menu de 3 pontinhos. Parametro null significa nao mexer naquele campo. Com aplicarEmTodos, vale para
        /// todos os horarios em todos os dias, inclusive nas celulas com cadeado fechado.
        /// </summary>
        void ConfigurarPreFinal(int horarioId, bool? preFinalLigado, int? minutosPreFinal, bool aplicarEmTodos);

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
        /// Limpa as alteracoes temporarias vencidas e devolve quantas eram. Idempotente: pode ser chamado a cada tick
        /// e na abertura do app, sem precisar acertar a meia-noite em ponto.
        /// </summary>
        int AplicarReset();

        /// <summary>Bips que devem tocar no intervalo (depoisDe, ate], em ordem, ja com a cascata aplicada.</summary>
        IReadOnlyList<Bip> ObterBips(DateTime depoisDe, DateTime ate);
    }
}
