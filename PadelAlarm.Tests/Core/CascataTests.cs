using System;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using Xunit;

namespace PadelAlarm.Tests
{
    public class CascataTests
    {
        private static readonly DateTime Agora = new DateTime(2027, 1, 4, 8, 0, 0);
        private static readonly TimeSpan Inicio = TimeSpan.FromHours(6);
        private static readonly TimeSpan Fim = new TimeSpan(7, 15, 0);

        [Fact]
        public void SemSobrescritasUsaOPadraoGlobal()
        {
            ConfiguracaoBip global = new ConfiguracaoBip(false, true, 7, "a.wav", "b.wav");

            ConfiguracaoBip resultado = CascataDeConfiguracao.Resolver(
                global, new Horario(1, Inicio, Fim), new CelulaGrade(1, DiaDaSemana.Segunda), Agora);

            Assert.False(resultado.PreFinalLigado);
            Assert.True(resultado.FinalLigado);
            Assert.Equal(7, resultado.MinutosPreFinal);
            Assert.Equal("a.wav", resultado.SomPreFinal);
            Assert.Equal("b.wav", resultado.SomFinal);
        }

        [Fact]
        public void PadraoGlobalDeFabricaTemOsDoisBipsLigadosEDezMinutos()
        {
            ConfiguracaoBip padrao = new ConfiguracaoDoApp().PadraoGlobal;

            Assert.True(padrao.PreFinalLigado);
            Assert.True(padrao.FinalLigado);
            Assert.Equal(10, padrao.MinutosPreFinal);
        }

        [Fact]
        public void HorarioSobrescreveOGlobal()
        {
            ConfiguracaoBip resultado = CascataDeConfiguracao.Resolver(
                new ConfiguracaoBip(), new Horario(1, Inicio, Fim, false, 5), new CelulaGrade(1, DiaDaSemana.Segunda), Agora);

            Assert.False(resultado.PreFinalLigado);
            Assert.True(resultado.FinalLigado);
            Assert.Equal(5, resultado.MinutosPreFinal);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CelulaSobrescreveOHorarioNosDoisSentidos(bool ligadoNaCelula)
        {
            Horario horario = new Horario(1, Inicio, Fim, !ligadoNaCelula, 5);
            CelulaGrade celula = new CelulaGrade(1, DiaDaSemana.Segunda, ligadoNaCelula, null, true);

            ConfiguracaoBip resultado = CascataDeConfiguracao.Resolver(new ConfiguracaoBip(), horario, celula, Agora);

            Assert.Equal(ligadoNaCelula, resultado.PreFinalLigado);
            Assert.True(resultado.FinalLigado);
            Assert.Equal(5, resultado.MinutosPreFinal);
        }

        [Fact]
        public void AlteracaoTemporariaVencidaNaoParticipaDaCascata()
        {
            CelulaGrade celula = new CelulaGrade(1, DiaDaSemana.Segunda, false, false, false, Agora);

            ConfiguracaoBip antes = CascataDeConfiguracao.Resolver(
                new ConfiguracaoBip(), new Horario(1, Inicio, Fim), celula, Agora.AddSeconds(-1));
            ConfiguracaoBip depois = CascataDeConfiguracao.Resolver(
                new ConfiguracaoBip(), new Horario(1, Inicio, Fim), celula, Agora);

            Assert.False(antes.FinalLigado);
            Assert.True(depois.FinalLigado);
        }
    }
}
