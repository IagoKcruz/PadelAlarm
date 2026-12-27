using System.IO;
using PadelAlarm.Core.Domain;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests
{
    public class ConfiguracaoServiceTests
    {
        private readonly CenarioDeGrade _cenario = new CenarioDeGrade();

        [Fact]
        public void CadaAlteracaoGravaEAvisa()
        {
            int gravacoes = _cenario.Repository.QuantidadeDeGravacoes;
            int avisos = 0;
            _cenario.Configuracao.ConfiguracaoAlterada += (origem, argumentos) => avisos++;

            _cenario.Configuracao.Alterar(atual => atual.ComAudio(new ConfiguracaoDeAudio(60, "musica", "bip")));
            _cenario.Configuracao.Alterar(atual => atual);

            Assert.Equal(gravacoes + 1, _cenario.Repository.QuantidadeDeGravacoes);
            Assert.Equal(1, avisos);
            Assert.Equal(60, _cenario.Repository.Gravada.Audio.VolumeMusica);
        }

        [Fact]
        public void FalhaAoGravarMantemOEstadoAnterior()
        {
            ConfiguracaoDoApp anterior = _cenario.Configuracao.Atual;
            _cenario.Repository.FalhaAoSalvar = new IOException();

            Assert.Throws<IOException>(() => _cenario.Grade.DesativarDia(DiaDaSemana.Segunda));

            Assert.Same(anterior, _cenario.Configuracao.Atual);
        }
    }
}
