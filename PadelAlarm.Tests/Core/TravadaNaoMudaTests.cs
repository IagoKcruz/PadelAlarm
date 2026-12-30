using System;
using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests
{
    /// <summary>
    /// Regra maxima: celula com cadeado fechado fica identica, no que mostra e no que guarda, seja qual for a operacao.
    /// </summary>
    public class TravadaNaoMudaTests
    {
        private const DiaDaSemana Travado = DiaDaSemana.Segunda;

        private static readonly Dictionary<string, Func<CenarioDeGrade, ResultadoDoLote>> Lotes =
            new Dictionary<string, Func<CenarioDeGrade, ResultadoDoLote>>
            {
                ["todos os dias"] = cenario => cenario.Grade.AplicarBip(
                    cenario.Primeiro, DiaDaSemana.Quarta, new AlteracaoDeBip(true, true, 5, true)),
                ["toda a grade"] = cenario => cenario.Grade.AplicarBip(
                    cenario.Segundo, DiaDaSemana.Quarta, new AlteracaoDeBip(true, true, 5, false, true)),
                ["pre-final em todos"] = cenario => cenario.Grade.ConfigurarPreFinal(cenario.Segundo, true, 5, true),
                ["pre-final do horario"] = cenario => cenario.Grade.ConfigurarPreFinal(cenario.Primeiro, true, 5, false),
                ["desativar dia"] = cenario => cenario.Grade.DesativarDia(Travado),
                ["reativar dia"] = cenario => cenario.Grade.ReativarDia(Travado),
                ["desativar manha"] = cenario => cenario.Grade.DesativarPeriodo(Travado, PeriodoDoDia.Manha),
                ["reativar manha"] = cenario => cenario.Grade.ReativarPeriodo(Travado, PeriodoDoDia.Manha),
                ["molde"] = cenario => cenario.Grade.AtualizarHorario(cenario.Primeiro, Hora("05:00"), Hora("06:00")),
                ["padrao global do horario"] = cenario => cenario.Grade.RestaurarPadraoDoHorario(cenario.Primeiro),
                ["replicar"] = cenario => cenario.Grade.ReplicarParaSemana(new[] { cenario.Primeiro, cenario.Segundo }),
                ["reset"] = cenario =>
                {
                    cenario.Relogio.Agora = CenarioDeGrade.Segunda.AddDays(40);
                    return cenario.Grade.AplicarReset();
                }
            };

        private static readonly Dictionary<string, Action<CenarioDeGrade>> Diretas =
            new Dictionary<string, Action<CenarioDeGrade>>
            {
                ["um bip"] = cenario => cenario.Grade.DefinirBipDaCelula(cenario.Primeiro, Travado, TipoBip.Final, true),
                ["todos os bips"] = cenario => cenario.Grade.DefinirTodosOsBipsDaCelula(cenario.Primeiro, Travado, true),
                ["dialogo"] = cenario => cenario.Grade.AplicarBip(cenario.Primeiro, Travado, new AlteracaoDeBip(true)),
                ["minutos"] = cenario => cenario.Grade.AplicarBip(
                    cenario.Primeiro, Travado, new AlteracaoDeBip(minutosPreFinal: 5)),
                ["inicio e fim"] = cenario => cenario.Grade.AlterarHorarioNoDia(
                    cenario.Primeiro, Travado, Hora("09:00"), Hora("10:00")),
                ["voltar ao molde"] = cenario => cenario.Grade.VoltarAoMolde(cenario.Primeiro, Travado),
                ["remover"] = cenario => cenario.Grade.RemoverHorario(cenario.Primeiro)
            };

        private readonly CenarioDeGrade _cenario = new CenarioDeGrade();

        public static IEnumerable<object[]> NomesDosLotes
        {
            get { return Lotes.Keys.Select(nome => new object[] { nome }); }
        }

        public static IEnumerable<object[]> NomesDasDiretas
        {
            get { return Diretas.Keys.Select(nome => new object[] { nome }); }
        }

        [Theory]
        [MemberData(nameof(NomesDosLotes))]
        public void OperacaoEmLotePulaAContaETravadaFicaIdentica(string operacao)
        {
            TravarComTudoProprio();
            string antes = Descrever();

            ResultadoDoLote resultado = Lotes[operacao](_cenario);

            Assert.Equal(1, resultado.Travadas);
            Assert.False(resultado.TudoTravado && operacao != "reset");
            Assert.Equal(antes, Descrever());
        }

        [Theory]
        [MemberData(nameof(NomesDasDiretas))]
        public void OperacaoDiretaERecusadaDizendoODiaSemGravar(string operacao)
        {
            TravarComTudoProprio();
            string antes = Descrever();
            int gravacoes = _cenario.Repository.QuantidadeDeGravacoes;

            CelulaTravadaException recusa =
                Assert.Throws<CelulaTravadaException>(() => Diretas[operacao](_cenario));

            Assert.Equal(new[] { Travado }, recusa.Dias);
            Assert.Equal(antes, Descrever());
            Assert.Equal(gravacoes, _cenario.Repository.QuantidadeDeGravacoes);
        }

        [Fact]
        public void PadraoGlobalNovoNaoMudaATravadaMasOSomSim()
        {
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, Travado, true);

            _cenario.Configuracao.Alterar(atual => atual.ComPadraoGlobal(
                new ConfiguracaoBip(false, false, 25, "novo-pre.wav", "novo.wav")));

            ConfiguracaoBip travada = _cenario.Efetiva(_cenario.Primeiro, Travado);
            Assert.True(travada.PreFinalLigado && travada.FinalLigado);
            Assert.Equal(10, travada.MinutosPreFinal);
            Assert.Equal("novo.wav", travada.SomFinal);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ComTudoTravadoNadaEGravadoNemOHorarioMuda(bool todaAGrade)
        {
            foreach (DiaDaSemana dia in Calendario.DiasDaSemana)
            {
                _cenario.Grade.DefinirCadeado(_cenario.Primeiro, dia, true);
                _cenario.Grade.DefinirCadeado(_cenario.Segundo, dia, true);
            }

            ConfiguracaoDoApp anterior = _cenario.Configuracao.Atual;
            ResultadoDoLote resultado = _cenario.Grade.AplicarBip(
                _cenario.Primeiro, Travado, new AlteracaoDeBip(false, false, 5, true, todaAGrade));

            Assert.True(resultado.TudoTravado);
            Assert.Equal(todaAGrade ? 14 : 7, resultado.Travadas);
            Assert.True(_cenario.Grade.DesativarDia(Travado).TudoTravado);
            Assert.Same(anterior, _cenario.Configuracao.Atual);
        }

        /// <summary>O que o cadeado guardou sai; o que o dia ja tinha de proprio antes dele continua.</summary>
        [Fact]
        public void AbrirDesfazSoOQueOCadeadoGuardou()
        {
            _cenario.Grade.AplicarBip(_cenario.Primeiro, DiaDaSemana.Terca, new AlteracaoDeBip(minutosPreFinal: 20));
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, Travado, true);
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, DiaDaSemana.Terca, true);
            _cenario.Grade.AtualizarHorario(_cenario.Primeiro, Hora("05:00"), Hora("06:00"));
            _cenario.Grade.AplicarBip(
                _cenario.Primeiro, DiaDaSemana.Quarta, new AlteracaoDeBip(false, null, 5, true));

            EstadoDaCelula travada = _cenario.Grade.ObterEstadoDaCelula(_cenario.Primeiro, Travado);
            Assert.Equal("06:00-07:15", travada.Horario.ToString());
            Assert.True(travada.DifereDoMolde);
            Assert.Equal(10, travada.Excecao.MinutosPreFinal);

            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, Travado, false);
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, DiaDaSemana.Terca, false);

            EstadoDaCelula segunda = _cenario.Grade.ObterEstadoDaCelula(_cenario.Primeiro, Travado);
            Assert.Equal("05:00-06:00", segunda.Horario.ToString());
            Assert.Equal(5, segunda.Configuracao.MinutosPreFinal);
            Assert.False(segunda.Configuracao.FinalLigado);
            Assert.False(segunda.DifereDoMolde);
            EstadoDaCelula terca = _cenario.Grade.ObterEstadoDaCelula(_cenario.Primeiro, DiaDaSemana.Terca);
            Assert.Equal("05:00-06:00", terca.Horario.ToString());
            Assert.Equal(20, terca.Configuracao.MinutosPreFinal);
        }

        [Fact]
        public void FecharNaoMudaOQueACelulaMostra()
        {
            EstadoDaCelula antes = _cenario.Grade.ObterEstadoDaCelula(_cenario.Primeiro, Travado);
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, Travado, true);
            Assert.False(antes.DifereDoMolde);
            Assert.False(_cenario.Grade.ObterEstadoDaCelula(_cenario.Primeiro, Travado).DifereDoMolde);

            _cenario.Grade.AplicarBip(_cenario.Segundo, Travado, new AlteracaoDeBip(minutosPreFinal: 20));
            _cenario.Grade.DefinirCadeado(_cenario.Segundo, Travado, true);
            ExcecaoDeHorario mostrada = _cenario.Grade.ObterEstadoDaCelula(_cenario.Segundo, Travado).Excecao;
            Assert.False(mostrada.PossuiPeriodo);
            Assert.Equal(20, mostrada.MinutosPreFinal);
        }

        [Fact]
        public void MoldeNovoEValidadoComOPeriodoQueCadaDiaTera()
        {
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, Travado, true);
            _cenario.Grade.AtualizarHorario(_cenario.Primeiro, Hora("10:00"), Hora("11:15"));

            // O lugar antigo so esta livre onde o cadeado nao o guarda.
            HorarioSobrepostoException recusa = Assert.Throws<HorarioSobrepostoException>(
                () => _cenario.Grade.AtualizarHorario(_cenario.Segundo, Hora("06:30"), Hora("07:45")));
            Assert.Equal(Travado, recusa.Detalhe.Dia);
            Assert.Equal("06:00-07:15", recusa.Conflito.ToString());
            Assert.Equal(
                Travado, _cenario.Grade.ObterConflito(Hora("06:30"), Hora("07:45"), _cenario.Segundo).Dia);
            Assert.Throws<HorarioSobrepostoException>(
                () => _cenario.Grade.AdicionarHorario(Hora("05:30"), Hora("06:30")));
            Assert.Null(_cenario.Grade.ObterConflitoNoDia(
                _cenario.Segundo, DiaDaSemana.Terca, Hora("06:30"), Hora("07:45")));
        }

        [Fact]
        public void AbrirERecusadoSeOLugarDoDiaFoiOcupado()
        {
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, Travado, true);
            _cenario.Grade.AlterarHorarioNoDia(_cenario.Segundo, Travado, Hora("10:00"), Hora("11:15"));

            // Na segunda o primeiro esta guardado em 06:00, entao o molde pode ir para cima do segundo.
            _cenario.Grade.AtualizarHorario(_cenario.Primeiro, Hora("10:00"), Hora("11:15"));
            ConfiguracaoDoApp anterior = _cenario.Configuracao.Atual;

            HorarioSobrepostoException recusa = Assert.Throws<HorarioSobrepostoException>(
                () => _cenario.Grade.DefinirCadeado(_cenario.Primeiro, Travado, false));

            Assert.Equal(_cenario.Primeiro, recusa.Horario.Id);
            Assert.Equal("10:00-11:15", recusa.Conflito.ToString());
            Assert.Equal(Travado, recusa.Detalhe.Dia);
            Assert.Same(anterior, _cenario.Configuracao.Atual);
        }

        [Fact]
        public void RemoverDizTodosOsDiasTravados()
        {
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, DiaDaSemana.Terca, true);
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, DiaDaSemana.Sabado, true);

            CelulaTravadaException recusa = Assert.Throws<CelulaTravadaException>(
                () => _cenario.Grade.RemoverHorario(_cenario.Primeiro));

            Assert.Equal(new[] { DiaDaSemana.Terca, DiaDaSemana.Sabado }, recusa.Dias);
            _cenario.Grade.RemoverHorario(_cenario.Segundo);
            Assert.Single(_cenario.Configuracao.Atual.Grade.Horarios);
        }

        [Fact]
        public void MinutosQueSoNaoCabemNaTravadaNaoImpedemMudarOHorario()
        {
            _cenario.Grade.AlterarHorarioNoDia(_cenario.Primeiro, Travado, Hora("06:00"), Hora("06:30"));
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, Travado, true);

            _cenario.Grade.ConfigurarPreFinal(_cenario.Primeiro, null, 40, false);

            Assert.Equal(10, _cenario.Efetiva(_cenario.Primeiro, Travado).MinutosPreFinal);
            Assert.Equal(40, _cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Terca).MinutosPreFinal);
        }

        /// <summary>A rede para uma operacao futura que esqueca dos cadeados.</summary>
        [Fact]
        public void ConferenciaPegaTravadaTrocadaRemovidaAbertaOuComExcecaoMexida()
        {
            TravarComTudoProprio();
            GradeSemanal grade = _cenario.Configuracao.Atual.Grade;
            CelulaGrade travada = grade.ObterCelula(_cenario.Primeiro, Travado);
            GradeSemanal semExcecao = new GradeSemanal(grade.Horarios, grade.Celulas);
            GradeSemanal aberta = grade.ComCelulas(grade.Celulas.Select(celula => ReferenceEquals(celula, travada)
                ? new CelulaGrade(celula.HorarioId, celula.Dia)
                : celula));
            GradeSemanal semOHorario = new GradeSemanal(
                grade.Horarios.Where(horario => horario.Id != _cenario.Primeiro),
                grade.Celulas.Where(celula => celula.HorarioId != _cenario.Primeiro));

            Assert.All(
                new[] { semExcecao, aberta, semOHorario },
                nova => Assert.Throws<CelulaTravadaException>(() => RegraDoCadeado.Conferir(grade, nova)));
            RegraDoCadeado.Conferir(grade, aberta, travada);
            RegraDoCadeado.Conferir(grade, grade);
        }

        private static TimeSpan Hora(string texto)
        {
            return CenarioDeGrade.Hora(texto);
        }

        /// <summary>Bips desligados, periodo e minutos proprios: qualquer campo mexido aparece.</summary>
        private void TravarComTudoProprio()
        {
            _cenario.Grade.AlterarHorarioNoDia(_cenario.Primeiro, Travado, Hora("06:10"), Hora("07:10"));
            _cenario.Grade.AplicarBip(_cenario.Primeiro, Travado, new AlteracaoDeBip(false, false, 20));
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, Travado, true);
        }

        private string Descrever()
        {
            CelulaGrade celula = _cenario.Configuracao.Atual.Grade.ObterCelula(_cenario.Primeiro, Travado);
            ExcecaoDeHorario excecao = _cenario.Configuracao.Atual.Grade.ObterExcecao(_cenario.Primeiro, Travado);
            EstadoDaCelula estado = _cenario.Grade.ObterEstadoDaCelula(_cenario.Primeiro, Travado);
            return string.Join(
                "|",
                estado.Horario,
                estado.Configuracao.FinalLigado,
                estado.Configuracao.PreFinalLigado,
                estado.Configuracao.MinutosPreFinal,
                estado.CadeadoFechado,
                celula.Guardado.Inicio,
                celula.Guardado.Fim,
                celula.Guardado.MinutosPreFinal,
                excecao.Inicio,
                excecao.Fim,
                excecao.MinutosPreFinal);
        }
    }
}
