using System;
using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Controles
{
    /// <summary>Rolagem vertical fina. Some quando desabilitada, ou seja, quando tudo cabe na tela.</summary>
    internal sealed class BarraDeRolagem : Control
    {
        private int _valor;
        private int _pontoDoArraste = -1;
        private bool _sobMouse;

        public BarraDeRolagem()
        {
            SetStyle(
                ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                    | ControlStyles.ResizeRedraw,
                true);
            SetStyle(ControlStyles.Selectable, false);
            Width = SystemInformation.VerticalScrollBarWidth;
        }

        public event EventHandler ValorAlterado;

        /// <summary>Altura total do que e rolado.</summary>
        public int Conteudo { get; private set; }

        /// <summary>Altura que cabe na tela.</summary>
        public int Visivel { get; private set; } = 1;

        public int Valor
        {
            get
            {
                return _valor;
            }

            set
            {
                int novo = Math.Max(0, Math.Min(Limite, value));
                if (novo != _valor)
                {
                    _valor = novo;
                    Invalidate();
                    ValorAlterado?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        private int Limite
        {
            get { return Math.Max(0, Conteudo - Visivel); }
        }

        private int AlturaDoPolegar
        {
            get { return Math.Min(Height, Math.Max(28, (int)((long)Height * Visivel / Math.Max(1, Conteudo)))); }
        }

        private int TopoDoPolegar
        {
            get { return Limite == 0 ? 0 : (int)((long)(Height - AlturaDoPolegar) * _valor / Limite); }
        }

        public void Ajustar(int conteudo, int visivel)
        {
            int novoVisivel = Math.Max(1, visivel);
            bool mudou = conteudo != Conteudo || novoVisivel != Visivel;
            Conteudo = conteudo;
            Visivel = novoVisivel;
            Enabled = Limite > 0;
            Valor = _valor;
            if (mudou)
            {
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            if (Limite == 0)
            {
                return;
            }

            int largura = Math.Max(6, Width / 2);
            Rectangle polegar = new Rectangle((Width - largura) / 2, TopoDoPolegar, largura, AlturaDoPolegar);
            Color cor = _sobMouse || _pontoDoArraste >= 0 ? Aparencia.Destravado : Aparencia.Contorno;
            Formas.Desenhar(e.Graphics, polegar, (largura - 1) / 2F, cor, cor);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Y < TopoDoPolegar)
            {
                Valor -= Visivel;
            }
            else if (e.Y > TopoDoPolegar + AlturaDoPolegar)
            {
                Valor += Visivel;
            }
            else
            {
                _pontoDoArraste = e.Y - TopoDoPolegar;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int percurso = Height - AlturaDoPolegar;
            if (_pontoDoArraste >= 0 && percurso > 0)
            {
                Valor = (int)((long)(e.Y - _pontoDoArraste) * Limite / percurso);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _pontoDoArraste = -1;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _sobMouse = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _sobMouse = false;
            Invalidate();
        }
    }
}
