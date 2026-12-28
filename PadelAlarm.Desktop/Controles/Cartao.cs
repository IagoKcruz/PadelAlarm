using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Controles
{
    /// <summary>Bloco branco de cantos arredondados que agrupa um assunto da tela.</summary>
    internal sealed class Cartao : Panel
    {
        public Cartao()
        {
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Color.White;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent?.BackColor ?? Aparencia.Fundo);
            Formas.Desenhar(e.Graphics, ClientRectangle, Font.Height * 0.65F, BackColor, Aparencia.Linha);
        }
    }
}
