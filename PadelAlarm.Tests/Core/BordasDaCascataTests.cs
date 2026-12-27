using System;
using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests
{
    public class BordasDaCascataTests
    {
        private readonly CenarioDeGrade _cenario = new CenarioDeGrade();

        [Theory]
        [InlineData(false, null, null, false)]
        [InlineData(false, true, null, true)]
        [InlineData(false, false, true, true)]
        [InlineData(false, null, true, true)]
        [InlineData(true, null, false, false)]
        [InlineData(true, true, false, false)]
        public void PreFinalValeONivelMaisEspecificoPreenchido(bool global, bool? horario, bool? celula, bool esperado)
        {
            ConfiguracaoBip resultado = CascataDeConfiguracao.Resolver(
                new ConfiguracaoBip(preFinalLigado: global),
                new Horario(1, CenarioDeGrade.Hora("06:00"), CenarioDeGrade.Hora("07:15"), horario),
                new CelulaGrade(1, DiaDaSemana.Segunda, celula, null, true),
                CenarioDeGrade.Segunda);

            Assert.Equal(esperado, resultado.PreFinalLigado);
        }

        [Fact]
        public void CelulaLigaOFinalDesligadoNoGlobal()
        {
            _cenario.Configuracao.Alterar(atual => atual.ComPadraoGlobal(new ConfiguracaoBip(finalLigado: false)));

            _cenario.Grade.DefinirBipDaCelula(_cenario.Primeiro, DiaDaSemana.Segunda, TipoBip.Final, true);

            Assert.True(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda).FinalLigado);
            Assert.False(_cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Terca).FinalLigado);
        }

        [Fact]
        public void CelulaQueSoMudaOFinalContinuaHerdandoOPreFinalDoHorario()
        {
            _cenario.Grade.DefinirCadeado(_cenario.Primeiro, DiaDaSemana.Segunda, true);
            _cenario.Grade.DefinirBipDaCelula(_cenario.Primeiro, DiaDaSemana.Segunda, TipoBip.Final, false);

            _cenario.Grade.ConfigurarPreFinal(_cenario.Primeiro, false, 5, false);

            ConfiguracaoBip efetiva = _cenario.Efetiva(_cenario.Primeiro, DiaDaSemana.Segunda);
            Assert.False(efetiva.PreFinalLigado);
            Assert.Equal(5, efetiva.MinutosPreFinal);
        }

        [Theory]
        [InlineData(74, "06:01")]
        [InlineData(75, null)]
        public void PreFinalGlobalSoTocaSeCaiDepoisDoInicioDoHorario(int minutos, string esperado)
        {
            _cenario.Configuracao.Alterar(atual => atual.ComPadraoGlobal(new ConfiguracaoBip(minutosPreFinal: minutos)));

            IEnumerable<string> preFinais = _cenario.Grade
                .ObterBips(CenarioDeGrade.Segunda, CenarioDeGrade.Segunda.Add(CenarioDeGrade.Hora("07:15")))
                .Where(bip => bip.Tipo == TipoBip.PreFinal)
                .Select(bip => bip.Momento.ToString("HH:mm"));

            Assert.Equal(esperado == null ? new string[0] : new[] { esperado }, preFinais);
        }

        [Fact]
        public void EncurtarOHorarioAbaixoDaMinutagemDeleERecusado()
        {
            _cenario.Grade.ConfigurarPreFinal(_cenario.Primeiro, null, 40, false);

            Assert.Throws<ArgumentException>(() => _cenario.Grade.AtualizarHorario(
                _cenario.Primeiro, CenarioDeGrade.Hora("06:00"), CenarioDeGrade.Hora("06:40")));

            Assert.Equal(
                "06:00-07:15",
                _cenario.Configuracao.Atual.Grade.ObterHorario(_cenario.Primeiro).ToString());
        }
    }
}
