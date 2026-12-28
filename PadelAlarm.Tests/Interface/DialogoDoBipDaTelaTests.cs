using System;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Telas;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests.Interface
{
    public class DialogoDoBipDaTelaTests
    {
        private readonly CenarioDaInterface _cenario = new CenarioDaInterface();

        [Fact]
        public void TituloDizODiaEOHorarioEfetivo()
        {
            _cenario.Base.Grade.AlterarHorarioNoDia(
                _cenario.Base.Primeiro, DiaDaSemana.Terca, CenarioDeGrade.Hora("06:15"), CenarioDeGrade.Hora("07:15"));
            ComDialogo(dialogo => Assert.Equal("Bips de Terça, 06:15-07:15", dialogo.Text));
        }

        [Fact]
        public void SemEscopoMudaSoACelula()
        {
            Salvar(true, false, 15, false, false);

            ConfiguracaoBip terca = Efetiva(_cenario.Base.Primeiro, DiaDaSemana.Terca);
            Assert.True(terca.FinalLigado);
            Assert.False(terca.PreFinalLigado);
            Assert.Equal(15, terca.MinutosPreFinal);
            Assert.Equal(13, ContarPadrao());
        }

        [Fact]
        public void PrimeiroEscopoMudaALinhaInclusiveTravada()
        {
            _cenario.Base.Grade.DefinirCadeado(_cenario.Base.Primeiro, DiaDaSemana.Sexta, true);

            Salvar(false, true, 10, true, false);

            Assert.All(
                Calendario.DiasDaSemana, dia => Assert.False(Efetiva(_cenario.Base.Primeiro, dia).FinalLigado));
            Assert.All(Calendario.DiasDaSemana, dia => Assert.True(Efetiva(_cenario.Base.Segundo, dia).FinalLigado));
            Assert.True(_cenario.Estado(DiaDaSemana.Sexta).CadeadoFechado);
        }

        [Fact]
        public void SegundoEscopoMandaNoPrimeiro()
        {
            ComDialogo(dialogo =>
            {
                dialogo.Preencher(false, true, 10, false, true);
                Assert.False(dialogo.PrimeiroEscopoDisponivel);
                dialogo.Salvar();
            });

            Assert.All(Calendario.DiasDaSemana, dia => Assert.False(Efetiva(_cenario.Base.Segundo, dia).FinalLigado));
        }

        [Fact]
        public void MudarSoOsMinutosEmTodosNaoReligaCelulaTravada()
        {
            _cenario.Base.Grade.DefinirCadeado(_cenario.Base.Segundo, DiaDaSemana.Sexta, true);
            _cenario.Base.Grade.DefinirTodosOsBipsDaCelula(_cenario.Base.Segundo, DiaDaSemana.Sexta, false);

            Salvar(true, true, 15, false, true);

            ConfiguracaoBip travada = Efetiva(_cenario.Base.Segundo, DiaDaSemana.Sexta);
            Assert.Equal(15, travada.MinutosPreFinal);
            Assert.False(travada.PreFinalLigado);
            Assert.False(travada.FinalLigado);
        }

        [Fact]
        public void EscopoSemMudancaCopiaACelulaInteira()
        {
            _cenario.Base.Grade.DefinirCadeado(_cenario.Base.Segundo, DiaDaSemana.Sexta, true);
            _cenario.Base.Grade.DefinirTodosOsBipsDaCelula(_cenario.Base.Segundo, DiaDaSemana.Sexta, false);

            Salvar(true, true, 10, false, true);

            Assert.True(Efetiva(_cenario.Base.Segundo, DiaDaSemana.Sexta).FinalLigado);
            Assert.True(Efetiva(_cenario.Base.Segundo, DiaDaSemana.Sexta).PreFinalLigado);
        }

        [Fact]
        public void SemMudancaNemEscopoNaoGrava()
        {
            int gravacoes = _cenario.Base.Repository.QuantidadeDeGravacoes;
            Salvar(true, true, 10, false, false);
            Assert.Equal(gravacoes, _cenario.Base.Repository.QuantidadeDeGravacoes);
        }

        [Fact]
        public void MinutosQueNaoCabemMostramMensagem()
        {
            Salvar(true, true, 75, false, false);

            string mensagem = Assert.Single(_cenario.Mensageiro.Mensagens);
            Assert.Contains("06:00-07:15", mensagem);
            Assert.DoesNotContain("\n", mensagem);
            Assert.Equal(10, Efetiva(_cenario.Base.Primeiro, DiaDaSemana.Terca).MinutosPreFinal);
        }

        [Fact]
        public void ResumoAcompanhaAsEscolhas()
        {
            ComDialogo(dialogo =>
            {
                Assert.Contains("Nada foi mudado", dialogo.Resumo);

                dialogo.Preencher(true, true, 15, false, false);
                Assert.Contains("15 minutos", dialogo.Resumo);
                Assert.DoesNotContain("bip final", dialogo.Resumo);
                Assert.Contains("só na terça", dialogo.Resumo);

                dialogo.Preencher(true, true, 15, true, false);
                Assert.Contains("06:00-07:15, de segunda a domingo, inclusive nas células com cadeado", dialogo.Resumo);

                dialogo.Preencher(true, true, 10, false, true);
                Assert.Contains("bip final ligado, bip pré-final ligado e pré-final 10 minutos", dialogo.Resumo);
                Assert.Contains("TODOS os horários", dialogo.Resumo);
            });
        }

        [Fact]
        public void MontadorMandaSoOQueMudou()
        {
            AlteracaoDeBip alteracao =
                MontadorDeAlteracaoDeBip.Criar(new ConfiguracaoBip(preFinalLigado: false), true, true, 10, true, false);

            Assert.Null(alteracao.FinalLigado);
            Assert.True(alteracao.PreFinalLigado);
            Assert.Null(alteracao.MinutosPreFinal);
        }

        private int ContarPadrao()
        {
            return new[] { _cenario.Base.Primeiro, _cenario.Base.Segundo }
                .SelectMany(id => Calendario.DiasDaSemana.Select(dia => Efetiva(id, dia)))
                .Count(efetiva => efetiva.FinalLigado && efetiva.PreFinalLigado && efetiva.MinutosPreFinal == 10);
        }

        private ConfiguracaoBip Efetiva(int horarioId, DiaDaSemana dia)
        {
            return _cenario.Base.Efetiva(horarioId, dia);
        }

        private void Salvar(bool finalLigado, bool preFinalLigado, int minutos, bool todosOsDias, bool todaAGrade)
        {
            ComDialogo(dialogo =>
            {
                dialogo.Preencher(finalLigado, preFinalLigado, minutos, todosOsDias, todaAGrade);
                dialogo.Salvar();
            });
        }

        private void ComDialogo(Action<DialogoDoBip> acao)
        {
            ThreadDeTela.Executar(() =>
            {
                using (DialogoDoBip dialogo = new DialogoDoBip(
                    _cenario.Base.Grade,
                    _cenario.Base.Configuracao,
                    _cenario.Mensageiro,
                    _cenario.Base.Primeiro,
                    DiaDaSemana.Terca))
                {
                    acao(dialogo);
                }
            });
        }
    }
}
