using System.Collections.Generic;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Grade;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests.Interface
{
    public class AvisosDaConfiguracaoTests
    {
        private readonly CenarioDeGrade _cenario = new CenarioDeGrade();

        [Fact]
        public void SemProblemaNaoHaAviso()
        {
            Assert.Empty(Obter("bip-simples.wav", "BIP-DUPLO.WAV"));
        }

        [Fact]
        public void AvisaSomQueNaoEstaNaPasta()
        {
            Assert.Contains("bip-duplo.wav", Assert.Single(Obter("bip-simples.wav")));
        }

        [Fact]
        public void AvisaHorarioQueAindaNaoFoiReplicado()
        {
            _cenario.Grade.AdicionarHorario(CenarioDeGrade.Hora("08:30"), CenarioDeGrade.Hora("09:45"));

            Assert.StartsWith("1 horário ainda não toca", Assert.Single(Obter("bip-simples.wav", "bip-duplo.wav")));
        }

        [Fact]
        public void AvisaMinutagemGlobalQueNaoCabeNoHorario()
        {
            _cenario.Configuracao.Alterar(configuracao =>
                configuracao.ComPadraoGlobal(new ConfiguracaoBip(minutosPreFinal: 75)));

            Assert.Contains("06:00-07:15, 07:15-08:30", Assert.Single(Obter("bip-simples.wav", "bip-duplo.wav")));
        }

        [Fact]
        public void AvisaPeloHorarioProprioDoDia()
        {
            _cenario.Grade.AlterarHorarioNoDia(
                _cenario.Primeiro, DiaDaSemana.Terca, CenarioDeGrade.Hora("06:00"), CenarioDeGrade.Hora("06:30"));
            _cenario.Configuracao.Alterar(configuracao =>
                configuracao.ComPadraoGlobal(new ConfiguracaoBip(minutosPreFinal: 40)));

            string aviso = Assert.Single(Obter("bip-simples.wav", "bip-duplo.wav"));
            Assert.Contains("06:00-06:30 na terça", aviso);
            Assert.DoesNotContain("07:15", aviso);
        }

        [Fact]
        public void AvisoDeLeituraSoApareceEnquantoAGradeEstaVazia()
        {
            CenarioDeGrade vazio = new CenarioDeGrade();
            foreach (Horario horario in vazio.Configuracao.Atual.Grade.Horarios)
            {
                vazio.Grade.RemoverHorario(horario.Id);
            }

            string[] sons = { "bip-simples.wav", "bip-duplo.wav" };
            Assert.Equal("perdida", Assert.Single(AvisosDaConfiguracao.Obter(
                vazio.Configuracao.Atual, sons, "sons", vazio.Relogio.Agora, "perdida")));
            Assert.Empty(AvisosDaConfiguracao.Obter(
                _cenario.Configuracao.Atual, sons, "sons", _cenario.Relogio.Agora, "perdida"));
        }

        [Fact]
        public void AvisoDaPastaApareceMesmoComAGradeCheia()
        {
            Assert.Equal("pasta", Assert.Single(AvisosDaConfiguracao.Obter(
                _cenario.Configuracao.Atual,
                new[] { "bip-simples.wav", "bip-duplo.wav" },
                "sons",
                _cenario.Relogio.Agora,
                avisosDaPasta: new[] { "pasta" })));
        }

        private IReadOnlyList<string> Obter(params string[] sons)
        {
            return AvisosDaConfiguracao.Obter(
                _cenario.Configuracao.Atual, sons, @"C:\PadelAlarm\sons", _cenario.Relogio.Agora);
        }
    }
}
