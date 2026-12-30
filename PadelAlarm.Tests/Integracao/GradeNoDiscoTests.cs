using System;
using System.Globalization;
using System.IO;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests.Integracao
{
    /// <summary>GradeService sobre o config.json de verdade.</summary>
    public sealed class GradeNoDiscoTests : IDisposable
    {
        private static readonly DateTime Segunda = CenarioDeGrade.Segunda;

        private readonly AppIntegrado _app = new AppIntegrado();
        private readonly int _primeiro;
        private readonly int _segundo;

        public GradeNoDiscoTests()
        {
            _primeiro = _app.CadastrarHorario("06:00", "07:15");
            _segundo = _app.CadastrarHorario("07:15", "08:30");
        }

        public void Dispose()
        {
            _app.Dispose();
        }

        [Fact]
        public void CadastroEOsTresNiveisSobrevivemAoReinicio()
        {
            _app.Configuracao.Alterar(atual => atual.ComPadraoGlobal(new ConfiguracaoBip(true, true, 12, "a.wav", "b.wav")));
            _app.Grade.ConfigurarPreFinal(_segundo, false, 5, false);
            _app.Grade.DefinirBipDaCelula(_segundo, DiaDaSemana.Segunda, TipoBip.PreFinal, true);

            _app.Reabrir(Segunda.AddHours(6));

            Assert.Equal(14, _app.Configuracao.Atual.Grade.Celulas.Count);
            Assert.Equal(12, _app.Efetiva(_primeiro, DiaDaSemana.Segunda).MinutosPreFinal);
            Assert.True(_app.Efetiva(_segundo, DiaDaSemana.Segunda).PreFinalLigado);
            Assert.False(_app.Efetiva(_segundo, DiaDaSemana.Terca).PreFinalLigado);
            Assert.Equal(5, _app.Efetiva(_segundo, DiaDaSemana.Terca).MinutosPreFinal);
            Assert.Equal("b.wav", _app.Efetiva(_segundo, DiaDaSemana.Terca).SomFinal);
        }

        [Fact]
        public void TemporariaSobreviveAoReinicioNoMesmoDiaEVenceComOAppFechadoNaVirada()
        {
            _app.Grade.DefinirTodosOsBipsDaCelula(_primeiro, DiaDaSemana.Segunda, false);

            _app.Reabrir(Segunda.AddDays(1).AddSeconds(-1));
            Assert.Equal(0, _app.Grade.AplicarReset().Alteradas);
            Assert.False(_app.Efetiva(_primeiro, DiaDaSemana.Segunda).FinalLigado);

            _app.Reabrir(Segunda.AddDays(1).AddHours(6));
            Assert.True(_app.Efetiva(_primeiro, DiaDaSemana.Segunda).FinalLigado);
            Assert.Equal(1, _app.Grade.AplicarReset().Alteradas);
            Assert.False(_app.CelulaNoDisco(_primeiro, DiaDaSemana.Segunda).PossuiAlteracao);
        }

        [Fact]
        public void CadeadoSobreviveAReiniciosEResetsAteSerAberto()
        {
            _app.Grade.DefinirBipDaCelula(_primeiro, DiaDaSemana.Segunda, TipoBip.PreFinal, false);
            _app.Grade.DefinirCadeado(_primeiro, DiaDaSemana.Segunda, true);

            foreach (int dias in new[] { 1, 7, 40 })
            {
                _app.Reabrir(Segunda.AddDays(dias));
                Assert.Equal(0, _app.Grade.AplicarReset().Alteradas);
                Assert.False(_app.Efetiva(_primeiro, DiaDaSemana.Segunda).PreFinalLigado);
                Assert.True(_app.Efetiva(_primeiro, DiaDaSemana.Segunda).FinalLigado);
            }

            _app.Grade.DefinirCadeado(_primeiro, DiaDaSemana.Segunda, false);
            _app.Reabrir(Segunda.AddDays(41));
            Assert.True(_app.Efetiva(_primeiro, DiaDaSemana.Segunda).PreFinalLigado);
            Assert.False(_app.Grade.ObterEstadoDaCelula(_primeiro, DiaDaSemana.Segunda).CadeadoFechado);
        }

        [Fact]
        public void CelulaTravadaPuladaNoAplicarEmTodosContinuaIgualDepoisDeReabrir()
        {
            _app.Grade.DefinirTodosOsBipsDaCelula(_segundo, DiaDaSemana.Quarta, false);
            _app.Grade.DefinirCadeado(_segundo, DiaDaSemana.Quarta, true);

            _app.Grade.ConfigurarPreFinal(_primeiro, true, 8, true);
            _app.Reabrir(Segunda.AddDays(9));
            _app.Grade.AplicarReset();

            Assert.True(_app.Grade.ObterEstadoDaCelula(_segundo, DiaDaSemana.Quarta).CadeadoFechado);
            Assert.False(_app.Efetiva(_segundo, DiaDaSemana.Quarta).PreFinalLigado);
            Assert.Equal(10, _app.Efetiva(_segundo, DiaDaSemana.Quarta).MinutosPreFinal);
            Assert.Equal(8, _app.Efetiva(_segundo, DiaDaSemana.Quinta).MinutosPreFinal);
            Assert.False(_app.Efetiva(_segundo, DiaDaSemana.Quarta).FinalLigado);
        }

        [Theory]
        [InlineData(false, false, 1)]
        [InlineData(true, false, 6)]
        [InlineData(false, true, 12)]
        public void CadaEscopoDoDialogoSobreviveAoReinicio(bool todosOsDias, bool todaAGrade, int celulasAlteradas)
        {
            _app.Grade.DefinirCadeado(_primeiro, DiaDaSemana.Quinta, true);
            _app.Grade.DefinirCadeado(_segundo, DiaDaSemana.Sexta, true);

            _app.Grade.AplicarBip(
                _primeiro, DiaDaSemana.Quarta, new AlteracaoDeBip(true, false, 5, todosOsDias, todaAGrade));
            if (!todosOsDias && !todaAGrade)
            {
                // Sem escopo a alteracao e temporaria: so o cadeado, fechado depois, a mantem.
                _app.Grade.DefinirCadeado(_primeiro, DiaDaSemana.Quarta, true);
            }

            _app.Reabrir(Segunda.AddDays(9));
            _app.Grade.AplicarReset();

            ConfiguracaoBip[] efetivas = _app.Configuracao.Atual.Grade.Celulas
                .Select(celula => _app.Efetiva(celula.HorarioId, celula.Dia))
                .ToArray();
            Assert.Equal(celulasAlteradas, efetivas.Count(efetiva => !efetiva.PreFinalLigado));
            Assert.Equal(celulasAlteradas, efetivas.Count(efetiva => efetiva.MinutosPreFinal == 5));
            Assert.All(efetivas, efetiva => Assert.True(efetiva.FinalLigado));
            Assert.False(_app.Efetiva(_primeiro, DiaDaSemana.Quarta).PreFinalLigado);
            Assert.True(_app.Efetiva(_primeiro, DiaDaSemana.Quinta).PreFinalLigado);
            Assert.True(_app.Efetiva(_segundo, DiaDaSemana.Sexta).PreFinalLigado);
        }

        [Fact]
        public void HorarioProprioDoDiaSobreviveAoReinicioEAViradaETocaNaHoraDele()
        {
            _app.Grade.AlterarHorarioNoDia(
                _primeiro, DiaDaSemana.Segunda, CenarioDeGrade.Hora("10:00"), CenarioDeGrade.Hora("11:15"));
            DateTime proxima = Segunda.AddDays(7);

            _app.Reabrir(proxima);
            _app.Grade.AplicarReset();

            Assert.Equal(new[] { "08:20", "08:30", "11:05", "11:15" }, HorasDosBips(proxima));
            Assert.Equal(new[] { "07:05", "07:15", "08:20", "08:30" }, HorasDosBips(proxima.AddDays(1)));

            _app.Grade.VoltarAoMolde(_primeiro, DiaDaSemana.Segunda);
            _app.Reabrir(proxima);
            Assert.Equal(new[] { "07:05", "07:15", "08:20", "08:30" }, HorasDosBips(proxima));
        }

        [Fact]
        public void HorarioDeDomingoEmAndamentoContinuaDesligadoAoReabrirNaSegunda()
        {
            DateTime domingo = Segunda.AddDays(6);
            int noturno = _app.CadastrarHorario("23:30", "00:45");
            _app.Reabrir(domingo.AddHours(22));
            _app.Grade.DefinirTodosOsBipsDaCelula(noturno, DiaDaSemana.Domingo, false);

            _app.Reabrir(domingo.AddDays(1).AddMinutes(10));
            Assert.Equal(0, _app.Grade.AplicarReset().Alteradas);
            Assert.Empty(_app.Grade.ObterBips(domingo.AddDays(1), domingo.AddDays(1).AddHours(1)));

            _app.Reabrir(domingo.AddDays(1).AddHours(1));
            Assert.Equal(1, _app.Grade.AplicarReset().Alteradas);
        }

        [Fact]
        public void AlteracaoRecusadaNaoTocaNoArquivo()
        {
            byte[] anterior = File.ReadAllBytes(_app.Pasta.Config);

            Assert.Throws<HorarioSobrepostoException>(() => _app.CadastrarHorario("08:00", "09:15"));

            Assert.Equal(anterior, File.ReadAllBytes(_app.Pasta.Config));
        }

        [Fact]
        public void ArquivoPresoRecusaAAlteracaoEMemoriaEDiscoContinuamIguais()
        {
            using (File.Open(_app.Pasta.Config, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                Assert.ThrowsAny<Exception>(() => _app.Grade.DesativarDia(DiaDaSemana.Segunda));
            }

            Assert.True(_app.Efetiva(_primeiro, DiaDaSemana.Segunda).FinalLigado);
            Assert.False(_app.CelulaNoDisco(_primeiro, DiaDaSemana.Segunda).PossuiAlteracao);

            _app.Grade.DesativarDia(DiaDaSemana.Segunda);
            Assert.True(_app.CelulaNoDisco(_primeiro, DiaDaSemana.Segunda).PossuiAlteracao);
        }

        [Fact]
        public void ConfigCorrompidoEntreAberturasVaiParaOLogRealEPermiteRecadastrar()
        {
            _app.Fechar();
            File.WriteAllText(_app.Pasta.Config, "{ \"versao\": 1,");

            _app.Reabrir(Segunda.AddHours(6));
            Assert.Empty(_app.Configuracao.Atual.Grade.Horarios);
            Assert.True(File.Exists(_app.Pasta.Config + ".bak"));
            Assert.All(_app.ResumoDoLog(Segunda), linha => Assert.Equal("06:00:00  FALHA", linha));
            Assert.NotEmpty(_app.ResumoDoLog(Segunda));

            _app.CadastrarHorario("06:00", "07:15");
            _app.Reabrir(Segunda.AddHours(6));
            Assert.Equal("06:00-07:15", _app.Configuracao.Atual.Grade.Horarios.Single().ToString());
        }

        private string[] HorasDosBips(DateTime dia)
        {
            return _app.Grade.ObterBips(dia, dia.AddDays(1))
                .Select(bip => bip.Momento.ToString("HH:mm", CultureInfo.InvariantCulture))
                .ToArray();
        }
    }
}
