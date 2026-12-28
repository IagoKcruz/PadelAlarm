using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using PadelAlarm.Desktop.Acessibilidade;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Controles
{
    /// <summary>CheckBox desenhado como chave de liga e desliga.</summary>
    internal sealed class Chave : CheckBox, ITravavel
    {
        private bool _travado;
        private ProvedorDeAlternancia _provedor;

        public Chave()
        {
            SetStyle(
                ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer,
                true);
            AutoSize = true;
            Cursor = Cursors.Hand;
            Margin = new Padding(3, 5, 3, 5);
        }

        public bool Travado
        {
            get
            {
                return _travado;
            }

            set
            {
                _travado = value;
                Cursor = value ? Cursors.Default : Cursors.Hand;
            }
        }

        private int AlturaDaTrilha
        {
            get { return (int)Math.Round(Font.Height * 1.25F); }
        }

        private int LarguraDaTrilha
        {
            get { return (int)Math.Round(Font.Height * 2.3F); }
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            Size texto = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPadding);
            return new Size(LarguraDaTrilha + (Font.Height / 2) + texto.Width + 4, AlturaDaTrilha + 4);
        }

        protected override void WndProc(ref Message m)
        {
            if (!RespostaDeAutomacao.Responder(this, ref m, () => _provedor = _provedor ?? new ProvedorDeAlternancia(this, () => Checked)))
            {
                base.WndProc(ref m);
            }
        }

        protected override void OnClick(EventArgs e)
        {
            // O CheckBox so troca de estado dentro do base.OnClick.
            if (!_travado)
            {
                base.OnClick(e);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            RectangleF trilha = new RectangleF(1, (Height - AlturaDaTrilha) / 2, LarguraDaTrilha, AlturaDaTrilha);
            Color cor = Checked ? Aparencia.Ligado : Aparencia.Destravado;
            Formas.Desenhar(e.Graphics, trilha, (AlturaDaTrilha - 1) / 2F, cor, cor);

            float diametro = AlturaDaTrilha - 6;
            float esquerda = Checked ? trilha.Right - diametro - 3.5F : trilha.X + 2.5F;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.FillEllipse(Brushes.White, esquerda, trilha.Y + 2.5F, diametro, diametro);

            Rectangle texto = Rectangle.FromLTRB((int)trilha.Right + (Font.Height / 2), 0, Width, Height);
            TextRenderer.DrawText(
                e.Graphics,
                Text,
                Font,
                texto,
                Aparencia.Texto,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            if (Focused && ShowFocusCues)
            {
                ControlPaint.DrawFocusRectangle(e.Graphics, texto);
            }
        }
    }
}
