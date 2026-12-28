using System;
using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Controles
{
    /// <summary>Lista de tres colunas: hora, situacao em destaque e descricao.</summary>
    internal sealed class ListaDeRegistros : ListView
    {
        private readonly ImageList _alturaDaLinha = new ImageList();
        private Font _fonteForte;

        public ListaDeRegistros()
        {
            // O ListView nao tem altura de linha propria; ela vem da imagem, aqui vazia.
            SmallImageList = _alturaDaLinha;
            DoubleBuffered = true;
            OwnerDraw = true;
            BorderStyle = BorderStyle.None;
            View = View.Details;
            FullRowSelect = true;
            HeaderStyle = ColumnHeaderStyle.None;
            ShowItemToolTips = true;
            AjustarFonte();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            AjustarFonte();
        }

        protected override void OnDrawItem(DrawListViewItemEventArgs e)
        {
            // Tudo e desenhado por coluna, em OnDrawSubItem.
        }

        protected override void OnDrawSubItem(DrawListViewSubItemEventArgs e)
        {
            Rectangle area = e.Bounds;
            using (SolidBrush fundo = new SolidBrush(Color.White))
            using (Pen linha = new Pen(Aparencia.Linha))
            {
                e.Graphics.FillRectangle(fundo, area);
                e.Graphics.DrawLine(linha, area.X, area.Bottom - 1, area.Right, area.Bottom - 1);
            }

            if (e.ColumnIndex == 1)
            {
                DesenharSituacao(e.Graphics, e.SubItem.Text, area, e.Item.ForeColor, e.Item.BackColor);
                return;
            }

            TextRenderer.DrawText(
                e.Graphics,
                e.SubItem.Text,
                e.ColumnIndex == 0 ? _fonteForte : Font,
                Rectangle.FromLTRB(area.X + (Font.Height / 2), area.Y, area.Right, area.Bottom),
                Aparencia.Texto,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _alturaDaLinha.Dispose();
                _fonteForte?.Dispose();
            }

            base.Dispose(disposing);
        }

        private void AjustarFonte()
        {
            _fonteForte?.Dispose();
            _fonteForte = Aparencia.CriarFonteForte(Font.SizeInPoints);
            _alturaDaLinha.ImageSize = new Size(1, Math.Min(256, (int)(Font.Height * 2.4F)));
        }

        private void DesenharSituacao(Graphics graphics, string texto, Rectangle area, Color cor, Color fundo)
        {
            if (texto.Length == 0)
            {
                return;
            }

            int altura = (int)(Font.Height * 1.5F);
            Size medida = TextRenderer.MeasureText(texto, _fonteForte, Size.Empty, TextFormatFlags.NoPadding);
            Rectangle pilula = new Rectangle(
                area.X,
                area.Y + ((area.Height - altura) / 2),
                Math.Min(area.Width - 4, medida.Width + Font.Height),
                altura);
            Formas.Desenhar(graphics, pilula, (altura - 1) / 2F, fundo, fundo);
            TextRenderer.DrawText(
                graphics,
                texto,
                _fonteForte,
                pilula,
                cor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }
}
