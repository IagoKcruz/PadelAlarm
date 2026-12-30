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
        private ItemDoCadastro(Horario horario, string bips, string dias, bool faltaReplicar, bool precisaDeAtencao)
        {
            Horario = horario;
            Bips = bips;
            Dias = dias;
            FaltaReplicar = faltaReplicar;
            PrecisaDeAtencao = precisaDeAtencao;
        }

        public Horario Horario { get; }

        /// <summary>O que vale para o horario, sem contar o que cada dia mudou.</summary>
        public string Bips { get; }

        /// <summary>Se ja toca e quais dias tem horario proprio.</summary>
        public string Dias { get; }

        /// <summary>Ainda nao toca em algum dia, porque nunca foi levado para ele.</summary>
        public bool FaltaReplicar { get; }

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
                Modelo.Preencher(
                    efetiva.FinalLigado ? Textos.CadastroBipsComFinalLigado : Textos.CadastroBipsComFinalDesligado,
                    DescreverPreFinal(efetiva, naoCabe)),
                faltaReplicar
                    ? Textos.CadastroNaoReplicado
                    : DescreverDiasProprios(configuracao, horario.Id),
                faltaReplicar,
                naoCabe || faltaReplicar);
        }

        private static string DescreverPreFinal(ConfiguracaoBip efetiva, bool naoCabe)
        {
            if (!efetiva.PreFinalLigado)
            {
                return Textos.CadastroPreFinalDesligado;
            }

            return naoCabe
                ? Textos.CadastroPreFinalNaoCabe
                : Modelo.Preencher(Textos.CadastroPreFinal, efetiva.MinutosPreFinal);
        }

        private static string DescreverDiasProprios(ConfiguracaoDoApp configuracao, int horarioId)
        {
            List<string> proprios = Calendario.DiasDaSemana
                .Select(dia => DiferencaDoMolde.Obter(configuracao, horarioId, dia))
                .Where(diferenca => diferenca != null)
                .Select(diferenca => DescreverDia(configuracao.Grade, diferenca))
                .ToList();
            return proprios.Count == 0
                ? Textos.CadastroDiasIguais
                : Modelo.Preencher(Textos.CadastroDiasDiferentes, string.Join(", ", proprios));
        }

        private static string DescreverDia(GradeSemanal grade, ExcecaoDeHorario excecao)
        {
            string texto = NomesDeDias.Obter(excecao.Dia).ToLowerInvariant();
            if (excecao.PossuiPeriodo)
            {
                texto += " " + grade.ObterHorarioDoDia(excecao.HorarioId, excecao.Dia);
            }

            return excecao.MinutosPreFinal.HasValue
                ? Modelo.Preencher(Textos.CadastroDiaComMinutos, texto, excecao.MinutosPreFinal)
                : texto;
        }
    }
}
