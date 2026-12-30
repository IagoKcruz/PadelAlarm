using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Telas;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests.Interface
{
    public class TelaDeCadastroTests
    {
        private readonly CenarioDaInterface _cenario = new CenarioDaInterface();

        [Fact]
        public void ListaAcompanhaOCadastroEContaOsDiasProprios()
        {
            _cenario.Base.Grade.AlterarHorarioNoDia(
                _cenario.Base.Primeiro, DiaDaSemana.Terca, CenarioDeGrade.Hora("06:15"), CenarioDeGrade.Hora("07:15"));
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeCadastro tela = _cenario.CriarTelaDeCadastro())
                {
                    Assert.Contains("terça 06:15-07:15", tela.Linhas.First().Item.Dias);

                    _cenario.Base.Grade.AdicionarHorario(CenarioDeGrade.Hora("05:00"), CenarioDeGrade.Hora("06:00"));
                    Assert.Equal(
                        new[] { "05:00-06:00", "06:00-07:15", "07:15-08:30" },
                        tela.Linhas.Select(linha => linha.Item.Horario.ToString()));
                    Assert.StartsWith("Ainda não toca", tela.Linhas.First().Item.Dias);

                    tela.ReplicarParaSemana();
                    Assert.Equal("Igual de segunda a domingo.", tela.Linhas.First().Item.Dias);
                }
            });
        }

        [Fact]
        public void MinutosPropriosDeUmDiaAparecemNoCadastro()
        {
            _cenario.Base.Grade.AplicarBip(
                _cenario.Base.Primeiro, DiaDaSemana.Terca, new AlteracaoDeBip(minutosPreFinal: 25));
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeCadastro tela = _cenario.CriarTelaDeCadastro())
                {
                    Assert.Contains("terça (pré-final 25 min antes)", tela.Linhas.First().Item.Dias);
                }
            });
        }

        [Fact]
        public void RemoverComCelulaTravadaRecusaEDizOsDias()
        {
            _cenario.Base.Grade.DefinirCadeado(_cenario.Base.Primeiro, DiaDaSemana.Terca, true);
            _cenario.Base.Grade.DefinirCadeado(_cenario.Base.Primeiro, DiaDaSemana.Sabado, true);
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeCadastro tela = _cenario.CriarTelaDeCadastro())
                {
                    tela.Remover(tela.Linhas.First().Item.Horario);
                    Assert.Equal(2, tela.Linhas.Count());

                    tela.RestaurarPadrao(tela.Linhas.First().Item.Horario);
                    Assert.EndsWith("2 células travadas não mudaram.", tela.Resultado);
                }
            });

            Assert.Contains("na terça e no sábado", Assert.Single(_cenario.Mensageiro.Mensagens));
        }

        [Fact]
        public void PeriodoGuardadoPeloCadeadoApareceComoDiaDiferente()
        {
            _cenario.Base.Grade.DefinirCadeado(_cenario.Base.Primeiro, DiaDaSemana.Terca, true);
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeCadastro tela = _cenario.CriarTelaDeCadastro())
                {
                    Assert.Equal("Igual de segunda a domingo.", tela.Linhas.First().Item.Dias);

                    _cenario.Base.Grade.AtualizarHorario(
                        _cenario.Base.Primeiro, CenarioDeGrade.Hora("05:00"), CenarioDeGrade.Hora("06:00"));
                    Assert.Equal("Dias diferentes: terça 06:00-07:15.", tela.Linhas.First().Item.Dias);
                }
            });
        }

        [Fact]
        public void VoltarAoPadraoGlobalERemoverContinuamDisponiveis()
        {
            _cenario.Base.Grade.AplicarBip(
                _cenario.Base.Primeiro,
                DiaDaSemana.Segunda,
                new AlteracaoDeBip(minutosPreFinal: 20, aplicarEmTodosOsDias: true));
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeCadastro tela = _cenario.CriarTelaDeCadastro())
                {
                    LinhaDoCadastro linha = tela.Linhas.First();
                    Assert.Contains("20 min", linha.Item.Bips);
                    tela.RestaurarPadrao(linha.Item.Horario);
                    Assert.Contains("10 min", tela.Linhas.First().Item.Bips);

                    tela.Remover(linha.Item.Horario);
                    Assert.Equal("07:15-08:30", tela.Linhas.Single().Item.Horario.ToString());
                }
            });
        }
    }
}
