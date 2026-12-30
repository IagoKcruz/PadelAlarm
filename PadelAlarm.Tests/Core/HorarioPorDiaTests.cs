using System;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests
{
    public class HorarioPorDiaTests
    {
        private readonly CenarioDeGrade _cenario = new CenarioDeGrade();

        private GradeSemanal Atual
        {
            get { return _cenario.Configuracao.Atual.Grade; }
        }

        [Theory]
        [InlineData("08:00", "09:15")]
        [InlineData("06:30", "07:45")]
        [InlineData("07:00", "09:00")]
        [InlineData("07:30", "08:00")]
        [InlineData("07:15", "08:30")]
        [InlineData("23:30", "07:30")]
        public void SobreposicaoNoDiaERecusadaDizendoODiaEOHorario(string inicio, string fim)
        {
            ConfiguracaoDoApp anterior = _cenario.Configuracao.Atual;

            HorarioSobrepostoException erro = Assert.Throws<HorarioSobrepostoException>(
                () => Alterar(_cenario.Primeiro, DiaDaSemana.Terca, inicio, fim));

            Assert.Same(anterior, _cenario.Configuracao.Atual);
            Assert.Equal(DiaDaSemana.Terca, erro.Detalhe.Dia);
            Assert.Equal(inicio + "-" + fim, erro.Horario.ToString());
            Assert.Contains(inicio + "-" + fim + " de terça", erro.Message);
            string diaDoConflito = erro.Detalhe.DiaDoConflito.ToString().ToLowerInvariant().Replace("terca", "terça");
            Assert.Contains(erro.Conflito + " de " + diaDoConflito, erro.Message);
        }

        [Theory]
        [InlineData("08:30", "09:45")]
        [InlineData("06:30", "07:15")]
        [InlineData("23:30", "00:45")]
        [InlineData("23:30", "06:00")]
        public void VizinhosEncostadosEMadrugadaLivreSaoAceitos(string inicio, string fim)
        {
            Assert.Null(_cenario.Grade.ObterConflitoNoDia(_cenario.Primeiro, DiaDaSemana.Terca, Hora(inicio), Hora(fim)));

            Alterar(_cenario.Primeiro, DiaDaSemana.Terca, inicio, fim);

            Assert.Equal(inicio + "-" + fim, Periodo(_cenario.Primeiro, DiaDaSemana.Terca));
        }

        [Fact]
        public void AlterarUmDiaNaoAfetaOsDemaisNemOMolde()
        {
            Alterar(_cenario.Primeiro, DiaDaSemana.Terca, "10:00", "11:45");

            Assert.All(
                Calendario.DiasDaSemana.Where(dia => dia != DiaDaSemana.Terca),
                dia =>
                {
                    Assert.Equal("06:00-07:15", Periodo(_cenario.Primeiro, dia));
                    Assert.False(_cenario.Grade.ObterEstadoDaCelula(_cenario.Primeiro, dia).DifereDoMolde);
                });
            Assert.Equal("06:00-07:15", Atual.ObterHorario(_cenario.Primeiro).ToString());
            Assert.True(_cenario.Grade.ObterEstadoDaCelula(_cenario.Primeiro, DiaDaSemana.Terca).DifereDoMolde);
            Assert.Single(Atual.Excecoes);
        }

        [Fact]
        public void OMesmoPeriodoELivreEmUmDiaEOcupadoEmOutro()
        {
            Alterar(_cenario.Primeiro, DiaDaSemana.Terca, "10:00", "11:15");

            Assert.NotNull(_cenario.Grade.ObterConflitoNoDia(
                _cenario.Segundo, DiaDaSemana.Terca, Hora("10:30"), Hora("11:45")));
            Assert.Null(_cenario.Grade.ObterConflitoNoDia(
                _cenario.Segundo, DiaDaSemana.Quarta, Hora("10:30"), Hora("11:45")));
        }

        [Fact]
        public void MadrugadaEComparadaComODiaSeguinte()
        {
            Alterar(_cenario.Primeiro, DiaDaSemana.Segunda, "05:00", "06:15");
            int noturno = _cenario.Grade.AdicionarHorario(Hora("22:00"), Hora("23:15")).Id;
            _cenario.ReplicarFaltantes();

            ConflitoDeHorario conflito = _cenario.Grade.ObterConflitoNoDia(
                noturno, DiaDaSemana.Domingo, Hora("23:00"), Hora("05:30"));

            Assert.Equal(DiaDaSemana.Domingo, conflito.Dia);
            Assert.Equal(DiaDaSemana.Segunda, conflito.DiaDoConflito);
            Assert.Null(_cenario.Grade.ObterConflitoNoDia(noturno, DiaDaSemana.Segunda, Hora("23:00"), Hora("05:30")));
        }

        /// <summary>O 23:30-00:45 so existe na vespera; nos outros dias ele e 22:00-23:15 e a madrugada esta livre.</summary>
        [Theory]
        [InlineData(DiaDaSemana.Segunda, DiaDaSemana.Domingo)]
        [InlineData(DiaDaSemana.Quinta, DiaDaSemana.Quarta)]
        [InlineData(DiaDaSemana.Domingo, DiaDaSemana.Sabado)]
        public void ComecoDoDiaEComparadoComAMadrugadaDaVespera(DiaDaSemana dia, DiaDaSemana vespera)
        {
            int noturno = _cenario.Grade.AdicionarHorario(Hora("22:00"), Hora("23:15")).Id;
            _cenario.ReplicarFaltantes();
            Alterar(noturno, vespera, "23:30", "00:45");

            foreach (string inicio in new[] { "00:00", "00:44" })
            {
                ConflitoDeHorario conflito = _cenario.Grade.ObterConflitoNoDia(
                    _cenario.Primeiro, dia, Hora(inicio), Hora("01:30"));
                Assert.Equal(dia, conflito.Dia);
                Assert.Equal(vespera, conflito.DiaDoConflito);
                Assert.Equal("23:30-00:45", conflito.Conflito.ToString());
            }

            Assert.Null(_cenario.Grade.ObterConflitoNoDia(_cenario.Primeiro, dia, Hora("00:45"), Hora("01:30")));
            Assert.Null(_cenario.Grade.ObterConflitoNoDia(_cenario.Primeiro, vespera, Hora("00:00"), Hora("01:30")));
        }

        [Fact]
        public void HorarioDaMadrugadaNaoPodeInvadirEleMesmoNoDiaSeguinte()
        {
            int noturno = _cenario.Grade.AdicionarHorario(Hora("23:30"), Hora("00:45")).Id;
            _cenario.ReplicarFaltantes();

            ConflitoDeHorario conflito = _cenario.Grade.ObterConflitoNoDia(
                noturno, DiaDaSemana.Terca, Hora("00:15"), Hora("01:30"));

            Assert.Equal(noturno, conflito.Conflito.Id);
            Assert.Equal("00:15-01:30", conflito.Horario.ToString());
            Assert.Equal(DiaDaSemana.Terca, conflito.Dia);
            Assert.Equal(DiaDaSemana.Segunda, conflito.DiaDoConflito);
        }

        [Fact]
        public void MudancaNoMoldeQueColideSoComAExcecaoDeUmDiaERecusada()
        {
            Alterar(_cenario.Primeiro, DiaDaSemana.Quinta, "10:00", "11:15");

            ConflitoDeHorario conflito = _cenario.Grade.ObterConflito(Hora("10:30"), Hora("11:45"), _cenario.Segundo);
            HorarioSobrepostoException aoAtualizar = Assert.Throws<HorarioSobrepostoException>(
                () => _cenario.Grade.AtualizarHorario(_cenario.Segundo, Hora("10:30"), Hora("11:45")));
            HorarioSobrepostoException aoAdicionar = Assert.Throws<HorarioSobrepostoException>(
                () => _cenario.Grade.AdicionarHorario(Hora("10:30"), Hora("11:45")));

            Assert.Equal(DiaDaSemana.Quinta, conflito.Dia);
            Assert.Equal(DiaDaSemana.Quinta, aoAtualizar.Detalhe.Dia);
            Assert.Equal("10:30-11:45", aoAdicionar.Horario.ToString());
            Assert.Equal("10:00-11:15", aoAdicionar.Conflito.ToString());
            Assert.Equal(2, Atual.Horarios.Count);
        }

        [Fact]
        public void ConflitoNoMoldeNaoCitaDia()
        {
            Assert.Null(_cenario.Grade.ObterConflito(Hora("06:30"), Hora("07:45")).Dia);
        }

        [Fact]
        public void MudarOMoldePreservaOPeriodoProprioDoDia()
        {
            Alterar(_cenario.Primeiro, DiaDaSemana.Terca, "10:00", "11:15");

            _cenario.Grade.AtualizarHorario(_cenario.Primeiro, Hora("05:30"), Hora("06:45"));

            Assert.Equal("10:00-11:15", Periodo(_cenario.Primeiro, DiaDaSemana.Terca));
            Assert.Equal("05:30-06:45", Periodo(_cenario.Primeiro, DiaDaSemana.Quarta));
        }

        [Fact]
        public void ExcecaoSobreviveAViradaAoCadeadoEAoReativarDia()
        {
            Alterar(_cenario.Primeiro, DiaDaSemana.Segunda, "10:00", "11:15");
            AplicarMinutos(_cenario.Primeiro, DiaDaSemana.Segunda, 5);

            _cenario.Grade.DesativarDia(DiaDaSemana.Segunda);
            _cenario.Grade.ReativarDia(DiaDaSemana.Segunda);
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, DiaDaSemana.Segunda, true);
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, DiaDaSemana.Segunda, false);
            _cenario.Grade.DefinirTodosOsBipsDaCelula(_cenario.Primeiro, DiaDaSemana.Segunda, false);
            _cenario.IrPara(CenarioDeGrade.Segunda.AddDays(8));

            EstadoDaCelula estado = _cenario.Grade.ObterEstadoDaCelula(_cenario.Primeiro, DiaDaSemana.Segunda);
            Assert.Equal("10:00-11:15", estado.Horario.ToString());
            Assert.Equal(5, estado.Configuracao.MinutosPreFinal);
            Assert.False(estado.PossuiAlteracao);
        }

        [Fact]
        public void VoltarAoMoldeDesfazPeriodoEMinutosSoDaqueleDia()
        {
            Alterar(_cenario.Primeiro, DiaDaSemana.Segunda, "10:00", "11:15");
            AplicarMinutos(_cenario.Primeiro, DiaDaSemana.Segunda, 5);
            Alterar(_cenario.Primeiro, DiaDaSemana.Terca, "10:00", "11:15");

            _cenario.Grade.VoltarAoMolde(_cenario.Primeiro, DiaDaSemana.Segunda);

            EstadoDaCelula estado = _cenario.Grade.ObterEstadoDaCelula(_cenario.Primeiro, DiaDaSemana.Segunda);
            Assert.False(estado.DifereDoMolde);
            Assert.Equal("06:00-07:15", estado.Horario.ToString());
            Assert.Equal(10, estado.Configuracao.MinutosPreFinal);
            Assert.Equal("10:00-11:15", Periodo(_cenario.Primeiro, DiaDaSemana.Terca));
        }

        [Fact]
        public void VoltarAoMoldeNaCelulaTravadaERecusadoENadaMuda()
        {
            Alterar(_cenario.Primeiro, DiaDaSemana.Segunda, "10:00", "11:15");
            _cenario.Grade.DefinirTodosOsBipsDaCelula(_cenario.Primeiro, DiaDaSemana.Segunda, false);
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, DiaDaSemana.Segunda, true);

            Assert.Throws<CelulaTravadaException>(
                () => _cenario.Grade.VoltarAoMolde(_cenario.Primeiro, DiaDaSemana.Segunda));

            EstadoDaCelula estado = _cenario.Grade.ObterEstadoDaCelula(_cenario.Primeiro, DiaDaSemana.Segunda);
            Assert.Equal("10:00-11:15", estado.Horario.ToString());
            Assert.True(estado.CadeadoFechado);
            Assert.False(estado.Configuracao.FinalLigado);
            Assert.False(estado.Configuracao.PreFinalLigado);
        }

        [Fact]
        public void VoltarAoMoldeERecusadoSeOLugarFoiOcupadoNaqueleDia()
        {
            Alterar(_cenario.Primeiro, DiaDaSemana.Terca, "10:00", "11:15");
            Alterar(_cenario.Segundo, DiaDaSemana.Terca, "06:30", "07:45");

            HorarioSobrepostoException erro = Assert.Throws<HorarioSobrepostoException>(
                () => _cenario.Grade.VoltarAoMolde(_cenario.Primeiro, DiaDaSemana.Terca));

            Assert.Equal("06:00-07:15", erro.Horario.ToString());
            Assert.Equal("06:30-07:45", erro.Conflito.ToString());
            Assert.Equal("10:00-11:15", Periodo(_cenario.Primeiro, DiaDaSemana.Terca));
        }

        [Fact]
        public void PeriodoIgualAoMoldeNaoGuardaExcecao()
        {
            Alterar(_cenario.Primeiro, DiaDaSemana.Terca, "10:00", "11:15");

            Alterar(_cenario.Primeiro, DiaDaSemana.Terca, "06:00", "07:15");

            Assert.Empty(Atual.Excecoes);
        }

        [Fact]
        public void PeriodoCurtoDemaisParaAMinutagemERecusado()
        {
            _cenario.Grade.ConfigurarPreFinal(_cenario.Primeiro, null, 40, false);
            Assert.Throws<MinutosNaoCabemException>(() => Alterar(_cenario.Primeiro, DiaDaSemana.Terca, "06:00", "06:40"));

            Alterar(_cenario.Primeiro, DiaDaSemana.Terca, "06:00", "06:50");
            ArgumentException erro = Assert.Throws<MinutosNaoCabemException>(
                () => _cenario.Grade.ConfigurarPreFinal(_cenario.Primeiro, null, 55, false));
            Assert.Contains("06:00-06:50 de terça", erro.Message);
        }

        [Fact]
        public void HorarioNaoReplicadoNaoAceitaPeriodoDoDia()
        {
            int novo = _cenario.Grade.AdicionarHorario(Hora("10:00"), Hora("11:15")).Id;

            Assert.Throws<InvalidOperationException>(() => Alterar(novo, DiaDaSemana.Terca, "12:00", "13:15"));
        }

        [Fact]
        public void RemoverHorarioRemoveSuasExcecoes()
        {
            Alterar(_cenario.Primeiro, DiaDaSemana.Terca, "10:00", "11:15");

            _cenario.Grade.RemoverHorario(_cenario.Primeiro);

            Assert.Empty(Atual.Excecoes);
        }

        [Fact]
        public void GradeEditadaAManoComSobreposicaoEmUmDiaNaoEConstruida()
        {
            Assert.Throws<HorarioSobrepostoException>(() => new GradeSemanal(
                Atual.Horarios,
                Atual.Celulas,
                new[] { new ExcecaoDeHorario(_cenario.Primeiro, DiaDaSemana.Terca, Hora("08:00"), Hora("09:15")) }));
        }

        [Fact]
        public void ExcecaoIncompletaOuVaziaERecusada()
        {
            Assert.Throws<ArgumentException>(() => new ExcecaoDeHorario(1, DiaDaSemana.Terca));
            Assert.Throws<ArgumentException>(() => new ExcecaoDeHorario(1, DiaDaSemana.Terca, Hora("08:00")));
            Assert.Throws<ArgumentException>(
                () => new ExcecaoDeHorario(1, DiaDaSemana.Terca, Hora("08:00"), Hora("08:00")));
        }

        private static TimeSpan Hora(string texto)
        {
            return CenarioDeGrade.Hora(texto);
        }

        private void Alterar(int horarioId, DiaDaSemana dia, string inicio, string fim)
        {
            _cenario.Grade.AlterarHorarioNoDia(horarioId, dia, Hora(inicio), Hora(fim));
        }

        private void AplicarMinutos(int horarioId, DiaDaSemana dia, int minutos)
        {
            _cenario.Grade.AplicarBip(horarioId, dia, new AlteracaoDeBip(minutosPreFinal: minutos));
        }

        private string Periodo(int horarioId, DiaDaSemana dia)
        {
            return _cenario.Grade.ObterEstadoDaCelula(horarioId, dia).Horario.ToString();
        }
    }
}
