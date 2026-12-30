using System;
using PadelAlarm.Core.Domain;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests
{
    public class CadeadoEResetTests
    {
        private readonly CenarioDeGrade _cenario = new CenarioDeGrade();

        [Fact]
        public void SemCadeadoVoltaNaViradaDoDia()
        {
            _cenario.Grade.DefinirTodosOsBipsDaCelula(_cenario.Primeiro, DiaDaSemana.Segunda, false);

            _cenario.IrPara(CenarioDeGrade.Segunda.AddDays(1).AddSeconds(-1));
            Assert.False(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).FinalLigado);

            _cenario.IrPara(CenarioDeGrade.Segunda.AddDays(1));
            Assert.True(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).PreFinalLigado);
            Assert.True(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).FinalLigado);
            Assert.False(_cenario.Configuracao.Atual.Grade.ObterCelula(_cenario.Primeiro, DiaDaSemana.Segunda).PossuiAlteracao);
        }

        [Fact]
        public void ComCadeadoFechadoSobreviveAoReset()
        {
            _cenario.Grade.DefinirBipDaCelula(_cenario.Primeiro, DiaDaSemana.Segunda, TipoBip.PreFinal, false);
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, DiaDaSemana.Segunda, true);

            _cenario.IrPara(CenarioDeGrade.Segunda.AddYears(1));

            Assert.False(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).PreFinalLigado);
            Assert.True(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).FinalLigado);
        }

        [Fact]
        public void AlteracaoComCadeadoJaFechadoERecusadaEOQueEleGuardouPersiste()
        {
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, DiaDaSemana.Segunda, true);
            Assert.Throws<CelulaTravadaException>(() => _cenario.Grade.DefinirBipDaCelula(
                _cenario.Primeiro, DiaDaSemana.Segunda, TipoBip.Final, false));

            _cenario.IrPara(CenarioDeGrade.Segunda.AddDays(30));

            Assert.True(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).FinalLigado);
        }

        [Fact]
        public void AbrirOCadeadoReligaOsBips()
        {
            _cenario.Grade.DefinirTodosOsBipsDaCelula(_cenario.Primeiro, DiaDaSemana.Segunda, false);
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, DiaDaSemana.Segunda, true);

            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, DiaDaSemana.Segunda, false);

            Assert.True(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).PreFinalLigado);
            Assert.True(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).FinalLigado);
            Assert.False(_cenario.Grade.ObterEstadoDaCelula(_cenario.Primeiro, DiaDaSemana.Segunda).CadeadoFechado);
        }

        [Fact]
        public void AlteracaoEmOutroDiaValeAteAcabarAqueleDia()
        {
            _cenario.Grade.DesativarDia(DiaDaSemana.Quarta);

            _cenario.IrPara(CenarioDeGrade.Segunda.AddDays(2).AddHours(12));
            Assert.False(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Quarta).FinalLigado);

            _cenario.IrPara(CenarioDeGrade.Segunda.AddDays(3));
            Assert.True(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Quarta).FinalLigado);
        }

        [Fact]
        public void ResetFuncionaMesmoComOPcDesligadoNaMeiaNoite()
        {
            _cenario.Grade.DesativarDia(DiaDaSemana.Segunda);

            _cenario.Relogio.Agora = CenarioDeGrade.Segunda.AddDays(5);

            Assert.Equal(2, _cenario.Grade.AplicarReset().Alteradas);
            Assert.Equal(0, _cenario.Grade.AplicarReset().Alteradas);
        }

        [Fact]
        public void ResetSemNadaVencidoNaoGrava()
        {
            int gravacoes = _cenario.Repository.QuantidadeDeGravacoes;

            _cenario.Grade.AplicarReset();

            Assert.Equal(gravacoes, _cenario.Repository.QuantidadeDeGravacoes);
        }

        [Fact]
        public void ResetPreservaAConfiguracaoDoHorario()
        {
            _cenario.Grade.ConfigurarPreFinal(_cenario.Primeiro, false, 5, false);

            _cenario.IrPara(CenarioDeGrade.Segunda.AddDays(1));

            Assert.False(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).PreFinalLigado);
            Assert.Equal(5, _cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).MinutosPreFinal);
        }

        [Fact]
        public void AlteracaoGravadaComRelogioAdiantadoNaoFicaPresa()
        {
            _cenario.Relogio.Agora = CenarioDeGrade.Segunda.AddYears(4);
            _cenario.Grade.DefinirBipDaCelula(_cenario.Primeiro, DiaDaSemana.Segunda, TipoBip.Final, false);

            _cenario.IrPara(CenarioDeGrade.Segunda.AddDays(1));

            Assert.True(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).FinalLigado);
        }

        [Theory]
        [InlineData("22:45", "00:00", 0)]
        [InlineData("23:30", "00:45", 45)]
        public void HorarioQueAtravessaAMeiaNoiteSoVoltaDepoisDoFim(string inicio, string fim, int minutosDoFim)
        {
            int noturno = _cenario.Grade.AdicionarHorario(CenarioDeGrade.Hora(inicio), CenarioDeGrade.Hora(fim)).Id;
            _cenario.Grade.ReplicarParaSemana();
            _cenario.Grade.DefinirBipDaCelula(noturno, DiaDaSemana.Segunda, TipoBip.Final, false);
            DateTime momentoDoFim = CenarioDeGrade.Segunda.AddDays(1).AddMinutes(minutosDoFim);

            _cenario.IrPara(momentoDoFim.AddSeconds(1));
            Assert.Empty(_cenario.Grade.ObterBips(momentoDoFim.AddSeconds(-1), momentoDoFim.AddSeconds(1)));

            _cenario.IrPara(momentoDoFim.AddHours(1));
            Assert.True(_cenario.Efetiva(noturno, DiaDaSemana.Segunda).FinalLigado);
        }

        [Fact]
        public void AlteracaoDepoisDaMeiaNoiteNoHorarioDeOntemEmAndamentoValeSoParaEle()
        {
            int noturno = _cenario.Grade.AdicionarHorario(CenarioDeGrade.Hora("23:30"), CenarioDeGrade.Hora("00:45")).Id;
            _cenario.Grade.ReplicarParaSemana();
            DateTime terca = CenarioDeGrade.Segunda.AddDays(1);
            _cenario.IrPara(terca.AddMinutes(10));

            _cenario.Grade.DefinirTodosOsBipsDaCelula(noturno, DiaDaSemana.Segunda, false);

            Assert.Empty(_cenario.Grade.ObterBips(terca.AddMinutes(10), terca.AddMinutes(50)));
            Assert.Equal(2, _cenario.Grade.ObterBips(terca.AddDays(7).AddMinutes(10), terca.AddDays(7).AddMinutes(50)).Count);
        }
    }
}
