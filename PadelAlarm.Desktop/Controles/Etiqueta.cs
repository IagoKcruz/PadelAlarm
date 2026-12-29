using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Controles
{
    /// <summary>Texto curto em uma pilula colorida, com uma bolinha na frente.</summary>
    internal sealed class Etiqueta : Label
    {
        private Color _corDoFundo = Aparencia.FundoLigado;

        public Etiqueta()
        {
            AutoSize = true;
            Padding = new Padding(24, 6, 12, 6);
        }

        public void Mostrar(string texto, Color corDoTexto, Color corDoFundo)
        {
            _corDoFundo = corDoFundo;
            ForeColor = corDoTexto;
            Text = texto;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent?.BackColor ?? Color.White);
            Formas.Desenhar(e.Graphics, ClientRectangle, (Height - 1) / 2F, _corDoFundo, _corDoFundo);

            float diametro = Font.Height * 0.5F;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush ponto = new SolidBrush(ForeColor))
            {
                e.Graphics.FillEllipse(
                    ponto, ((Padding.Left - diametro) / 2) + 1, (Height - diametro) / 2, diametro, diametro);
            }

            TextRenderer.DrawText(
                e.Graphics,
                Text,
                Font,
                Rectangle.FromLTRB(Padding.Left, 0, Width, Height),
                ForeColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }
}
