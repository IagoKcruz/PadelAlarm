using System;
using System.Linq;
using PadelAlarm.Core.Domain;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests
{
    public class BordasDaSobreposicaoTests
    {
        private static readonly TimeSpan UmDia = TimeSpan.FromDays(1);

        [Theory]
        [InlineData("23:00", "02:00", "00:15", "01:00", true)]
        [InlineData("23:00", "02:00", "23:15", "23:45", true)]
        [InlineData("23:30", "00:45", "23:30", "00:45", true)]
        [InlineData("23:30", "00:45", "23:00", "02:00", true)]
        [InlineData("23:30", "00:45", "12:00", "13:15", false)]
        [InlineData("00:00", "23:59", "23:59", "00:00", false)]
        [InlineData("00:01", "00:00", "23:59", "00:01", true)]
        public void MadrugadaEComparadaDosDoisLados(string inicioA, string fimA, string inicioB, string fimB, bool esperado)
        {
            Horario a = new Horario(1, CenarioDeGrade.Hora(inicioA), CenarioDeGrade.Hora(fimA));
            Horario b = new Horario(2, CenarioDeGrade.Hora(inicioB), CenarioDeGrade.Hora(fimB));

            Assert.Equal(esperado, a.Sobrepoe(b));
            Assert.Equal(esperado, b.Sobrepoe(a));
        }

        [Fact]
        public void UltimoHorarioDoDiaNaoPodeInvadirOPrimeiro()
        {
            CenarioDeGrade cenario = new CenarioDeGrade();

            HorarioSobrepostoException erro = Assert.Throws<HorarioSobrepostoException>(
                () => cenario.Grade.AdicionarHorario(CenarioDeGrade.Hora("23:30"), CenarioDeGrade.Hora("06:01")));
            Assert.Equal(cenario.Primeiro, erro.Conflito.Id);

            Assert.NotNull(cenario.Grade.AdicionarHorario(CenarioDeGrade.Hora("23:30"), CenarioDeGrade.Hora("06:00")));
        }

        [Fact]
        public void GradeDoClubeDe75MinutosCabeAteDepoisDaMeiaNoite()
        {
            CenarioDeGrade cenario = new CenarioDeGrade();
            TimeSpan duracao = CenarioDeGrade.Hora("01:15");
            for (TimeSpan inicio = CenarioDeGrade.Hora("08:30"); inicio < UmDia; inicio += duracao)
            {
                cenario.Grade.AdicionarHorario(inicio, new TimeSpan((inicio + duracao).Ticks % UmDia.Ticks));
            }

            cenario.Grade.ReplicarParaSemana();

            Assert.Equal("23:30-00:45", cenario.Configuracao.Atual.Grade.Horarios.Last().ToString());
            Assert.Equal(15, cenario.Configuracao.Atual.Grade.Horarios.Count);
            Assert.Equal(
                30 * 7,
                cenario.Grade.ObterBips(CenarioDeGrade.Segunda.AddHours(2), CenarioDeGrade.Segunda.AddDays(7).AddHours(2)).Count);
        }
    }
}
