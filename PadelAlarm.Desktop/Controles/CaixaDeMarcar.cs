using System;
using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Desktop.Acessibilidade;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Controles
{
    /// <summary>CheckBox sem texto, com o mesmo desenho dos da grade. A area inteira do controle responde ao clique.</summary>
    internal sealed class CaixaDeMarcar : CheckBox, ITravavel
    {
        private bool _travado;
        private ProvedorDeAlternancia _provedor;

        public CaixaDeMarcar()
        {
            SetStyle(
                ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                    | ControlStyles.ResizeRedraw,
                true);
            Cursor = Cursors.Hand;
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

        private int Lado
        {
            get { return (int)Math.Round(Font.Height * 0.85F); }
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            return new Size(Lado + 2, Lado + 2);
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
            Rectangle caixa = new Rectangle((Width - Lado) / 2, (Height - Lado) / 2, Lado, Lado);
            DesenhoDeCheckBox.Desenhar(e.Graphics, caixa, CheckState);
            if (Focused && ShowFocusCues)
            {
                ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(caixa, 2, 2));
            }
        }
    }
}
