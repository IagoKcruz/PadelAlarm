using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Grade;
using PadelAlarm.Desktop.Telas;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests.Interface
{
    public class TelaDeGradeTests
    {
        private readonly CenarioDaInterface _cenario = new CenarioDaInterface();

        [Fact]
        public void AoAbrirOHorarioEmAndamentoFicaNoMeioEDepoisARolagemNaoMexeSozinha()
        {
            for (int hora = 9; hora < 23; hora++)
            {
                _cenario.Base.Grade.AdicionarHorario(System.TimeSpan.FromHours(hora), System.TimeSpan.FromHours(hora + 1));
            }

            _cenario.Base.Grade.ReplicarParaSemana();
            _cenario.Base.Relogio.Agora = CenarioDeGrade.Segunda.AddHours(15.5);
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeGrade tela = _cenario.CriarTelaDeGrade())
                {
                    tela.Size = new Size(1200, 520);
                    tela.CentralizarAgora();

                    // Duas linhas do cenario e as que comecam das 9 as 14 vem antes.
                    Assert.True(tela.Matriz.EstaEmAndamento(8));
                    Rectangle linha = tela.Matriz.Geometria.ObterHorario(8);
                    int meio = (tela.Matriz.Geometria.AlturaDoCabecalho + tela.Matriz.ClientSize.Height) / 2;
                    Assert.InRange(linha.Y + (linha.Height / 2), meio - 2, meio + 2);

                    tela.Rolar(120);
                    int rolada = tela.Matriz.Geometria.ObterHorario(8).Y;
                    _cenario.Base.Relogio.Agora = CenarioDeGrade.Segunda.AddHours(16);
                    tela.Atualizar();
                    Assert.False(tela.Matriz.EstaEmAndamento(8));
                    Assert.True(tela.Matriz.EstaEmAndamento(9));
                    Assert.Equal(rolada, tela.Matriz.Geometria.ObterHorario(8).Y);

                    // No intervalo da noite, vai para o primeiro do dia seguinte.
                    _cenario.Base.Relogio.Agora = CenarioDeGrade.Segunda.AddHours(23.5);
                    tela.Atualizar();
                    tela.CentralizarAgora();
                    Assert.Equal(
                        tela.Matriz.Geometria.AlturaDoCabecalho, tela.Matriz.Geometria.ObterHorario(0).Y);
                }
            });
        }

        [Fact]
        public void CadaCheckBoxDesligaSoOQueDiz()
        {
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeGrade tela = _cenario.CriarTelaDeGrade())
                {
                    Clicar(tela, ElementoDaMatriz.BipFinal, DiaDaSemana.Terca);
                    Clicar(tela, ElementoDaMatriz.BipPreFinal, DiaDaSemana.Quarta);
                    Clicar(tela, ElementoDaMatriz.TodosOsBips, DiaDaSemana.Quinta);
                }
            });

            Assert.Equal(CheckState.Indeterminate, Marcacao(ElementoDaMatriz.TodosOsBips, DiaDaSemana.Terca));
            Assert.Equal(CheckState.Unchecked, Marcacao(ElementoDaMatriz.BipFinal, DiaDaSemana.Terca));
            Assert.Equal(CheckState.Checked, Marcacao(ElementoDaMatriz.BipPreFinal, DiaDaSemana.Terca));
            Assert.Equal(CheckState.Unchecked, Marcacao(ElementoDaMatriz.BipPreFinal, DiaDaSemana.Quarta));
            Assert.Equal(CheckState.Unchecked, Marcacao(ElementoDaMatriz.TodosOsBips, DiaDaSemana.Quinta));
        }

        [Fact]
        public void TodosPelaMetadeLigaOsDois()
        {
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeGrade tela = _cenario.CriarTelaDeGrade())
                {
                    Clicar(tela, ElementoDaMatriz.BipFinal, DiaDaSemana.Terca);
                    Clicar(tela, ElementoDaMatriz.TodosOsBips, DiaDaSemana.Terca);
                }
            });

            Assert.Equal(CheckState.Checked, Marcacao(ElementoDaMatriz.TodosOsBips, DiaDaSemana.Terca));
        }

        [Fact]
        public void MensagemDoHorarioDoDiaSoAnunciaOQueMudou()
        {
            Horario molde = _cenario.Estado(DiaDaSemana.Terca).Horario;
            Assert.Contains(
                "continua", TelaDeGrade.DescreverHorarioDoDia(molde, _cenario.Estado(DiaDaSemana.Terca), DiaDaSemana.Terca));

            _cenario.Base.Grade.AlterarHorarioNoDia(
                molde.Id, DiaDaSemana.Terca, new System.TimeSpan(6, 15, 0), molde.Fim);
            EstadoDaCelula proprio = _cenario.Estado(DiaDaSemana.Terca);
            Assert.Contains("só neste dia", TelaDeGrade.DescreverHorarioDoDia(molde, proprio, DiaDaSemana.Terca));

            _cenario.Base.Grade.AlterarHorarioNoDia(molde.Id, DiaDaSemana.Terca, molde.Inicio, molde.Fim);
            Assert.Contains("voltou a ser o do molde", TelaDeGrade.DescreverHorarioDoDia(
                proprio.Horario, _cenario.Estado(DiaDaSemana.Terca), DiaDaSemana.Terca));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ReativarAvisaQuandoOsBipsSeguemDesligadosNoHorario(bool soManha)
        {
            ElementoDaMatriz bloco = soManha ? ElementoDaMatriz.Manha : ElementoDaMatriz.Dia;
            _cenario.Base.Grade.AplicarBip(
                _cenario.Base.Primeiro, DiaDaSemana.Terca, new AlteracaoDeBip(false, false, null, true));
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeGrade tela = _cenario.CriarTelaDeGrade())
                {
                    Clicar(tela, bloco, DiaDaSemana.Terca);
                    Clicar(tela, bloco, DiaDaSemana.Terca);

                    Assert.Contains("1 horário continua com bip desligado", tela.Resultado);
                    Assert.DoesNotContain("reativado", tela.Resultado);
                }
            });

            Assert.False(_cenario.Estado(DiaDaSemana.Terca).Configuracao.FinalLigado);
        }

        [Fact]
        public void CadeadoFechaEAbre()
        {
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeGrade tela = _cenario.CriarTelaDeGrade())
                {
                    Clicar(tela, ElementoDaMatriz.TodosOsBips, DiaDaSemana.Terca);
                    Clicar(tela, ElementoDaMatriz.Cadeado, DiaDaSemana.Terca);
                    Assert.True(_cenario.Estado(DiaDaSemana.Terca).CadeadoFechado);

                    Clicar(tela, ElementoDaMatriz.Cadeado, DiaDaSemana.Terca);
                    Assert.Contains("voltou", tela.Resultado);
                }
            });

            Assert.False(_cenario.Estado(DiaDaSemana.Terca).CadeadoFechado);
            Assert.True(_cenario.Estado(DiaDaSemana.Terca).Configuracao.FinalLigado);
        }

        [Fact]
        public void CliqueNaCelulaTravadaAvisaENaoMuda()
        {
            _cenario.Base.Grade.DefinirCadeado(_cenario.Base.Primeiro, DiaDaSemana.Terca, true);
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeGrade tela = _cenario.CriarTelaDeGrade())
                {
                    Clicar(tela, ElementoDaMatriz.TodosOsBips, DiaDaSemana.Terca);
                    Clicar(tela, ElementoDaMatriz.BipFinal, DiaDaSemana.Terca);
                    Clicar(tela, ElementoDaMatriz.BipPreFinal, DiaDaSemana.Terca);
                }
            });

            Assert.Equal(3, _cenario.Mensageiro.Mensagens.Count);
            Assert.All(_cenario.Mensageiro.Mensagens, texto => Assert.Contains("cadeado fechado na terça", texto));
            Assert.Equal(CheckState.Checked, Marcacao(ElementoDaMatriz.TodosOsBips, DiaDaSemana.Terca));
        }

        [Fact]
        public void MenuDaCelulaTravadaAvisaENaoMudaOHorarioDoDia()
        {
            Mudar(DiaDaSemana.Terca, "06:00", "07:00");
            _cenario.Base.Grade.DefinirCadeado(_cenario.Base.Primeiro, DiaDaSemana.Terca, true);
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeGrade tela = _cenario.CriarTelaDeGrade())
                {
                    Clicar(tela, ElementoDaMatriz.Menu, DiaDaSemana.Terca);
                    ItemVoltar(tela).PerformClick();
                    tela.ItensDoMenu.Cast<ToolStripItem>()
                        .Single(item => item.AccessibleName == "Mudar início e fim neste dia")
                        .PerformClick();
                }
            });

            Assert.Equal(2, _cenario.Mensageiro.Mensagens.Count);
            Assert.All(_cenario.Mensageiro.Mensagens, texto => Assert.Contains("Abra o cadeado antes", texto));
            Assert.Equal("06:00-07:00", _cenario.Estado(DiaDaSemana.Terca).Horario.ToString());
        }

        [Fact]
        public void DiaComTudoTravadoDizQueNadaMudou()
        {
            _cenario.Base.Grade.DefinirCadeado(_cenario.Base.Primeiro, DiaDaSemana.Terca, true);
            _cenario.Base.Grade.DefinirCadeado(_cenario.Base.Segundo, DiaDaSemana.Terca, true);
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeGrade tela = _cenario.CriarTelaDeGrade())
                {
                    Clicar(tela, ElementoDaMatriz.Dia, DiaDaSemana.Terca);
                    Assert.Contains("nada mudou", tela.Resultado);
                    Assert.DoesNotContain("desativado", tela.Resultado);
                }
            });
        }

        [Fact]
        public void ColunaDoDiaDesativaReativaEAvisaDosCadeados()
        {
            _cenario.Base.Grade.DefinirCadeado(_cenario.Base.Primeiro, DiaDaSemana.Terca, true);
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeGrade tela = _cenario.CriarTelaDeGrade())
                {
                    Clicar(tela, ElementoDaMatriz.Dia, DiaDaSemana.Terca);
                    Assert.Contains("1 horário com cadeado", tela.Resultado);
                    Assert.False(_cenario.Base.Efetiva(_cenario.Base.Segundo, DiaDaSemana.Terca).FinalLigado);

                    Clicar(tela, ElementoDaMatriz.Dia, DiaDaSemana.Terca);
                    Assert.True(_cenario.Base.Efetiva(_cenario.Base.Segundo, DiaDaSemana.Terca).FinalLigado);

                    Clicar(tela, ElementoDaMatriz.Dia, DiaDaSemana.Quarta);
                    Assert.DoesNotContain("cadeado", tela.Resultado);
                }
            });
        }

        [Fact]
        public void FalhaAoGravarMostraMensagemEMantemOEstado()
        {
            _cenario.Base.Repository.FalhaAoSalvar = new IOException("em uso");
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeGrade tela = _cenario.CriarTelaDeGrade())
                {
                    Clicar(tela, ElementoDaMatriz.TodosOsBips, DiaDaSemana.Terca);
                }
            });

            Assert.Contains("em uso", Assert.Single(_cenario.Mensageiro.Mensagens));
            Assert.True(_cenario.Estado(DiaDaSemana.Terca).Configuracao.FinalLigado);
        }

        [Fact]
        public void ManhaETardeMexemSoNasFaixasDelas()
        {
            int meioDia = Cadastrar("12:00", "13:15");
            int noite = Cadastrar("18:00", "19:15");
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeGrade tela = _cenario.CriarTelaDeGrade())
                {
                    Clicar(tela, ElementoDaMatriz.Manha, DiaDaSemana.Terca);
                    Assert.Equal(new[] { false, true, true }, FinaisDaTerca(_cenario.Base.Primeiro, meioDia, noite));

                    Clicar(tela, ElementoDaMatriz.Tarde, DiaDaSemana.Terca);
                    Assert.Equal(new[] { false, false, true }, FinaisDaTerca(_cenario.Base.Primeiro, meioDia, noite));

                    Clicar(tela, ElementoDaMatriz.Manha, DiaDaSemana.Terca);
                    Assert.Contains("reativado", tela.Resultado);
                    Assert.Equal(new[] { true, false, true }, FinaisDaTerca(_cenario.Base.Primeiro, meioDia, noite));
                }
            });
        }

        [Fact]
        public void ManhaAvisaDosCadeadosETardeSemHorarioExplica()
        {
            _cenario.Base.Grade.DefinirCadeado(_cenario.Base.Primeiro, DiaDaSemana.Terca, true);
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeGrade tela = _cenario.CriarTelaDeGrade())
                {
                    Clicar(tela, ElementoDaMatriz.Manha, DiaDaSemana.Terca);
                    Assert.Contains("1 horário com cadeado", tela.Resultado);

                    Clicar(tela, ElementoDaMatriz.Tarde, DiaDaSemana.Terca);
                    Assert.Contains("não há horário", tela.Resultado);
                }
            });
        }

        [Fact]
        public void MenuDaCelulaVoltaAoMoldeSoNaqueleDia()
        {
            Mudar(DiaDaSemana.Terca, "06:00", "07:00");
            Mudar(DiaDaSemana.Quarta, "06:00", "07:00");
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeGrade tela = _cenario.CriarTelaDeGrade())
                {
                    Clicar(tela, ElementoDaMatriz.Menu, DiaDaSemana.Segunda);
                    Assert.False(ItemVoltar(tela).Enabled);

                    Clicar(tela, ElementoDaMatriz.Menu, DiaDaSemana.Terca);
                    Assert.Equal("Terça, 06:00-07:00", tela.ItensDoMenu[0].Text);
                    ItemVoltar(tela).PerformClick();
                }
            });

            Assert.False(_cenario.Estado(DiaDaSemana.Terca).DifereDoMolde);
            Assert.True(_cenario.Estado(DiaDaSemana.Quarta).DifereDoMolde);
        }

        [Fact]
        public void FaixaDaCelulaMostraOHorarioDoDia()
        {
            Mudar(DiaDaSemana.Terca, "06:00", "07:00");
            _cenario.Base.Grade.AplicarBip(
                _cenario.Base.Primeiro, DiaDaSemana.Quarta, new AlteracaoDeBip(minutosPreFinal: 15));

            Assert.Equal("06:00-07:00", TextoDaCelula.ObterFaixa(_cenario.Estado(DiaDaSemana.Terca))[0]);
            Assert.Equal("pré-final 15 min", TextoDaCelula.ObterFaixa(_cenario.Estado(DiaDaSemana.Quarta))[0]);
            Assert.Empty(TextoDaCelula.ObterFaixa(_cenario.Estado(DiaDaSemana.Quinta)));
        }

        [Theory]
        [InlineData(1366, 15)]
        [InlineData(1100, 15)]
        [InlineData(815, 15)]
        [InlineData(1366, 20)]
        public void CliqueNoCentroDeCadaAreaEncontraOAlvo(int largura, int alturaDaFonte)
        {
            GeometriaDaMatriz geometria = new GeometriaDaMatriz(alturaDaFonte, largura, 0, new[] { false, true });
            foreach (DiaDaSemana dia in Calendario.DiasDaSemana)
            {
                Rectangle celula = geometria.ObterCelula(1, dia);
                Rectangle cadeado = geometria.ObterCadeado(1, dia);
                Rectangle menu = geometria.ObterMenu(1, dia);
                Assert.True(celula.Contains(cadeado) && celula.Contains(menu) && !cadeado.IntersectsWith(menu));
                Assert.True(cadeado.Y >= geometria.ObterFaixa(1, dia).Bottom && menu.Y >= geometria.ObterFaixa(1, dia).Bottom);
                Rectangle[] caixas = new[]
                    {
                        ElementoDaMatriz.TodosOsBips, ElementoDaMatriz.BipFinal, ElementoDaMatriz.BipPreFinal
                    }
                    .Select(elemento => geometria.ObterCheckBox(1, dia, elemento))
                    .ToArray();
                Assert.All(caixas, caixa => Assert.True(celula.Contains(caixa)
                    && !caixa.IntersectsWith(cadeado) && !caixa.IntersectsWith(menu)));
                Assert.False(caixas[0].IntersectsWith(caixas[1]) || caixas[1].IntersectsWith(caixas[2]));
            }
        }

        [Fact]
        public void MatrizLocalizaOAlvoPeloPonto()
        {
            ThreadDeTela.Executar(() =>
            {
                using (MatrizDaGrade matriz = new MatrizDaGrade())
                {
                    matriz.Size = new Size(1300, 600);
                    MontadorDaMatriz montador =
                        new MontadorDaMatriz(_cenario.Base.Configuracao, _cenario.Base.Grade);
                    matriz.Mostrar(montador.Montar(), DiaDaSemana.Segunda, null);
                    GeometriaDaMatriz geometria = new GeometriaDaMatriz(
                        matriz.Font.Height, 1300 - SystemInformation.VerticalScrollBarWidth, 0);

                    AlvoDaMatriz cadeado = matriz.LocalizarAlvo(Centro(geometria.ObterCadeado(1, DiaDaSemana.Domingo)));
                    AlvoDaMatriz dia = matriz.LocalizarAlvo(Centro(geometria.ObterBotaoDoCabecalho(DiaDaSemana.Sexta, ElementoDaMatriz.Tarde)));
                    AlvoDaMatriz menu = matriz.LocalizarAlvo(Centro(geometria.ObterMenu(0, DiaDaSemana.Quarta)));

                    Assert.True(cadeado.EhIgual(new AlvoDaMatriz(ElementoDaMatriz.Cadeado, 1, DiaDaSemana.Domingo)));
                    Assert.True(dia.EhIgual(new AlvoDaMatriz(ElementoDaMatriz.Tarde, -1, DiaDaSemana.Sexta)));
                    Assert.True(menu.EhIgual(new AlvoDaMatriz(ElementoDaMatriz.Menu, 0, DiaDaSemana.Quarta)));
                }
            });
        }

        private static Point Centro(Rectangle area)
        {
            return new Point(area.X + (area.Width / 2), area.Y + (area.Height / 2));
        }

        private static void Clicar(TelaDeGrade tela, ElementoDaMatriz elemento, DiaDaSemana dia)
        {
            tela.Acionar(new AlvoDaMatriz(elemento, 0, dia), Point.Empty);
        }

        private static ToolStripItem ItemVoltar(TelaDeGrade tela)
        {
            return tela.ItensDoMenu.Cast<ToolStripItem>().Single(item => item.AccessibleName == "Voltar ao molde");
        }

        private int Cadastrar(string inicio, string fim)
        {
            int id = _cenario.Base.Grade.AdicionarHorario(CenarioDeGrade.Hora(inicio), CenarioDeGrade.Hora(fim)).Id;
            _cenario.Base.Grade.ReplicarParaSemana();
            return id;
        }

        private void Mudar(DiaDaSemana dia, string inicio, string fim)
        {
            _cenario.Base.Grade.AlterarHorarioNoDia(
                _cenario.Base.Primeiro, dia, CenarioDeGrade.Hora(inicio), CenarioDeGrade.Hora(fim));
        }

        private bool[] FinaisDaTerca(params int[] horarios)
        {
            return horarios.Select(id => _cenario.Base.Efetiva(id, DiaDaSemana.Terca).FinalLigado).ToArray();
        }

        private CheckState Marcacao(ElementoDaMatriz elemento, DiaDaSemana dia)
        {
            return MarcacaoDaCelula.Obter(elemento, _cenario.Estado(dia).Configuracao);
        }
    }
}
