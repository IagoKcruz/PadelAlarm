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
        public void PrimeiroEscopoMudaALinhaMenosATravada()
        {
            _cenario.Base.Grade.DefinirCadeado(_cenario.Base.Primeiro, DiaDaSemana.Sexta, true);

            Salvar(false, true, 10, true, false);

            Assert.All(
                Calendario.DiasDaSemana,
                dia => Assert.Equal(dia == DiaDaSemana.Sexta, Efetiva(_cenario.Base.Primeiro, dia).FinalLigado));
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
        public void MudarSoOsMinutosEmTodosNaoReligaBipDesligado()
        {
            _cenario.Base.Grade.DefinirTodosOsBipsDaCelula(_cenario.Base.Segundo, DiaDaSemana.Sexta, false);

            Salvar(true, true, 15, false, true);

            ConfiguracaoBip desligada = Efetiva(_cenario.Base.Segundo, DiaDaSemana.Sexta);
            Assert.Equal(15, desligada.MinutosPreFinal);
            Assert.False(desligada.PreFinalLigado);
            Assert.False(desligada.FinalLigado);
        }

        [Fact]
        public void EscopoSemMudancaCopiaACelulaInteiraMenosNaTravada()
        {
            _cenario.Base.Grade.DefinirTodosOsBipsDaCelula(_cenario.Base.Segundo, DiaDaSemana.Sexta, false);
            _cenario.Base.Grade.DefinirTodosOsBipsDaCelula(_cenario.Base.Segundo, DiaDaSemana.Quinta, false);
            _cenario.Base.Grade.DefinirCadeado(_cenario.Base.Segundo, DiaDaSemana.Quinta, true);

            Salvar(true, true, 10, false, true);

            Assert.True(Efetiva(_cenario.Base.Segundo, DiaDaSemana.Sexta).FinalLigado);
            Assert.True(Efetiva(_cenario.Base.Segundo, DiaDaSemana.Sexta).PreFinalLigado);
            Assert.False(Efetiva(_cenario.Base.Segundo, DiaDaSemana.Quinta).FinalLigado);
        }

        [Theory]
        [InlineData(0, "domingo.", null)]
        [InlineData(1, "domingo. 1 célula travada não será alterada.", "1 célula travada não mudou.")]
        [InlineData(3, "domingo. 3 células travadas não serão alteradas.", "3 células travadas não mudaram.")]
        [InlineData(7, "domingo. Nada será alterado: todas as células estão com o cadeado fechado.", null)]
        public void ContagemDasTravadasApareceAntesDeSalvarEBateComAsPuladas(
            int travadas,
            string fimDoResumo,
            string fimDoResultado)
        {
            foreach (DiaDaSemana dia in Calendario.DiasDaSemana.Take(travadas))
            {
                _cenario.Base.Grade.DefinirCadeado(_cenario.Base.Primeiro, dia, true);
            }

            int gravacoes = _cenario.Base.Repository.QuantidadeDeGravacoes;
            bool tudoTravado = travadas == Calendario.DiasDaSemana.Count;
            ComDialogo(dialogo =>
            {
                dialogo.Preencher(false, true, 10, true, false);
                Assert.EndsWith(fimDoResumo, dialogo.Resumo);
                dialogo.Salvar();
                Assert.Equal(!tudoTravado, dialogo.Gravou);
                if (fimDoResultado != null)
                {
                    Assert.EndsWith(fimDoResultado, dialogo.OndeAplicou);
                }
            });

            Assert.Equal(
                travadas,
                Calendario.DiasDaSemana.Count(dia => Efetiva(_cenario.Base.Primeiro, dia).FinalLigado));
            Assert.Equal(gravacoes + (tudoTravado ? 0 : 1), _cenario.Base.Repository.QuantidadeDeGravacoes);
            Assert.Equal(tudoTravado ? 1 : 0, _cenario.Mensageiro.Mensagens.Count);
        }

        [Fact]
        public void SoNaCelulaTravadaAvisaENaoGrava()
        {
            _cenario.Base.Grade.DefinirCadeado(_cenario.Base.Primeiro, DiaDaSemana.Terca, true);
            ComDialogo(dialogo =>
            {
                dialogo.Preencher(false, true, 10, false, false);
                Assert.Contains("O cadeado está fechado", dialogo.Resumo);
                dialogo.Salvar();
                Assert.False(dialogo.Gravou);
            });

            Assert.Equal(
                "Nada mudou: o horário 06:00-07:15 está com o cadeado fechado na terça. "
                    + "Abra o cadeado antes e tente de novo.",
                Assert.Single(_cenario.Mensageiro.Mensagens));
            Assert.True(Efetiva(_cenario.Base.Primeiro, DiaDaSemana.Terca).FinalLigado);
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
                Assert.Contains("06:00-07:15, de segunda a domingo.", dialogo.Resumo);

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
