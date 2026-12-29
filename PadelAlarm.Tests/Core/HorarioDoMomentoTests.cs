using System;
using System.Globalization;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests
{
    public class HorarioDoMomentoTests
    {
        private readonly CenarioDeGrade _cenario = new CenarioDeGrade();

        [Theory]
        [InlineData("05:59", null, "06:00")]
        [InlineData("06:00", "06:00", "07:15")]
        [InlineData("07:14", "06:00", "07:15")]
        [InlineData("07:15", "07:15", "06:00")]
        [InlineData("08:30", null, "06:00")]
        public void AtualEProximoNoMesmoDia(string hora, string atual, string proximo)
        {
            DateTime agora = CenarioDeGrade.Segunda + CenarioDeGrade.Hora(hora);

            Assert.Equal(atual, Atual(agora)?.Inicio.ToString("HH:mm", CultureInfo.InvariantCulture));
            HorarioNaData seguinte = HorarioDoMomento.ObterProximo(_cenario.Configuracao.Atual.Grade, agora);
            Assert.Equal(proximo, seguinte.Inicio.ToString("HH:mm", CultureInfo.InvariantCulture));
            Assert.True(seguinte.Inicio > agora);
        }

        [Fact]
        public void ValeOHorarioProprioDoDia()
        {
            _cenario.Grade.AlterarHorarioNoDia(
                _cenario.Segundo, DiaDaSemana.Segunda, CenarioDeGrade.Hora("20:00"), CenarioDeGrade.Hora("21:00"));

            Assert.Null(Atual(CenarioDeGrade.Segunda.AddHours(8)));
            Assert.Equal(_cenario.Segundo, Atual(CenarioDeGrade.Segunda.AddHours(20)).HorarioId);
            Assert.Equal(_cenario.Segundo, Atual(CenarioDeGrade.Segunda.AddDays(1).AddHours(8)).HorarioId);
        }

        [Fact]
        public void DepoisDaMeiaNoiteAindaEODiaEmQueComecou()
        {
            int id = _cenario.Grade.AdicionarHorario(CenarioDeGrade.Hora("23:30"), CenarioDeGrade.Hora("00:45")).Id;
            Assert.Null(Atual(CenarioDeGrade.Segunda.AddHours(23.75)));
            _cenario.Grade.ReplicarParaSemana();

            HorarioNaData atual = Atual(CenarioDeGrade.Segunda.AddDays(1).AddMinutes(30));

            Assert.Equal(id, atual.HorarioId);
            Assert.Equal(DiaDaSemana.Segunda, atual.Dia);
        }

        [Fact]
        public void GradeVaziaNaoTemAtualNemProximo()
        {
            Assert.Null(HorarioDoMomento.ObterAtual(new GradeSemanal(), CenarioDeGrade.Segunda));
            Assert.Null(HorarioDoMomento.ObterProximo(new GradeSemanal(), CenarioDeGrade.Segunda));
        }

        private HorarioNaData Atual(DateTime agora)
        {
            return HorarioDoMomento.ObterAtual(_cenario.Configuracao.Atual.Grade, agora);
        }
    }
}
