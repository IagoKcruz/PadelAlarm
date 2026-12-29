using System;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests
{
    public class DialogoDoBipTests
    {
        private const DiaDaSemana Origem = DiaDaSemana.Quarta;

        private readonly CenarioDeGrade _cenario = new CenarioDeGrade();

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        [InlineData(true, true)]
        public void CadaEscopoAlteraExatamenteOSeuConjuntoInclusiveTravadas(bool todosOsDias, bool todaAGrade)
        {
            Travar(_cenario.Primeiro, DiaDaSemana.Sexta);
            Travar(_cenario.Segundo, DiaDaSemana.Sexta);

            _cenario.Grade.AplicarBip(
                _cenario.Primeiro, Origem, new AlteracaoDeBip(false, false, 5, todosOsDias, todaAGrade));

            Assert.All(_cenario.Configuracao.Atual.Grade.Celulas, celula =>
            {
                bool noEscopo = todaAGrade
                    || (celula.HorarioId == _cenario.Primeiro && (todosOsDias || celula.Dia == Origem));
                ConfiguracaoBip efetiva = _cenario.Efetiva(celula.HorarioId, celula.Dia);
                Assert.Equal(!noEscopo, efetiva.FinalLigado);
                Assert.Equal(!noEscopo, efetiva.PreFinalLigado);
                Assert.Equal(noEscopo ? 5 : 10, efetiva.MinutosPreFinal);
                Assert.Equal(celula.Dia == DiaDaSemana.Sexta, celula.CadeadoFechado);
            });
        }

        /// <summary>Compara o que esta guardado, e nao so o efeito: a sobra errada so apareceria dias depois.</summary>
        [Theory]
        [InlineData(false, false, 13)]
        [InlineData(true, false, 7)]
        [InlineData(false, true, 0)]
        public void ForaDoEscopoOQueEstaGuardadoFicaIdentico(
            bool todosOsDias,
            bool todaAGrade,
            int celulasForaDoEscopo)
        {
            foreach (int horarioId in new[] { _cenario.Primeiro, _cenario.Segundo })
            {
                Travar(horarioId, DiaDaSemana.Sexta);
                _cenario.Grade.DefinirTodosOsBipsDaCelula(horarioId, DiaDaSemana.Sexta, false);
                _cenario.Grade.DefinirBipDaCelula(horarioId, DiaDaSemana.Quinta, TipoBip.Final, false);
                _cenario.Grade.AplicarBip(horarioId, DiaDaSemana.Terca, new AlteracaoDeBip(minutosPreFinal: 20));
            }

            string[] antes = DescreverForaDoEscopo(todosOsDias, todaAGrade);

            _cenario.Grade.AplicarBip(
                _cenario.Primeiro, Origem, new AlteracaoDeBip(true, false, 5, todosOsDias, todaAGrade));

            Assert.Equal(celulasForaDoEscopo, antes.Length);
            Assert.Equal(antes, DescreverForaDoEscopo(todosOsDias, todaAGrade));
            Assert.False(_cenario.Efetiva(_cenario.Primeiro, Origem).PreFinalLigado);
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        public void OrigemTravadaMudaEmCadaEscopoEContinuaTravada(bool todosOsDias, bool todaAGrade)
        {
            Travar(_cenario.Primeiro, Origem);
            _cenario.Grade.DefinirTodosOsBipsDaCelula(_cenario.Primeiro, Origem, false);

            _cenario.Grade.AplicarBip(
                _cenario.Primeiro, Origem, new AlteracaoDeBip(true, false, 5, todosOsDias, todaAGrade));
            _cenario.IrPara(CenarioDeGrade.Segunda.AddDays(9));

            EstadoDaCelula estado = _cenario.Grade.ObterEstadoDaCelula(_cenario.Primeiro, Origem);
            Assert.True(estado.CadeadoFechado);
            Assert.True(estado.Configuracao.FinalLigado);
            Assert.False(estado.Configuracao.PreFinalLigado);
            Assert.Equal(5, estado.Configuracao.MinutosPreFinal);
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        public void OsDoisTogglesSaoIndependentes(bool todosOsDias, bool todaAGrade)
        {
            _cenario.Grade.AplicarBip(
                _cenario.Primeiro, Origem, new AlteracaoDeBip(true, false, 10, todosOsDias, todaAGrade));
            Assert.True(_cenario.Efetiva(_cenario.Primeiro, Origem).FinalLigado);
            Assert.False(_cenario.Efetiva(_cenario.Primeiro, Origem).PreFinalLigado);

            _cenario.Grade.AplicarBip(
                _cenario.Primeiro, Origem, new AlteracaoDeBip(false, true, 10, todosOsDias, todaAGrade));
            Assert.False(_cenario.Efetiva(_cenario.Primeiro, Origem).FinalLigado);
            Assert.True(_cenario.Efetiva(_cenario.Primeiro, Origem).PreFinalLigado);
        }

        [Fact]
        public void SemEscopoOsBipsVoltamNaViradaEOsMinutosFicam()
        {
            _cenario.Grade.AplicarBip(_cenario.Primeiro, Origem, new AlteracaoDeBip(false, false, 5));

            _cenario.IrPara(CenarioDeGrade.Segunda.AddDays(3));

            ConfiguracaoBip efetiva = _cenario.Efetiva(_cenario.Primeiro, Origem);
            Assert.True(efetiva.FinalLigado);
            Assert.True(efetiva.PreFinalLigado);
            Assert.Equal(5, efetiva.MinutosPreFinal);
        }

        [Fact]
        public void SemEscopoNaCelulaTravadaTudoPersiste()
        {
            Travar(_cenario.Primeiro, Origem);
            _cenario.Grade.AplicarBip(_cenario.Primeiro, Origem, new AlteracaoDeBip(true, false, 5));

            _cenario.IrPara(CenarioDeGrade.Segunda.AddDays(30));

            Assert.True(_cenario.Efetiva(_cenario.Primeiro, Origem).FinalLigado);
            Assert.False(_cenario.Efetiva(_cenario.Primeiro, Origem).PreFinalLigado);
        }

        [Theory]
        [InlineData(true, false)]
        [InlineData(false, true)]
        public void EscopoEPermanente(bool todosOsDias, bool todaAGrade)
        {
            _cenario.Grade.AplicarBip(
                _cenario.Primeiro, Origem, new AlteracaoDeBip(false, false, 5, todosOsDias, todaAGrade));

            _cenario.IrPara(CenarioDeGrade.Segunda.AddDays(30));

            Assert.All(Calendario.DiasDaSemana, dia =>
            {
                Assert.False(_cenario.Efetiva(_cenario.Primeiro, dia).FinalLigado);
                Assert.False(_cenario.Efetiva(_cenario.Primeiro, dia).PreFinalLigado);
            });
        }

        [Fact]
        public void EscopoReligaATravadaETiraOsMinutosPropriosMasMantemOPeriodoDoDia()
        {
            Travar(_cenario.Primeiro, DiaDaSemana.Sexta);
            _cenario.Grade.DefinirTodosOsBipsDaCelula(_cenario.Primeiro, DiaDaSemana.Sexta, false);
            _cenario.Grade.AlterarHorarioNoDia(
                _cenario.Primeiro, DiaDaSemana.Sexta, CenarioDeGrade.Hora("10:00"), CenarioDeGrade.Hora("11:15"));
            _cenario.Grade.AplicarBip(_cenario.Primeiro, DiaDaSemana.Sexta, new AlteracaoDeBip(minutosPreFinal: 20));
            _cenario.Grade.AplicarBip(_cenario.Primeiro, DiaDaSemana.Sabado, new AlteracaoDeBip(minutosPreFinal: 20));

            _cenario.Grade.AplicarBip(_cenario.Segundo, Origem, new AlteracaoDeBip(true, true, 5, false, true));

            EstadoDaCelula sexta = _cenario.Grade.ObterEstadoDaCelula(_cenario.Primeiro, DiaDaSemana.Sexta);
            Assert.True(sexta.CadeadoFechado);
            Assert.True(sexta.Configuracao.FinalLigado);
            Assert.True(sexta.Configuracao.PreFinalLigado);
            Assert.Equal(5, sexta.Configuracao.MinutosPreFinal);
            Assert.Equal("10:00-11:15", sexta.Horario.ToString());
            Assert.False(_cenario.Grade.ObterEstadoDaCelula(_cenario.Primeiro, DiaDaSemana.Sabado).DifereDoMolde);
        }

        [Fact]
        public void CampoNuloNaoReligaATravada()
        {
            Travar(_cenario.Segundo, DiaDaSemana.Sexta);
            _cenario.Grade.DefinirTodosOsBipsDaCelula(_cenario.Segundo, DiaDaSemana.Sexta, false);

            _cenario.Grade.AplicarBip(
                _cenario.Primeiro, Origem, new AlteracaoDeBip(minutosPreFinal: 5, aplicarEmTodaAGrade: true));

            ConfiguracaoBip travada = _cenario.Efetiva(_cenario.Segundo, DiaDaSemana.Sexta);
            Assert.False(travada.FinalLigado);
            Assert.False(travada.PreFinalLigado);
            Assert.Equal(5, travada.MinutosPreFinal);
        }

        [Fact]
        public void TravadaMudaNoEscopoENaoSegueMudancaPosteriorDoHorario()
        {
            Travar(_cenario.Primeiro, DiaDaSemana.Sexta);
            _cenario.Grade.DefinirTodosOsBipsDaCelula(_cenario.Primeiro, DiaDaSemana.Sexta, false);
            _cenario.Grade.AplicarBip(_cenario.Primeiro, Origem, new AlteracaoDeBip(false, false, null, true));

            _cenario.Grade.RestaurarPadraoDoHorario(_cenario.Primeiro);

            Assert.False(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Sexta).FinalLigado);
            Assert.True(_cenario.Efetiva(_cenario.Primeiro, Origem).FinalLigado);
        }

        [Fact]
        public void SalvarSemMudarNadaNaoGravaNemMarcaACelula()
        {
            ConfiguracaoDoApp anterior = _cenario.Configuracao.Atual;

            _cenario.Grade.AplicarBip(_cenario.Primeiro, Origem, new AlteracaoDeBip(true, true, 10));

            Assert.Same(anterior, _cenario.Configuracao.Atual);
        }

        [Fact]
        public void MinutosIguaisAosDoMoldeDesfazemOsPropriosDoDia()
        {
            _cenario.Grade.AplicarBip(_cenario.Primeiro, Origem, new AlteracaoDeBip(minutosPreFinal: 5));
            _cenario.Grade.AplicarBip(_cenario.Primeiro, Origem, new AlteracaoDeBip(minutosPreFinal: 10));

            Assert.False(_cenario.Grade.ObterEstadoDaCelula(_cenario.Primeiro, Origem).DifereDoMolde);
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        public void MinutosQueNaoCabemNoPeriodoDoDiaSaoRecusadosSemMudarNada(bool todosOsDias, bool todaAGrade)
        {
            _cenario.Grade.AlterarHorarioNoDia(
                _cenario.Primeiro, Origem, CenarioDeGrade.Hora("06:00"), CenarioDeGrade.Hora("06:30"));
            ConfiguracaoDoApp anterior = _cenario.Configuracao.Atual;

            Assert.Throws<MinutosNaoCabemException>(() => _cenario.Grade.AplicarBip(
                _cenario.Primeiro, Origem, new AlteracaoDeBip(false, null, 30, todosOsDias, todaAGrade)));

            Assert.Same(anterior, _cenario.Configuracao.Atual);
        }

        [Fact]
        public void AplicarEmTodosDoHorarioTambemTiraOsMinutosPropriosDoDia()
        {
            _cenario.Grade.AplicarBip(_cenario.Segundo, Origem, new AlteracaoDeBip(minutosPreFinal: 20));

            _cenario.Grade.ConfigurarPreFinal(_cenario.Primeiro, null, 5, true);

            Assert.All(
                _cenario.Configuracao.Atual.Grade.Celulas,
                celula => Assert.Equal(5, _cenario.Efetiva(celula.HorarioId, celula.Dia).MinutosPreFinal));
            Assert.False(_cenario.Configuracao.Atual.Grade.Excecoes.Any());
        }

        private string[] DescreverForaDoEscopo(bool todosOsDias, bool todaAGrade)
        {
            GradeSemanal grade = _cenario.Configuracao.Atual.Grade;
            return grade.Celulas
                .Where(celula => !todaAGrade
                    && (celula.HorarioId != _cenario.Primeiro || (!todosOsDias && celula.Dia != Origem)))
                .Select(celula =>
                {
                    Horario molde = grade.ObterHorario(celula.HorarioId);
                    return string.Join(
                        "|",
                        molde,
                        molde.FinalLigado,
                        molde.PreFinalLigado,
                        molde.MinutosPreFinal,
                        celula.Dia,
                        celula.FinalLigado,
                        celula.PreFinalLigado,
                        celula.CadeadoFechado,
                        celula.ExpiraEm,
                        grade.ObterExcecao(celula.HorarioId, celula.Dia)?.MinutosPreFinal);
                })
                .ToArray();
        }

        private void Travar(int horarioId, DiaDaSemana dia)
        {
            _cenario.Grade.DefinirCadeado(horarioId, dia, true);
        }
    }
}
