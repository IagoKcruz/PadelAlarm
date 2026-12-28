using System;
using System.Linq;
using PadelAlarm.Core.Domain;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests
{
    public class SobreposicaoTests
    {
        private readonly CenarioDeGrade _cenario = new CenarioDeGrade();

        [Theory]
        [InlineData("08:00", "09:15", "07:30", "08:30", true)]
        [InlineData("08:00", "09:15", "09:00", "10:00", true)]
        [InlineData("08:00", "09:15", "08:15", "08:45", true)]
        [InlineData("08:00", "09:15", "07:00", "10:00", true)]
        [InlineData("08:00", "09:15", "08:00", "09:15", true)]
        [InlineData("08:00", "09:15", "09:15", "10:30", false)]
        [InlineData("08:00", "09:15", "06:45", "08:00", false)]
        [InlineData("23:30", "00:45", "00:00", "01:15", true)]
        [InlineData("23:30", "00:45", "22:45", "00:00", true)]
        [InlineData("23:30", "00:45", "00:45", "02:00", false)]
        [InlineData("23:30", "00:45", "22:15", "23:30", false)]
        [InlineData("22:45", "00:00", "00:00", "01:15", false)]
        public void SobreposicaoEDetectadaNosDoisSentidos(string inicioA, string fimA, string inicioB, string fimB, bool esperado)
        {
            Horario a = new Horario(1, CenarioDeGrade.Hora(inicioA), CenarioDeGrade.Hora(fimA));
            Horario b = new Horario(2, CenarioDeGrade.Hora(inicioB), CenarioDeGrade.Hora(fimB));

            Assert.Equal(esperado, a.Sobrepoe(b));
            Assert.Equal(esperado, b.Sobrepoe(a));
        }

        [Fact]
        public void AdicionarHorarioSobrepostoERecusadoIndicandoOConflito()
        {
            HorarioSobrepostoException erro = Assert.Throws<HorarioSobrepostoException>(
                () => _cenario.Grade.AdicionarHorario(CenarioDeGrade.Hora("08:00"), CenarioDeGrade.Hora("09:15")));

            Assert.Equal(_cenario.Segundo, erro.Conflito.Id);
            Assert.Equal(2, _cenario.Configuracao.Atual.Grade.Horarios.Count);
        }

        [Fact]
        public void AtualizarIgnoraOProprioHorarioMasNaoOsOutros()
        {
            _cenario.Grade.AtualizarHorario(_cenario.Segundo, CenarioDeGrade.Hora("07:30"), CenarioDeGrade.Hora("08:45"));

            Assert.Throws<HorarioSobrepostoException>(() => _cenario.Grade.AtualizarHorario(
                _cenario.Segundo, CenarioDeGrade.Hora("07:00"), CenarioDeGrade.Hora("08:15")));
            Assert.Equal("07:30-08:45", _cenario.Configuracao.Atual.Grade.ObterHorario(_cenario.Segundo).ToString());
        }

        [Fact]
        public void ObterConflitoAntecipaAValidacaoParaATela()
        {
            TimeSpan inicio = CenarioDeGrade.Hora("08:00");
            TimeSpan fim = CenarioDeGrade.Hora("09:15");

            Assert.Equal(_cenario.Segundo, _cenario.Grade.ObterConflito(inicio, fim).Conflito.Id);
            Assert.Null(_cenario.Grade.ObterConflito(inicio, fim, _cenario.Segundo));
        }

        [Fact]
        public void GradeEditadaAManoComSobreposicaoNaoEConstruida()
        {
            Horario[] horarios =
            {
                new Horario(1, CenarioDeGrade.Hora("06:00"), CenarioDeGrade.Hora("07:15")),
                new Horario(2, CenarioDeGrade.Hora("07:00"), CenarioDeGrade.Hora("08:15"))
            };

            Assert.Throws<HorarioSobrepostoException>(
                () => new GradeSemanal(horarios, Enumerable.Empty<CelulaGrade>()));
        }

        [Fact]
        public void HorarioComInicioIgualAoFimERecusado()
        {
            Assert.Throws<ArgumentException>(() => new Horario(1, TimeSpan.FromHours(8), TimeSpan.FromHours(8)));
        }
    }
}
