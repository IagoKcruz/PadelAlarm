using System;
using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Controles
{
    /// <summary>Resultado da ultima acao, no canto inferior direito do pai. Some sozinho e nao recebe foco.</summary>
    internal sealed class Toast : Label
    {
        internal const int DuracaoEmMilissegundos = 3000;

        private const TextFormatFlags Formato =
            TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

        private readonly Timer _timer;

        public Toast(int duracaoEmMilissegundos = DuracaoEmMilissegundos)
        {
            // Sem AccessibleName: o nome lido pelo leitor de tela precisa ser o proprio texto.
            Name = "ResultadoDaAcao";
            AccessibleRole = AccessibleRole.Alert;
            AutoSize = false;
            UseMnemonic = false;
            Visible = false;
            Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
            BackColor = Aparencia.Fundo;
            ForeColor = Aparencia.TextoDeAviso;
            _timer = new Timer { Interval = duracaoEmMilissegundos };
            _timer.Tick += (remetente, argumentos) => Esconder();
        }

        /// <summary>Troca o que estiver na tela e recomeca a contagem. Texto vazio so esconde.</summary>
        public void Mostrar(string texto)
        {
            Esconder();
            if (string.IsNullOrEmpty(texto))
            {
                return;
            }

            Text = texto;
            Posicionar();
            Visible = true;

            // O Windows Forms muda a ordem do controle que aparece pela primeira vez.
            BringToFront();
            _timer.Start();
            if (IsHandleCreated)
            {
                AccessibilityNotifyClients(AccessibleEvents.SystemAlert, -1);
            }
        }

        public void Esconder()
        {
            _timer.Stop();
            Visible = false;
        }

        /// <summary>Sem isto o clique em cima do aviso nao faria nada, e a celula de baixo continuaria coberta.</summary>
        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Esconder();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            Formas.Desenhar(
                e.Graphics, ClientRectangle, Font.Height * 0.65F, Aparencia.FundoDeAviso, Aparencia.BordaDeAviso);
            TextRenderer.DrawText(
                e.Graphics,
                Text,
                Font,
                Rectangle.Inflate(ClientRectangle, -Font.Height, -Font.Height * 2 / 3),
                ForeColor,
                Formato);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Dispose();
            }

            base.Dispose(disposing);
        }

        private void Posicionar()
        {
            int margem = Font.Height * 3 / 2;
            Size area = Parent.ClientSize;
            int maximo = Math.Max(1, Math.Min(Font.Height * 32, area.Width - (margem * 2)) - (Font.Height * 2));
            Size texto = TextRenderer.MeasureText(Text, Font, new Size(maximo, int.MaxValue), Formato);
            Size tamanho = new Size(texto.Width + (Font.Height * 2), texto.Height + (Font.Height * 2 / 3 * 2));
            Bounds = new Rectangle(
                new Point(area.Width - margem - tamanho.Width, area.Height - margem - tamanho.Height), tamanho);
        }
    }
}
