using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Bandeja;
using PadelAlarm.Desktop.Controles;
using PadelAlarm.Desktop.Grade;
using PadelAlarm.Desktop.Telas;
using Xunit;

namespace PadelAlarm.Tests.Interface
{
    public class ModoEdicaoTests
    {
        private const int WmClose = 0x0010;
        private const int WmKeyDown = 0x0100;
        private const int WmKeyUp = 0x0101;
        private const int WmChar = 0x0102;
        private const int WmMouseWheel = 0x020A;
        private const int WmLButtonDown = 0x0201;
        private const int WmLButtonUp = 0x0202;

        private readonly CenarioDaInterface _cenario = new CenarioDaInterface();
        private int _gravacoes;

        [Fact]
        public void DesligadoNenhumaParteDaGradeResponde()
        {
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeGrade tela = _cenario.CriarTelaDeGrade(false))
                {
                    Marcar();
                    foreach (AlvoDaMatriz alvo in tela.Matriz.Alvos)
                    {
                        tela.Acionar(alvo, Point.Empty);
                    }

                    Assert.Empty(tela.ItensDoMenu);
                }
            });

            VerificarQueNadaMudou();
        }

        [Fact]
        public void DesligadoOCadastroNaoResponde()
        {
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeCadastro tela = _cenario.CriarTelaDeCadastro(false))
                {
                    Horario horario = tela.Linhas.First().Item.Horario;
                    Marcar();
                    foreach (CaixaDeMarcar caixa in Descendentes(tela).OfType<CaixaDeMarcar>())
                    {
                        caixa.AccessibilityObject.DoDefaultAction();
                    }

                    Assert.DoesNotContain(tela.Linhas, linha => linha.Marcado);
                    tela.Linhas.First().Marcado = true;
                    foreach (Botao botao in Descendentes(tela).OfType<Botao>())
                    {
                        botao.PerformClick();
                    }

                    tela.ReplicarParaSemana();
                    tela.RestaurarPadrao(horario);
                    tela.Remover(horario);
                }
            });

            VerificarQueNadaMudou();
        }

        [Fact]
        public void DesligadoAsTeclasOMouseEARodaNaoMexemNaConfiguracao()
        {
            NaConfiguracao(false, (janela, tela) =>
            {
                Marcar();
                List<string> antes = Valores(tela);
                foreach (Control controle in Descendentes(tela).Where(controle => controle is ITravavel).ToList())
                {
                    Cutucar(controle);
                }

                Application.DoEvents();
                tela.TentarGravarPendencias();
                Assert.Equal(antes, Valores(tela));
            });

            VerificarQueNadaMudou();
            Assert.Empty(_cenario.Chamadas);
            Assert.Equal(0, _cenario.Seletor.Aberturas);
        }

        [Fact]
        public void LigadoOsMesmosControlesRespondem()
        {
            NaConfiguracao(true, (janela, tela) =>
            {
                Marcar();
                List<string> antes = Valores(tela);
                foreach (Control controle in Descendentes(tela).Where(controle => controle is ITravavel).ToList())
                {
                    Cutucar(controle);
                }

                Assert.NotEqual(antes, Valores(tela));
            });

            Assert.NotEqual(_gravacoes, _cenario.Base.Repository.QuantidadeDeGravacoes);
            Assert.NotEqual(0, _cenario.Seletor.Aberturas);
        }

        [Fact]
        public void DesligarGravaOQueEstavaPendente()
        {
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeConfiguracaoGlobal tela = _cenario.CriarTelaDeConfiguracao())
                {
                    Descendentes(tela).OfType<CampoNumerico>().Single().Text = "17";
                    tela.MoverVolume(35);
                    _cenario.ModoEdicao.Desligar();
                }
            });

            Assert.Equal(17, _cenario.Base.Configuracao.Atual.PadraoGlobal.MinutosPreFinal);
            Assert.Equal(35, _cenario.Base.Configuracao.Atual.Audio.VolumeMusica);
        }

        [Fact]
        public void SempreAbreDesligadoEFecharAJanelaDesliga()
        {
            ComAplicativo(aplicativo =>
            {
                Assert.False(aplicativo.Janela.ModoEdicao.Ligado);
                aplicativo.Janela.ModoEdicao.Ligar();
                SendMessage(aplicativo.Janela.Handle, WmClose, IntPtr.Zero, IntPtr.Zero);
                Assert.False(aplicativo.Janela.ModoEdicao.Ligado);

                aplicativo.Janela.Abrir();
                Assert.False(aplicativo.Janela.ModoEdicao.Ligado);
            });
        }

        [Fact]
        public void PausarPelaJanelaSoComOModoLigadoEPelaBandejaSempre()
        {
            ComAplicativo(aplicativo =>
            {
                Botao pausa = Descendentes(aplicativo.Janela).OfType<Botao>()
                    .Single(botao => botao.AccessibleName == "Pausar ou retomar os bips");
                pausa.PerformClick();
                Assert.False(_cenario.Agendador.Pausado);

                aplicativo.AlternarPausa();
                Assert.True(_cenario.Agendador.Pausado);

                aplicativo.Janela.ModoEdicao.Ligar();
                pausa.PerformClick();
                Assert.False(_cenario.Agendador.Pausado);
            });
        }

        [Fact]
        public void SoOBotaoDoCabecalhoDizEmTodasAsAbasQueOModoEstaLigado()
        {
            ComAplicativo(aplicativo =>
            {
                Botao botao = (Botao)aplicativo.Janela.Controls.Find("ModoEdicao", true).Single();
                Control conteudo = aplicativo.Janela.Controls.Find("Matriz", true).Single();
                int altura = conteudo.Height;
                Assert.Equal(EstiloDeBotao.Secundario, botao.Estilo);
                aplicativo.Janela.ModoEdicao.Ligar();
                Assert.InRange(altura - conteudo.Height, 0, 5);
                for (int aba = 0; aba < 5; aba++)
                {
                    aplicativo.Janela.MostrarTela(aba);
                    Assert.True(botao.Visible);
                    Assert.Equal(EstiloDeBotao.Edicao, botao.Estilo);
                    Assert.Empty(aplicativo.Janela.Controls.Find("FaixaDeEdicao", true));
                }

                aplicativo.Janela.ModoEdicao.Desligar();
                Assert.Equal(EstiloDeBotao.Secundario, botao.Estilo);
            });
        }

        private static IEnumerable<Control> Descendentes(Control pai)
        {
            return pai.Controls.Cast<Control>().SelectMany(filho => new[] { filho }.Concat(Descendentes(filho)));
        }

        private static List<string> Valores(Control tela)
        {
            return Descendentes(tela)
                .Where(controle => controle is ITravavel && !(controle is Botao))
                .Select(ObterValor)
                .ToList();
        }

        private static string ObterValor(Control controle)
        {
            switch (controle)
            {
                case CheckBox caixa:
                    return caixa.Checked.ToString();
                case BarraDeVolume barra:
                    return barra.Valor.ToString(CultureInfo.InvariantCulture);
                default:
                    return controle.Text;
            }
        }

        /// <summary>Mensagens do Windows, como as de um mouse e um teclado de verdade.</summary>
        private static void Cutucar(Control controle)
        {
            // No NumericUpDown quem recebe a digitacao e o campo de texto de dentro.
            Control alvo = controle is CampoNumerico ? controle.Controls[1] : controle;
            IntPtr meio = new IntPtr(((alvo.Height / 2) << 16) | (alvo.Width / 2));
            alvo.Focus();
            foreach (Keys tecla in new[] { Keys.Down, Keys.Up, Keys.Down, Keys.Space })
            {
                SendMessage(alvo.Handle, WmKeyDown, new IntPtr((int)tecla), IntPtr.Zero);
                SendMessage(alvo.Handle, WmKeyUp, new IntPtr((int)tecla), IntPtr.Zero);
            }

            SendMessage(alvo.Handle, WmChar, new IntPtr('7'), IntPtr.Zero);
            SendMessage(controle.Handle, WmMouseWheel, new IntPtr(-120 << 16), meio);
            if (!(controle is ListaSuspensa))
            {
                SendMessage(alvo.Handle, WmLButtonDown, new IntPtr(1), meio);
                SendMessage(alvo.Handle, WmLButtonUp, IntPtr.Zero, meio);
            }
        }

        private void Marcar()
        {
            _gravacoes = _cenario.Base.Repository.QuantidadeDeGravacoes;
        }

        private void VerificarQueNadaMudou()
        {
            Assert.Equal(_gravacoes, _cenario.Base.Repository.QuantidadeDeGravacoes);
            Assert.Empty(_cenario.Mensageiro.Mensagens);
        }

        private void NaConfiguracao(bool editando, Action<Form, TelaDeConfiguracaoGlobal> acao)
        {
            ThreadDeTela.Executar(() =>
            {
                using (TelaDeConfiguracaoGlobal tela = _cenario.CriarTelaDeConfiguracao(editando))
                using (Form janela = new Form
                {
                    StartPosition = FormStartPosition.Manual,
                    Location = new Point(-20000, -20000),
                    ShowInTaskbar = false
                })
                {
                    janela.Controls.Add(tela);
                    janela.Show();
                    acao(janela, tela);
                }
            });
        }

        private void ComAplicativo(Action<AplicativoNaBandeja> acao)
        {
            ThreadDeTela.Executar(() =>
            {
                using (AplicativoNaBandeja aplicativo = _cenario.CriarAplicativo())
                {
                    aplicativo.Iniciar();
                    acao(aplicativo);
                }
            });
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr janela, int mensagem, IntPtr wParam, IntPtr lParam);
    }
}
