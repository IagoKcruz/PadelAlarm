using System;
using System.Linq;
using PadelAlarm.Core.Domain;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests
{
    public class ViradaDeSemanaTests
    {
        private static readonly DateTime Domingo = CenarioDeGrade.Segunda.AddDays(6);
        private static readonly DateTime ProximaSegunda = CenarioDeGrade.Segunda.AddDays(7);

        private readonly CenarioDeGrade _cenario = new CenarioDeGrade();

        [Fact]
        public void CalendarioComecaNaSegundaETerminaNoDomingo()
        {
            Assert.Equal(
                Calendario.DiasDaSemana,
                Enumerable.Range(0, 7).Select(dia => Calendario.ObterDia(CenarioDeGrade.Segunda.AddDays(dia))));
            Assert.Equal(DiaDaSemana.Segunda, Calendario.ObterDia(ProximaSegunda.AddTicks(1)));
            Assert.Equal(DiaDaSemana.Domingo, Calendario.ObterDia(ProximaSegunda.AddTicks(-1)));
        }

        [Fact]
        public void DomingoDesativadoVoltaNaSegunda()
        {
            _cenario.IrPara(Domingo.AddHours(5));
            _cenario.Grade.DesativarDia(DiaDaSemana.Domingo);
            Assert.Empty(_cenario.Grade.ObterBips(Domingo, ProximaSegunda));

            _cenario.IrPara(ProximaSegunda.AddSeconds(-1));
            Assert.False(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Domingo).FinalLigado);

            _cenario.IrPara(ProximaSegunda);
            Assert.True(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Domingo).FinalLigado);
        }

        [Fact]
        public void SegundaDesativadaNoDomingoValeNaSegundaSeguinte()
        {
            _cenario.IrPara(Domingo.AddHours(20));
            _cenario.Grade.DesativarDia(DiaDaSemana.Segunda);

            _cenario.IrPara(ProximaSegunda.AddHours(5));
            Assert.Empty(_cenario.Grade.ObterBips(ProximaSegunda, ProximaSegunda.AddDays(1)));

            _cenario.IrPara(ProximaSegunda.AddDays(1));
            Assert.True(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).FinalLigado);
        }

        [Fact]
        public void DiaQueJaPassouValeParaASemanaQueVem()
        {
            _cenario.IrPara(CenarioDeGrade.Segunda.AddDays(1).AddHours(8));
            _cenario.Grade.DesativarDia(DiaDaSemana.Segunda);

            _cenario.IrPara(ProximaSegunda.AddHours(23));

            Assert.False(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).FinalLigado);
        }

        [Fact]
        public void HorarioDeDomingoQueAtravessaTocaNaSegundaComACelulaDeDomingo()
        {
            int noturno = _cenario.Grade.AdicionarHorario(CenarioDeGrade.Hora("23:30"), CenarioDeGrade.Hora("00:45")).Id;
            _cenario.Grade.ReplicarParaSemana();
            _cenario.IrPara(ProximaSegunda.AddMinutes(10));

            Assert.All(
                _cenario.Grade.ObterBips(ProximaSegunda, ProximaSegunda.AddHours(1)),
                bip => Assert.Equal(DiaDaSemana.Domingo, bip.Dia));

            _cenario.Grade.DefinirTodosOsBipsDaCelula(noturno, DiaDaSemana.Segunda, false);
            Assert.Equal(2, _cenario.Grade.ObterBips(ProximaSegunda, ProximaSegunda.AddHours(1)).Count);

            _cenario.Grade.DefinirTodosOsBipsDaCelula(noturno, DiaDaSemana.Domingo, false);
            Assert.Empty(_cenario.Grade.ObterBips(ProximaSegunda, ProximaSegunda.AddHours(1)));
        }

        [Fact]
        public void SemanaCheiaTocaOMesmoTodosOsDias()
        {
            Assert.Equal(
                Enumerable.Repeat(4, 7),
                _cenario.Grade.ObterBips(CenarioDeGrade.Segunda, ProximaSegunda)
                    .GroupBy(bip => bip.Momento.Date)
                    .Select(dia => dia.Count()));
        }
    }
}
