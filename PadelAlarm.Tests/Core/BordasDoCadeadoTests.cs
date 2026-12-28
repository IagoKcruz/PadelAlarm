using System;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests
{
    public class BordasDoCadeadoTests
    {
        private readonly CenarioDeGrade _cenario = new CenarioDeGrade();

        [Fact]
        public void FecharOCadeadoDepoisDaViradaNaoRessuscitaAAlteracaoVencida()
        {
            _cenario.Grade.DefinirTodosOsBipsDaCelula(_cenario.Primeiro, DiaDaSemana.Segunda, false);

            // Sem AplicarReset: o clique chega antes do primeiro tick do agendador no dia novo.
            _cenario.Relogio.Agora = CenarioDeGrade.Segunda.AddDays(1);
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, DiaDaSemana.Segunda, true);

            Assert.True(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).PreFinalLigado);
            Assert.True(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).FinalLigado);
        }

        [Fact]
        public void MudarUmBipDepoisDaViradaNaoTrazJuntoOOutroVencido()
        {
            _cenario.Grade.DefinirBipDaCelula(_cenario.Primeiro, DiaDaSemana.Segunda, TipoBip.Final, false);

            _cenario.Relogio.Agora = CenarioDeGrade.Segunda.AddDays(1);
            _cenario.Grade.DefinirBipDaCelula(_cenario.Primeiro, DiaDaSemana.Segunda, TipoBip.PreFinal, false);

            Assert.False(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).PreFinalLigado);
            Assert.True(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).FinalLigado);
        }

        [Fact]
        public void AbrirCadeadoJaAbertoNaoDescartaAAlteracaoTemporaria()
        {
            _cenario.Grade.DefinirTodosOsBipsDaCelula(_cenario.Primeiro, DiaDaSemana.Segunda, false);

            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, DiaDaSemana.Segunda, false);

            Assert.False(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).FinalLigado);
        }

        [Fact]
        public void DepoisDeAbrirOCadeadoAProximaAlteracaoVoltaASerTemporaria()
        {
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, DiaDaSemana.Segunda, true);
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, DiaDaSemana.Segunda, false);
            _cenario.Grade.DefinirBipDaCelula(_cenario.Primeiro, DiaDaSemana.Segunda, TipoBip.Final, false);

            _cenario.IrPara(CenarioDeGrade.Segunda.AddDays(1));

            Assert.True(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).FinalLigado);
        }

        [Fact]
        public void AplicadoEmTodosNaCelulaTravadaSobreviveAoReset()
        {
            _cenario.Grade.DefinirCadeado(_cenario.Segundo, DiaDaSemana.Segunda, true);
            _cenario.Grade.DefinirBipDaCelula(_cenario.Segundo, DiaDaSemana.Segunda, TipoBip.PreFinal, true);

            _cenario.Grade.ConfigurarPreFinal(_cenario.Primeiro, false, null, true);
            _cenario.IrPara(CenarioDeGrade.Segunda.AddDays(8));

            Assert.False(_cenario.Efetiva(_cenario.Segundo, DiaDaSemana.Segunda).PreFinalLigado);
            Assert.True(_cenario.Grade.ObterEstadoDaCelula(_cenario.Segundo, DiaDaSemana.Segunda).CadeadoFechado);
        }

        [Fact]
        public void TravadaNaoSegueMaisOPadraoDoHorarioNemOGlobal()
        {
            _cenario.Grade.AplicarBip(
                _cenario.Primeiro, DiaDaSemana.Segunda, new AlteracaoDeBip(false, false, null, true));
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, DiaDaSemana.Segunda, true);
            _cenario.Grade.DefinirCadeado(_cenario.Segundo, DiaDaSemana.Segunda, true);

            _cenario.Grade.RestaurarPadraoDoHorario(_cenario.Primeiro);
            _cenario.Configuracao.Alterar(configuracao => configuracao.ComPadraoGlobal(
                new ConfiguracaoBip(false, false, 10, "a.wav", "b.wav")));

            Assert.False(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).FinalLigado);
            Assert.False(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).PreFinalLigado);
            Assert.True(_cenario.Efetiva(_cenario.Segundo, DiaDaSemana.Segunda).FinalLigado);
            Assert.True(_cenario.Efetiva(_cenario.Segundo, DiaDaSemana.Segunda).PreFinalLigado);
            Assert.False(_cenario.Efetiva(_cenario.Segundo, DiaDaSemana.Terca).FinalLigado);
        }

        [Fact]
        public void AplicarEmTodosNaoEstendeNemEncerraOFinalTemporario()
        {
            _cenario.Grade.DefinirTodosOsBipsDaCelula(_cenario.Segundo, DiaDaSemana.Segunda, false);

            _cenario.Grade.ConfigurarPreFinal(_cenario.Primeiro, true, null, true);

            Assert.True(_cenario.Efetiva(_cenario.Segundo, DiaDaSemana.Segunda).PreFinalLigado);
            Assert.False(_cenario.Efetiva(_cenario.Segundo, DiaDaSemana.Segunda).FinalLigado);

            _cenario.IrPara(CenarioDeGrade.Segunda.AddDays(1));
            Assert.True(_cenario.Efetiva(_cenario.Segundo, DiaDaSemana.Segunda).FinalLigado);
        }
    }
}
