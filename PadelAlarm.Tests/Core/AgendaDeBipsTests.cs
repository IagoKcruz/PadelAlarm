using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PadelAlarm.Core.Domain;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests
{
    public class AgendaDeBipsTests
    {
        private readonly CenarioDeGrade _cenario = new CenarioDeGrade();

        [Fact]
        public void DiaNormalTemPreFinalEFinalDeCadaHorario()
        {
            IReadOnlyList<Bip> bips = _cenario.Grade.ObterBips(CenarioDeGrade.Segunda, CenarioDeGrade.Segunda.AddHours(23));

            Assert.Equal(
                new[] { "07:05 PreFinal", "07:15 Final", "08:20 PreFinal", "08:30 Final" },
                bips.Select(bip => bip.Momento.ToString("HH:mm", CultureInfo.InvariantCulture) + " " + bip.Tipo));
            Assert.Equal(ConfiguracaoBip.SomPreFinalPadrao, bips[0].Som);
            Assert.Equal(ConfiguracaoBip.SomFinalPadrao, bips[1].Som);
        }

        [Fact]
        public void IntervaloExcluiOInicioEIncluiOFimParaNaoRepetirBipEntreTicks()
        {
            DateTime fim = CenarioDeGrade.Segunda.Add(CenarioDeGrade.Hora("07:15"));

            Assert.Single(_cenario.Grade.ObterBips(fim.AddSeconds(-1), fim));
            Assert.Empty(_cenario.Grade.ObterBips(fim, fim.AddSeconds(1)));
        }

        [Fact]
        public void HorarioQueAtravessaAMeiaNoiteTocaNoDiaSeguinte()
        {
            _cenario.Grade.AdicionarHorario(CenarioDeGrade.Hora("23:30"), CenarioDeGrade.Hora("00:45"));
            _cenario.ReplicarFaltantes();
            DateTime terca = CenarioDeGrade.Segunda.AddDays(1);

            IReadOnlyList<Bip> bips = _cenario.Grade.ObterBips(terca, terca.AddHours(1));

            Assert.Equal(new[] { terca.AddMinutes(35), terca.AddMinutes(45) }, bips.Select(bip => bip.Momento));
            Assert.All(bips, bip => Assert.Equal(DiaDaSemana.Segunda, bip.Dia));
        }

        [Fact]
        public void HorarioAindaNaoReplicadoNaoToca()
        {
            Horario novo = _cenario.Grade.AdicionarHorario(CenarioDeGrade.Hora("10:00"), CenarioDeGrade.Hora("11:15"));

            Assert.Empty(_cenario.Grade.ObterBips(CenarioDeGrade.Segunda.AddHours(9), CenarioDeGrade.Segunda.AddHours(12)));
            Assert.Null(_cenario.Grade.ObterEstadoDaCelula(novo.Id, DiaDaSemana.Segunda));
        }

        [Fact]
        public void ReplicarDeNovoPreservaOsCadeados()
        {
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, DiaDaSemana.Domingo, true);
            _cenario.Grade.AdicionarHorario(CenarioDeGrade.Hora("10:00"), CenarioDeGrade.Hora("11:15"));

            _cenario.Grade.ReplicarParaSemana(
                _cenario.Configuracao.Atual.Grade.Horarios.Select(horario => horario.Id).ToList());

            Assert.Equal(21, _cenario.Configuracao.Atual.Grade.Celulas.Count);
            Assert.True(_cenario.Grade.ObterEstadoDaCelula(_cenario.Primeiro, DiaDaSemana.Domingo).CadeadoFechado);
        }

        [Fact]
        public void PreFinalQueCairiaAntesDoInicioNaoToca()
        {
            _cenario.Configuracao.Alterar(atual => atual.ComPadraoGlobal(new ConfiguracaoBip(minutosPreFinal: 90)));

            IReadOnlyList<Bip> bips = _cenario.Grade.ObterBips(CenarioDeGrade.Segunda, CenarioDeGrade.Segunda.AddHours(23));

            Assert.All(bips, bip => Assert.Equal(TipoBip.Final, bip.Tipo));
        }

        [Fact]
        public void RemoverHorarioRemoveSuasCelulas()
        {
            _cenario.Grade.RemoverHorario(_cenario.Primeiro);

            Assert.All(_cenario.Configuracao.Atual.Grade.Celulas, celula => Assert.Equal(_cenario.Segundo, celula.HorarioId));
        }
    }
}
