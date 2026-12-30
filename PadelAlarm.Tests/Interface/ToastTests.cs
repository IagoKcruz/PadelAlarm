using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Bandeja;
using PadelAlarm.Desktop.Controles;
using PadelAlarm.Desktop.Grade;
using PadelAlarm.Desktop.Telas;
using Xunit;

namespace PadelAlarm.Tests.Interface
{
    public class ToastTests
    {
        private readonly CenarioDaInterface _cenario = new CenarioDaInterface();

        [Fact]
        public void ApareceNoCantoSemFocoNemRepintarAGradeInteira()
        {
            NaJanela(janela =>
            {
                Toast toast = Obter(janela);
                MatrizDaGrade matriz = (MatrizDaGrade)janela.Controls.Find("Matriz", true).Single();
                matriz.Focus();
                Control comFoco = janela.ActiveControl;
                Size tamanho = matriz.Size;
                bool repintouTudo = false;
                matriz.Invalidated += (remetente, argumentos) =>
                    repintouTudo |= argumentos.InvalidRect.Height >= matriz.Height;

                toast.Mostrar("Feito.");
                Application.DoEvents();

                Assert.True(toast.Visible);
                Assert.Equal(0, janela.Controls.GetChildIndex(toast));
                Assert.Same(comFoco, janela.ActiveControl);
                Assert.False(toast.CanSelect);
                Assert.Equal(tamanho, matriz.Size);
                Assert.False(repintouTudo);
                Assert.True(janela.ClientRectangle.Contains(toast.Bounds));
                Assert.True(toast.Left > janela.ClientSize.Width / 2 && toast.Top > janela.ClientSize.Height / 2);
                Assert.Equal(AccessibleRole.Alert, toast.AccessibilityObject.Role);
                Assert.Equal("Feito.", toast.AccessibilityObject.Name);
            });
        }

        [Fact]
        public void AcaoNaGradeMostraEDesligarOModoEsconde()
        {
            NaJanela(janela =>
            {
                Toast toast = Obter(janela);
                TelaDeGrade tela = Descendente<TelaDeGrade>(janela);
                AlvoDaMatriz dia = tela.Matriz.Alvos.First(alvo =>
                    alvo.Elemento == ElementoDaMatriz.Dia && alvo.Dia == DiaDaSemana.Terca);

                tela.Acionar(dia, Point.Empty);
                Assert.True(toast.Visible);
                Assert.Equal(tela.Resultado, toast.Text);

                janela.ModoEdicao.Desligar();
                Assert.False(toast.Visible);

                janela.ModoEdicao.Ligar();
                janela.MostrarTela(1);
                janela.MostrarTela(0);
                Assert.False(toast.Visible);
            });
        }

        [Fact]
        public void OCliqueSobreOAvisoChegaNaGrade()
        {
            NaJanela(janela =>
            {
                Toast toast = Obter(janela);
                MatrizDaGrade matriz = (MatrizDaGrade)janela.Controls.Find("Matriz", true).Single();
                // WindowFromPoint olha a area de trabalho inteira, e os outros processos de teste poem janelas no mesmo lugar.
                janela.TopMost = true;
                toast.Mostrar("Feito.");
                Application.DoEvents();
                Point centro = toast.PointToScreen(new Point(toast.Width / 2, toast.Height / 2));
                Assert.True(matriz.RectangleToScreen(matriz.ClientRectangle).Contains(centro));

                IntPtr posicao = (IntPtr)((centro.Y << 16) | (centro.X & 0xFFFF));
                Assert.Equal((IntPtr)(-1), SendMessage(toast.Handle, 0x0084, IntPtr.Zero, posicao));
                Assert.Equal(matriz.Handle, WindowFromPoint(centro));
                Assert.True(toast.Visible);
            });
        }

        [Fact]
        public void NovoSubstituiERecomecaAContagemEDepoisSome()
        {
            ThreadDeTela.Executar(() =>
            {
                using (Form janela = CriarJanela())
                using (Toast toast = new Toast(600))
                {
                    janela.Controls.Add(toast);
                    janela.Show();
                    toast.Mostrar("primeiro");
                    Esperar(400);
                    toast.Mostrar("segundo");
                    Esperar(400);
                    Assert.True(toast.Visible);
                    Assert.Equal("segundo", toast.Text);

                    Esperar(600);
                    Assert.False(toast.Visible);

                    toast.Mostrar("terceiro");
                    toast.Mostrar(string.Empty);
                    Assert.False(toast.Visible);
                }
            });
        }

        [Fact]
        public void TextoLongoQuebraDentroDaJanelaEDuraTresSegundos()
        {
            ThreadDeTela.Executar(() =>
            {
                using (Form janela = CriarJanela())
                using (Toast toast = new Toast())
                {
                    janela.Controls.Add(toast);
                    janela.Show();
                    toast.Mostrar("curto");
                    int umaLinha = toast.Height;
                    toast.Mostrar(string.Join(" ", Enumerable.Repeat("células travadas", 20)));
                    Assert.True(toast.Height > umaLinha);
                    Assert.True(janela.ClientRectangle.Contains(toast.Bounds));
                }
            });

            Assert.Equal(3000, Toast.DuracaoEmMilissegundos);
        }

        [Fact]
        public void FecharAJanelaComOAvisoNaTelaNaoDeixaTimer()
        {
            ThreadDeTela.Executar(() =>
            {
                Toast toast = new Toast(50);
                using (Form janela = CriarJanela())
                {
                    janela.Controls.Add(toast);
                    janela.Show();
                    toast.Mostrar("aviso");
                }

                int mudancas = 0;
                toast.VisibleChanged += (remetente, argumentos) => mudancas++;
                Esperar(200);
                Assert.True(toast.IsDisposed);
                Assert.Equal(0, mudancas);
            });
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr janela, int mensagem, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern IntPtr WindowFromPoint(Point ponto);

        private static Form CriarJanela()
        {
            return new Form
            {
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-20000, -20000),
                ShowInTaskbar = false,
                ClientSize = new Size(600, 400)
            };
        }

        private static void Esperar(int milissegundos)
        {
            Stopwatch tempo = Stopwatch.StartNew();
            while (tempo.ElapsedMilliseconds < milissegundos)
            {
                Application.DoEvents();
                Thread.Sleep(10);
            }
        }

        private static Toast Obter(Control janela)
        {
            return (Toast)janela.Controls.Find("ResultadoDaAcao", true).Single();
        }

        private static T Descendente<T>(Control pai)
            where T : Control
        {
            return pai.Controls.Cast<Control>()
                .Select(filho => filho as T ?? Descendente<T>(filho))
                .FirstOrDefault(achado => achado != null);
        }

        private void NaJanela(Action<JanelaPrincipal> acao)
        {
            ThreadDeTela.Executar(() =>
            {
                using (AplicativoNaBandeja aplicativo = _cenario.CriarAplicativo())
                {
                    aplicativo.Iniciar();
                    aplicativo.Janela.ModoEdicao.Ligar();
                    Application.DoEvents();
                    acao(aplicativo.Janela);
                }
            });
        }
    }
}
