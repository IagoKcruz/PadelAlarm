using System;
using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Grade;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Um horario do molde como a aba de cadastro mostra.</summary>
    internal sealed class ItemDoCadastro
    {
        private ItemDoCadastro(Horario horario, string bips, string dias, bool precisaDeAtencao)
        {
            Horario = horario;
            Bips = bips;
            Dias = dias;
            PrecisaDeAtencao = precisaDeAtencao;
        }

        public Horario Horario { get; }

        /// <summary>O que vale para o horario, sem contar o que cada dia mudou.</summary>
        public string Bips { get; }

        /// <summary>Se ja toca e quais dias tem horario proprio.</summary>
        public string Dias { get; }

        public bool PrecisaDeAtencao { get; }

        public static IReadOnlyList<ItemDoCadastro> Listar(ConfiguracaoDoApp configuracao, DateTime agora)
        {
            return configuracao.Grade.Horarios.Select(horario => Criar(configuracao, horario, agora)).ToList();
        }

        private static ItemDoCadastro Criar(ConfiguracaoDoApp configuracao, Horario horario, DateTime agora)
        {
            ConfiguracaoBip efetiva = CascataDeConfiguracao.Resolver(configuracao.PadraoGlobal, horario, null, agora);
            bool naoCabe = AvisosDaConfiguracao.PreFinalNaoCabe(horario, efetiva);
            bool faltaReplicar = Calendario.DiasDaSemana
                .Any(dia => configuracao.Grade.ObterCelula(horario.Id, dia) == null);
            return new ItemDoCadastro(
                horario,
                DescreverPreFinal(efetiva, naoCabe) + "  ·  final " + (efetiva.FinalLigado ? "ligado" : "desligado"),
                faltaReplicar
                    ? "Ainda não toca: clique em \"Configurar para os dias da semana\"."
                    : DescreverDiasProprios(configuracao.Grade, horario.Id),
                naoCabe || faltaReplicar);
        }

        private static string DescreverPreFinal(ConfiguracaoBip efetiva, bool naoCabe)
        {
            if (!efetiva.PreFinalLigado)
            {
                return "pré-final desligado";
            }

            return naoCabe
                ? "pré-final não toca (os minutos não cabem)"
                : "pré-final " + efetiva.MinutosPreFinal + " min antes";
        }

        private static string DescreverDiasProprios(GradeSemanal grade, int horarioId)
        {
            List<string> proprios = grade.Excecoes
                .Where(excecao => excecao.HorarioId == horarioId)
                .Select(excecao => DescreverDia(grade, excecao))
                .ToList();
            return proprios.Count == 0
                ? "Igual de segunda a domingo."
                : "Dias diferentes: " + string.Join(", ", proprios) + ".";
        }

        private static string DescreverDia(GradeSemanal grade, ExcecaoDeHorario excecao)
        {
            string texto = NomesDeDias.Obter(excecao.Dia).ToLowerInvariant();
            if (excecao.PossuiPeriodo)
            {
                texto += " " + grade.ObterHorarioDoDia(excecao.HorarioId, excecao.Dia);
            }

            return excecao.MinutosPreFinal.HasValue
                ? texto + " (pré-final " + excecao.MinutosPreFinal + " min antes)"
                : texto;
        }
    }
}
