using System;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Telas;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests.Interface
{
    public class DialogosTests
    {
        private readonly CenarioDaInterface _cenario = new CenarioDaInterface();

        [Fact]
        public void CadastroSugereOProximoPeriodoEAvancaDepoisDeAdicionar()
        {
            ComDialogoDeHorario(null, dialogo =>
            {
                Assert.True(dialogo.PodeConfirmar);
                dialogo.Confirmar();
                dialogo.Confirmar();
            });

            Assert.Equal(
                new[] { "06:00-07:15", "07:15-08:30", "08:30-09:45", "09:45-11:00" },
                System.Linq.Enumerable.Select(
                    _cenario.Base.Configuracao.Atual.Grade.Horarios, horario => horario.ToString()));
        }

        [Fact]
        public void CadastroBloqueiaSobreposicaoEPeriodoVazio()
        {
            ComDialogoDeHorario(null, dialogo =>
            {
                dialogo.DefinirPeriodo(CenarioDeGrade.Hora("07:00"), CenarioDeGrade.Hora("08:00"));
                Assert.False(dialogo.PodeConfirmar);
                Assert.Contains("06:00-07:15", dialogo.Situacao);

                dialogo.DefinirPeriodo(CenarioDeGrade.Hora("10:00"), CenarioDeGrade.Hora("10:00"));
                Assert.False(dialogo.PodeConfirmar);
            });
        }

        [Fact]
        public void AlterarNaoConflitaComOProprioHorario()
        {
            Horario primeiro = _cenario.Base.Configuracao.Atual.Grade.ObterHorario(_cenario.Base.Primeiro);
            ComDialogoDeHorario(primeiro, dialogo =>
            {
                dialogo.DefinirPeriodo(CenarioDeGrade.Hora("06:15"), CenarioDeGrade.Hora("07:15"));
                Assert.True(dialogo.PodeConfirmar);
                dialogo.Confirmar();
            });

            Assert.Equal("06:15-07:15", Horario(_cenario.Base.Primeiro).ToString());
        }

        [Fact]
        public void HorarioDeUmDiaNaoMexeNoMoldeERecusaSobreposicao()
        {
            ThreadDeTela.Executar(() =>
            {
                using (DialogoDeHorario dialogo = new DialogoDeHorario(
                    _cenario.Base.Grade,
                    _cenario.Base.Configuracao,
                    _cenario.Mensageiro,
                    _cenario.Estado(DiaDaSemana.Terca).Horario,
                    DiaDaSemana.Terca))
                {
                    dialogo.DefinirPeriodo(CenarioDeGrade.Hora("06:00"), CenarioDeGrade.Hora("07:30"));
                    Assert.False(dialogo.PodeConfirmar);
                    Assert.Contains("de terça", dialogo.Situacao);

                    dialogo.DefinirPeriodo(CenarioDeGrade.Hora("06:15"), CenarioDeGrade.Hora("07:15"));
                    Assert.Contains("na terça", dialogo.Situacao);
                    dialogo.Confirmar();
                    Assert.True(dialogo.Gravou);
                }
            });

            Assert.Equal("06:15-07:15", _cenario.Estado(DiaDaSemana.Terca).Horario.ToString());
            Assert.Equal("06:00-07:15", _cenario.Estado(DiaDaSemana.Quarta).Horario.ToString());
        }

        private Horario Horario(int id)
        {
            return _cenario.Base.Configuracao.Atual.Grade.ObterHorario(id);
        }

        private void ComDialogoDeHorario(Horario horario, Action<DialogoDeHorario> acao)
        {
            ThreadDeTela.Executar(() =>
            {
                using (DialogoDeHorario dialogo = new DialogoDeHorario(
                    _cenario.Base.Grade, _cenario.Base.Configuracao, _cenario.Mensageiro, horario))
                {
                    acao(dialogo);
                }
            });
        }
    }
}
