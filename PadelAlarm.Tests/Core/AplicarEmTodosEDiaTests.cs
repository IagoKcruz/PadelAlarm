using System;
using System.Linq;
using PadelAlarm.Core.Domain;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests
{
    public class AplicarEmTodosEDiaTests
    {
        private readonly CenarioDeGrade _cenario = new CenarioDeGrade();

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void AplicarEmTodosPassaPorCimaDoCadeado(bool ligado)
        {
            _cenario.Grade.DefinirCadeado(_cenario.Segundo, DiaDaSemana.Sexta, true);
            _cenario.Grade.DefinirTodosOsBipsDaCelula(_cenario.Segundo, DiaDaSemana.Sexta, !ligado);

            _cenario.Grade.ConfigurarPreFinal(_cenario.Primeiro, ligado, 5, true);

            Assert.All(_cenario.Configuracao.Atual.Grade.Celulas, celula =>
            {
                ConfiguracaoBip efetiva = _cenario.Efetiva(celula.HorarioId, celula.Dia);
                Assert.Equal(ligado, efetiva.PreFinalLigado);
                Assert.Equal(5, efetiva.MinutosPreFinal);
            });
            CelulaGrade travada = _cenario.Configuracao.Atual.Grade.ObterCelula(_cenario.Segundo, DiaDaSemana.Sexta);
            Assert.True(travada.CadeadoFechado);
            Assert.Equal(!ligado, travada.FinalLigado);
        }

        [Fact]
        public void AplicarSoAMinutagemNaoReligaBipDesligado()
        {
            _cenario.Grade.DefinirCadeado(_cenario.Segundo, DiaDaSemana.Sexta, true);
            _cenario.Grade.DefinirBipDaCelula(_cenario.Segundo, DiaDaSemana.Sexta, TipoBip.PreFinal, false);

            _cenario.Grade.ConfigurarPreFinal(_cenario.Primeiro, null, 5, true);

            Assert.False(_cenario.Efetiva(_cenario.Segundo, DiaDaSemana.Sexta).PreFinalLigado);
            Assert.Equal(5, _cenario.Efetiva(_cenario.Segundo, DiaDaSemana.Sexta).MinutosPreFinal);
        }

        [Fact]
        public void SemAplicarEmTodosSoMudaOProprioHorario()
        {
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, DiaDaSemana.Sexta, true);
            _cenario.Grade.DefinirBipDaCelula(_cenario.Primeiro, DiaDaSemana.Sexta, TipoBip.PreFinal, true);

            _cenario.Grade.ConfigurarPreFinal(_cenario.Primeiro, false, 5, false);

            Assert.False(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).PreFinalLigado);
            Assert.True(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Sexta).PreFinalLigado);
            Assert.True(_cenario.Efetiva(_cenario.Segundo, DiaDaSemana.Segunda).PreFinalLigado);
            Assert.Equal(10, _cenario.Efetiva(_cenario.Segundo, DiaDaSemana.Segunda).MinutosPreFinal);
        }

        [Fact]
        public void RestaurarPadraoVoltaAHerdarDoGlobal()
        {
            _cenario.Grade.ConfigurarPreFinal(_cenario.Primeiro, false, 5, false);

            _cenario.Grade.RestaurarPadraoDoHorario(_cenario.Primeiro);

            Assert.True(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).PreFinalLigado);
            Assert.Equal(10, _cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).MinutosPreFinal);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void MinutagemMaiorQueOHorarioERecusadaSemMudarNada(bool aplicarEmTodos)
        {
            ConfiguracaoDoApp anterior = _cenario.Configuracao.Atual;

            Assert.Throws<MinutosNaoCabemException>(
                () => _cenario.Grade.ConfigurarPreFinal(_cenario.Primeiro, null, 75, aplicarEmTodos));

            Assert.Same(anterior, _cenario.Configuracao.Atual);
        }

        [Fact]
        public void DesativarEReativarDiaRespeitamOCadeado()
        {
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, DiaDaSemana.Segunda, true);

            Assert.Equal(1, _cenario.Grade.DesativarDia(DiaDaSemana.Segunda));
            Assert.True(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).FinalLigado);
            Assert.False(_cenario.Efetiva(_cenario.Segundo, DiaDaSemana.Segunda).FinalLigado);
            Assert.True(_cenario.Efetiva(_cenario.Segundo, DiaDaSemana.Terca).FinalLigado);

            Assert.Equal(1, _cenario.Grade.ReativarDia(DiaDaSemana.Segunda));
            Assert.True(_cenario.Efetiva(_cenario.Segundo, DiaDaSemana.Segunda).FinalLigado);
        }

        [Fact]
        public void RemarcarOBipDesfazAAlteracaoTemporaria()
        {
            _cenario.Grade.DefinirBipDaCelula(_cenario.Primeiro, DiaDaSemana.Segunda, TipoBip.PreFinal, false);
            _cenario.Grade.DefinirBipDaCelula(_cenario.Primeiro, DiaDaSemana.Segunda, TipoBip.PreFinal, true);

            Assert.DoesNotContain(_cenario.Configuracao.Atual.Grade.Celulas, celula => celula.PossuiAlteracao);
        }
    }
}
