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
        public void MudarSoOsMinutosEmTodosNaoReligaCelulaTravada()
        {
            _cenario.Base.Grade.DefinirCadeado(_cenario.Base.Segundo, DiaDaSemana.Terca, true);
            _cenario.Base.Grade.DefinirBipDaCelula(_cenario.Base.Segundo, DiaDaSemana.Terca, TipoBip.PreFinal, false);

            ComDialogoDoPreFinal(true, 15, true);

            Assert.Equal(15, Horario(_cenario.Base.Primeiro).MinutosPreFinal);
            Assert.Equal(15, Horario(_cenario.Base.Segundo).MinutosPreFinal);
            Assert.False(_cenario.Base.Efetiva(_cenario.Base.Segundo, DiaDaSemana.Terca).PreFinalLigado);
        }

        [Fact]
        public void DesligarEmTodosAlcancaCelulaTravada()
        {
            _cenario.Base.Grade.DefinirCadeado(_cenario.Base.Segundo, DiaDaSemana.Terca, true);
            _cenario.Base.Grade.DefinirBipDaCelula(_cenario.Base.Segundo, DiaDaSemana.Terca, TipoBip.PreFinal, true);

            ComDialogoDoPreFinal(false, 10, true);

            Assert.False(_cenario.Base.Efetiva(_cenario.Base.Segundo, DiaDaSemana.Terca).PreFinalLigado);
        }

        [Fact]
        public void SemAplicarEmTodosMudaSoOHorario()
        {
            ComDialogoDoPreFinal(true, 15, false);

            Assert.Equal(15, Horario(_cenario.Base.Primeiro).MinutosPreFinal);
            Assert.Null(Horario(_cenario.Base.Primeiro).PreFinalLigado);
            Assert.Null(Horario(_cenario.Base.Segundo).MinutosPreFinal);
        }

        [Fact]
        public void MinutosMaioresQueAOcupacaoMostramMensagem()
        {
            ComDialogoDoPreFinal(true, 75, false);

            string mensagem = Assert.Single(_cenario.Mensageiro.Mensagens);
            Assert.Contains("06:00-07:15", mensagem);
            Assert.DoesNotContain("\n", mensagem);
            Assert.Null(Horario(_cenario.Base.Primeiro).MinutosPreFinal);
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

        private void ComDialogoDoPreFinal(bool ligado, int minutos, bool aplicarEmTodos)
        {
            ThreadDeTela.Executar(() =>
            {
                using (DialogoDoPreFinal dialogo = new DialogoDoPreFinal(
                    _cenario.Base.Grade,
                    _cenario.Base.Configuracao,
                    _cenario.Base.Relogio,
                    _cenario.Mensageiro,
                    _cenario.Base.Primeiro))
                {
                    dialogo.Preencher(ligado, minutos, aplicarEmTodos);
                    dialogo.Salvar();
                }
            });
        }
    }
}
