using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Bandeja;
using PadelAlarm.Desktop.Controles;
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
        public void SoOQueAindaNaoTocaVemMarcadoEOBotaoConta()
        {
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeCadastro tela = _cenario.CriarTelaDeCadastro())
                {
                    Botao botao = BotaoDeReplicar(tela);
                    Assert.DoesNotContain(tela.Linhas, linha => linha.Marcado);
                    Assert.False(botao.Enabled);
                    Assert.Equal("Configurar para os dias da semana", botao.Text);

                    Clicar(tela.Linhas.Last());
                    Adicionar("10:00", "11:15");
                    Assert.Equal(new[] { false, true, true }, tela.Linhas.Select(linha => linha.Marcado));
                    Assert.True(botao.Enabled);
                    Assert.Equal("Configurar para os dias da semana (2)", botao.Text);
                    Assert.Equal(botao.Text, botao.AccessibleName);
                    Assert.Equal("ConfigurarParaOsDiasDaSemana", botao.Name);

                    // Uma gravacao vinda da grade nao desfaz a escolha.
                    Clicar(tela.Linhas.Last());
                    _cenario.Base.Grade.DesativarDia(DiaDaSemana.Terca);
                    Assert.Equal(new[] { false, true, false }, tela.Linhas.Select(linha => linha.Marcado));

                    // Marca esquecida nao espera a proxima pessoa.
                    _cenario.ModoEdicao.Desligar();
                    Assert.Equal(new[] { false, false, true }, tela.Linhas.Select(linha => linha.Marcado));
                }
            });
        }

        [Fact]
        public void SemNenhumHorarioAAbaJaAbreComOAvisoDeCadastroVazio()
        {
            _cenario.Base.Grade.RemoverHorario(_cenario.Base.Primeiro);
            _cenario.Base.Grade.RemoverHorario(_cenario.Base.Segundo);
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeCadastro tela = _cenario.CriarTelaDeCadastro())
                {
                    Assert.Single(tela.Controls.Find("ListaVazia", true));

                    _cenario.Base.Grade.AdicionarHorario(CenarioDeGrade.Hora("05:00"), CenarioDeGrade.Hora("06:00"));
                    Assert.Empty(tela.Controls.Find("ListaVazia", true));
                }
            });
        }

        [Fact]
        public void SemMarcadosNaoPerguntaNemGrava()
        {
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeCadastro tela = _cenario.CriarTelaDeCadastro())
                {
                    int gravacoes = _cenario.Base.Repository.QuantidadeDeGravacoes;
                    tela.ReplicarParaSemana();
                    Assert.Equal(gravacoes, _cenario.Base.Repository.QuantidadeDeGravacoes);
                }
            });

            Assert.Empty(_cenario.Mensageiro.Perguntas);
        }

        [Fact]
        public void PerguntaDizHorariosDiasETravadasEMudaSoOsMarcados()
        {
            int primeiro = _cenario.Base.Primeiro;
            Mudar(primeiro, DiaDaSemana.Terca, "06:15", "07:15");
            Mudar(primeiro, DiaDaSemana.Sexta, "06:15", "07:15");
            _cenario.Base.Grade.DefinirCadeado(primeiro, DiaDaSemana.Sexta, true);
            Mudar(_cenario.Base.Segundo, DiaDaSemana.Quinta, "07:30", "08:30");
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeCadastro tela = _cenario.CriarTelaDeCadastro())
                {
                    Clicar(tela.Linhas.First());
                    _cenario.Mensageiro.Resposta = false;
                    BotaoDeReplicar(tela).PerformClick();
                    Assert.Contains("terça 06:15-07:15", tela.Linhas.First().Item.Dias);
                    Assert.True(tela.Linhas.First().Marcado);

                    _cenario.Mensageiro.Resposta = true;
                    BotaoDeReplicar(tela).PerformClick();
                    Assert.Equal("Dias diferentes: sexta 06:15-07:15.", tela.Linhas.First().Item.Dias);
                    Assert.Equal("Dias diferentes: quinta 07:30-08:30.", tela.Linhas.Last().Item.Dias);
                    Assert.False(tela.Linhas.First().Marcado);
                    Assert.False(BotaoDeReplicar(tela).Enabled);
                    Assert.EndsWith("1 célula travada não mudou.", tela.Resultado);
                }
            });

            Assert.Equal(2, _cenario.Mensageiro.Perguntas.Count);
            string[] frases = _cenario.Mensageiro.Perguntas[0]
                .Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries);
            Assert.Equal("Configurar 1 horário para 6 dias da semana?", frases[0]);
            Assert.StartsWith("O que esses dias têm de próprio será apagado", frases[1]);
            Assert.Equal("1 célula travada não será alterada.", frases[2]);
        }

        [Fact]
        public void HorarioNovoNaoFalaEmApagarNada()
        {
            Adicionar("10:00", "11:15");
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeCadastro tela = _cenario.CriarTelaDeCadastro())
                {
                    tela.ReplicarParaSemana();
                }
            });

            Assert.Equal("Configurar 1 horário para 7 dias da semana?", Assert.Single(_cenario.Mensageiro.Perguntas));
        }

        [Fact]
        public void ConflitoETudoTravadoAvisamSemPerguntar()
        {
            int primeiro = _cenario.Base.Primeiro;
            Mudar(primeiro, DiaDaSemana.Terca, "10:00", "11:15");
            Mudar(_cenario.Base.Segundo, DiaDaSemana.Terca, "06:30", "07:45");
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeCadastro tela = _cenario.CriarTelaDeCadastro())
                {
                    Clicar(tela.Linhas.First());
                    tela.ReplicarParaSemana();
                    Assert.Contains("06:00-07:15 de terça", Assert.Single(_cenario.Mensageiro.Mensagens));
                    Assert.True(tela.Linhas.First().Marcado);

                    foreach (DiaDaSemana dia in Calendario.DiasDaSemana)
                    {
                        _cenario.Base.Grade.DefinirCadeado(primeiro, dia, true);
                    }

                    tela.ReplicarParaSemana();
                }
            });

            Assert.StartsWith("Nada mudou: todas as células", _cenario.Mensageiro.Mensagens.Last());
            Assert.Empty(_cenario.Mensageiro.Perguntas);
        }

        /// <summary>A janela inteira: o aviso amarelo do topo e a linha vermelha somem sem ninguem trocar de aba.</summary>
        [Fact]
        public void DepoisDeReplicarOAvisoDoTopoEALinhaVermelhaSomemSozinhos()
        {
            const string Aviso = "ainda não toca";
            ThreadDeTela.Executar(() =>
            {
                using (AplicativoNaBandeja aplicativo = _cenario.CriarAplicativo())
                {
                    aplicativo.Iniciar();
                    aplicativo.Janela.ModoEdicao.Ligar();
                    aplicativo.Janela.MostrarTela(1);
                    Adicionar("10:00", "11:15");
                    Application.DoEvents();
                    Assert.Contains(TextosVisiveis(aplicativo.Janela), texto => texto.Contains(Aviso));
                    Assert.Contains(TextosVisiveis(aplicativo.Janela), texto => texto.StartsWith("Ainda não toca", StringComparison.Ordinal));

                    ((Botao)aplicativo.Janela.Controls.Find("ConfigurarParaOsDiasDaSemana", true).Single()).PerformClick();
                    Application.DoEvents();
                    Assert.DoesNotContain(
                        TextosVisiveis(aplicativo.Janela),
                        texto => texto.IndexOf(Aviso, StringComparison.OrdinalIgnoreCase) >= 0);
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

        private static Botao BotaoDeReplicar(TelaDeCadastro tela)
        {
            return (Botao)tela.Controls.Find("ConfigurarParaOsDiasDaSemana", true).Single();
        }

        /// <summary>Pelo mesmo caminho do leitor de tela, que termina no clique.</summary>
        private static void Clicar(LinhaDoCadastro linha)
        {
            linha.Controls.OfType<CaixaDeMarcar>().Single().AccessibilityObject.DoDefaultAction();
        }

        private static IEnumerable<string> TextosVisiveis(Control pai)
        {
            return pai.Controls.Cast<Control>()
                .Where(controle => controle.Visible)
                .SelectMany(controle => new[] { controle.Text }.Concat(TextosVisiveis(controle)));
        }

        private void Adicionar(string inicio, string fim)
        {
            _cenario.Base.Grade.AdicionarHorario(CenarioDeGrade.Hora(inicio), CenarioDeGrade.Hora(fim));
        }

        private void Mudar(int horarioId, DiaDaSemana dia, string inicio, string fim)
        {
            _cenario.Base.Grade.AlterarHorarioNoDia(
                horarioId, dia, CenarioDeGrade.Hora(inicio), CenarioDeGrade.Hora(fim));
        }
    }
}
