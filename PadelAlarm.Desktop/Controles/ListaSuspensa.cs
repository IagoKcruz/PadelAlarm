using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Controles
{
    /// <summary>ComboBox so de escolha. O Windows cuida do menu; aqui muda apenas o desenho.</summary>
    internal sealed class ListaSuspensa : ComboBox
    {
        public ListaSuspensa()
        {
            SetStyle(
                ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                    | ControlStyles.ResizeRedraw,
                true);
            DropDownStyle = ComboBoxStyle.DropDownList;
            DrawMode = DrawMode.OwnerDrawFixed;
            FlatStyle = FlatStyle.Flat;
            ForeColor = Aparencia.Texto;
            Cursor = Cursors.Hand;
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            ItemHeight = (int)Math.Round(Font.Height * 1.65F);
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0)
            {
                return;
            }

            bool realcado = (e.State & DrawItemState.Selected) != 0;
            using (SolidBrush fundo = new SolidBrush(realcado ? Aparencia.FundoLigado : Color.White))
            {
                e.Graphics.FillRectangle(fundo, e.Bounds);
            }

            DesenharTexto(e.Graphics, GetItemText(Items[e.Index]), e.Bounds, 0);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.Clear(Parent?.BackColor ?? Color.White);
            Formas.Desenhar(
                graphics,
                ClientRectangle,
                Font.Height * 0.42F,
                Color.White,
                Focused || DroppedDown ? Aparencia.Ligado : Aparencia.Contorno);
            DesenharTexto(graphics, GetItemText(SelectedItem), ClientRectangle, Font.Height * 2);

            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float lado = Font.Height * 0.28F;
            float centro = Width - (Font.Height * 1.1F);
            float meio = Height / 2F;
            using (Pen seta = new Pen(Aparencia.TextoSecundario, 1.6F))
            {
                graphics.DrawLines(seta, new[]
                {
                    new PointF(centro - lado, meio - (lado / 2)),
                    new PointF(centro, meio + (lado / 2)),
                    new PointF(centro + lado, meio - (lado / 2))
                });
            }
        }

        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            base.OnSelectedIndexChanged(e);
            Invalidate();
        }

        protected override void OnDropDownClosed(EventArgs e)
        {
            base.OnDropDownClosed(e);
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        private void DesenharTexto(Graphics graphics, string texto, Rectangle area, int reservaDireita)
        {
            int margem = Font.Height * 2 / 3;
            TextRenderer.DrawText(
                graphics,
                texto,
                Font,
                Rectangle.FromLTRB(area.X + margem, area.Y, area.Right - reservaDireita, area.Bottom),
                Aparencia.Texto,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }
    }
}
