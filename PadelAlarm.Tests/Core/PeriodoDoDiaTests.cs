using System;
using PadelAlarm.Core.Domain;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests
{
    public class PeriodoDoDiaTests
    {
        private readonly CenarioDeGrade _cenario = new CenarioDeGrade();

        [Theory]
        [InlineData("06:00", PeriodoDoDia.Manha)]
        [InlineData("11:59", PeriodoDoDia.Manha)]
        [InlineData("12:00", PeriodoDoDia.Tarde)]
        [InlineData("17:59", PeriodoDoDia.Tarde)]
        [InlineData("18:00", PeriodoDoDia.Noite)]
        [InlineData("23:30", PeriodoDoDia.Noite)]
        public void OPeriodoContaPeloInicio(string inicio, PeriodoDoDia esperado)
        {
            Assert.Equal(esperado, new Horario(1, Hora(inicio), Hora("00:45")).PeriodoDoDia);
        }

        [Fact]
        public void DesativarManhaETardeNaoMexemNoRestoNemNaNoite()
        {
            int tarde = Adicionar("12:00", "13:15");
            int noite = Adicionar("18:00", "19:15");

            Assert.Equal(0, _cenario.Grade.DesativarPeriodo(DiaDaSemana.Segunda, PeriodoDoDia.Manha).Travadas);
            Assert.False(FinalLigado(_cenario.Primeiro));
            Assert.False(FinalLigado(_cenario.Segundo));
            Assert.True(FinalLigado(tarde));
            Assert.True(FinalLigado(noite));
            Assert.True(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Terca).FinalLigado);

            _cenario.Grade.DesativarPeriodo(DiaDaSemana.Segunda, PeriodoDoDia.Tarde);
            _cenario.Grade.ReativarPeriodo(DiaDaSemana.Segunda, PeriodoDoDia.Manha);
            Assert.True(FinalLigado(_cenario.Primeiro));
            Assert.False(FinalLigado(tarde));
            Assert.True(FinalLigado(noite));
        }

        [Fact]
        public void CelulaTravadaFicaDeForaESoContaNoProprioPeriodo()
        {
            int tarde = Adicionar("12:00", "13:15");
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, DiaDaSemana.Segunda, true);
            _cenario.Grade.DefinirCadeado(tarde, DiaDaSemana.Segunda, true);

            Assert.Equal(1, _cenario.Grade.DesativarPeriodo(DiaDaSemana.Segunda, PeriodoDoDia.Manha).Travadas);
            Assert.True(FinalLigado(_cenario.Primeiro));
            Assert.False(FinalLigado(_cenario.Segundo));
            Assert.Equal(1, _cenario.Grade.ReativarPeriodo(DiaDaSemana.Segunda, PeriodoDoDia.Manha).Travadas);
        }

        [Fact]
        public void PeriodoDesativadoVoltaNaViradaDoDia()
        {
            _cenario.Grade.DesativarPeriodo(DiaDaSemana.Segunda, PeriodoDoDia.Manha);

            _cenario.IrPara(CenarioDeGrade.Segunda.AddDays(1));

            Assert.True(FinalLigado(_cenario.Primeiro));
        }

        [Fact]
        public void ExcecaoDoDiaMudaOPeriodoDaCelula()
        {
            _cenario.Grade.AlterarHorarioNoDia(_cenario.Primeiro, DiaDaSemana.Segunda, Hora("14:00"), Hora("15:15"));

            _cenario.Grade.DesativarPeriodo(DiaDaSemana.Segunda, PeriodoDoDia.Manha);
            Assert.True(FinalLigado(_cenario.Primeiro));

            _cenario.Grade.DesativarPeriodo(DiaDaSemana.Segunda, PeriodoDoDia.Tarde);
            Assert.False(FinalLigado(_cenario.Primeiro));

            _cenario.Grade.DesativarPeriodo(DiaDaSemana.Terca, PeriodoDoDia.Manha);
            Assert.False(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Terca).FinalLigado);
        }

        [Theory]
        [InlineData("00:00", true, false)]
        [InlineData("11:59", true, false)]
        [InlineData("12:00", false, true)]
        [InlineData("17:59", false, true)]
        [InlineData("18:00", false, false)]
        public void LimitesContamPeloInicioProprioDoDia(string inicio, bool pelaManha, bool pelaTarde)
        {
            _cenario.Grade.AlterarHorarioNoDia(
                _cenario.Primeiro, DiaDaSemana.Segunda, Hora(inicio), Hora(inicio) + Hora("01:15"));

            _cenario.Grade.DesativarPeriodo(DiaDaSemana.Segunda, PeriodoDoDia.Manha);
            Assert.Equal(!pelaManha, FinalLigado(_cenario.Primeiro));
            _cenario.Grade.ReativarPeriodo(DiaDaSemana.Segunda, PeriodoDoDia.Manha);
            Assert.True(FinalLigado(_cenario.Primeiro));

            _cenario.Grade.DesativarPeriodo(DiaDaSemana.Segunda, PeriodoDoDia.Tarde);
            Assert.Equal(!pelaTarde, FinalLigado(_cenario.Primeiro));
            _cenario.Grade.ReativarPeriodo(DiaDaSemana.Segunda, PeriodoDoDia.Tarde);
            Assert.True(FinalLigado(_cenario.Primeiro));
        }

        [Fact]
        public void ReativarNaoReligaATravadaNemTiraOHorarioProprio()
        {
            _cenario.Grade.AlterarHorarioNoDia(_cenario.Primeiro, DiaDaSemana.Segunda, Hora("12:00"), Hora("13:15"));
            _cenario.Grade.DefinirTodosOsBipsDaCelula(_cenario.Primeiro, DiaDaSemana.Segunda, false);
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, DiaDaSemana.Segunda, true);

            Assert.Equal(0, _cenario.Grade.ReativarPeriodo(DiaDaSemana.Segunda, PeriodoDoDia.Manha).Travadas);
            Assert.Equal(1, _cenario.Grade.ReativarPeriodo(DiaDaSemana.Segunda, PeriodoDoDia.Tarde).Travadas);

            Assert.False(FinalLigado(_cenario.Primeiro));
            Assert.Equal(
                "12:00-13:15",
                _cenario.Grade.ObterEstadoDaCelula(_cenario.Primeiro, DiaDaSemana.Segunda).Horario.ToString());
        }

        [Fact]
        public void NoiteERecusada()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => _cenario.Grade.DesativarPeriodo(DiaDaSemana.Segunda, PeriodoDoDia.Noite));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => _cenario.Grade.ReativarPeriodo(DiaDaSemana.Segunda, PeriodoDoDia.Noite));
        }

        private static TimeSpan Hora(string texto)
        {
            return CenarioDeGrade.Hora(texto);
        }

        private int Adicionar(string inicio, string fim)
        {
            int id = _cenario.Grade.AdicionarHorario(Hora(inicio), Hora(fim)).Id;
            _cenario.Grade.ReplicarParaSemana();
            return id;
        }

        private bool FinalLigado(int horarioId)
        {
            return _cenario.Efetiva(horarioId, DiaDaSemana.Segunda).FinalLigado;
        }
    }
}
