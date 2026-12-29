using System;
using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Desktop.Acessibilidade;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Controles
{
    internal sealed class Botao : Button, ITravavel
    {
        private EstiloDeBotao _estilo;
        private bool _selecionado;
        private bool _sobMouse;
        private bool _pressionado;
        private bool _travado;
        private ProvedorDeControle _provedor;

        public Botao()
        {
            SetStyle(
                ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                    | ControlStyles.ResizeRedraw,
                true);
            Cursor = Cursors.Hand;
        }

        public EstiloDeBotao Estilo
        {
            get
            {
                return _estilo;
            }

            set
            {
                _estilo = value;
                Invalidate();
            }
        }

        /// <summary>Aba da tela aberta, ou Modo Edicao ligado.</summary>
        public bool Selecionado
        {
            get
            {
                return _selecionado;
            }

            set
            {
                _selecionado = value;
                Invalidate();
            }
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
                Invalidate();
            }
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            Size texto = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPadding);
            return new Size(
                Math.Max(MinimumSize.Width, texto.Width + Padding.Horizontal),
                Math.Max(MinimumSize.Height, texto.Height + Padding.Vertical));
        }

        protected override void WndProc(ref Message m)
        {
            if (!RespostaDeAutomacao.Responder(this, ref m, ObterProvedor))
            {
                base.WndProc(ref m);
            }
        }

        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new AcessoDoBotao(this);
        }

        protected override void OnClick(EventArgs e)
        {
            // Mouse, espaco, Enter, tecla de atalho e leitor de tela passam todos por aqui.
            if (!_travado)
            {
                base.OnClick(e);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent?.BackColor ?? BackColor);
            Color fundo;
            Color borda;
            Color texto;
            ObterCores(out fundo, out borda, out texto);
            Formas.Desenhar(e.Graphics, ClientRectangle, Font.Height * 0.42F, fundo, borda);

            if (Focused && ShowFocusCues)
            {
                Rectangle foco = Rectangle.Inflate(ClientRectangle, -3, -3);
                Formas.Desenhar(e.Graphics, foco, Font.Height * 0.3F, fundo, texto);
            }

            TextRenderer.DrawText(
                e.Graphics,
                Text,
                Font,
                ClientRectangle,
                texto,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _sobMouse = true;
            base.OnMouseEnter(e);
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _sobMouse = false;
            base.OnMouseLeave(e);
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            _pressionado = true;
            base.OnMouseDown(e);
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _pressionado = false;
            base.OnMouseUp(e);
            Invalidate();
        }

        private ProvedorDeControle ObterProvedor()
        {
            if (_provedor == null)
            {
                _provedor = CriarProvedor();
            }

            return _provedor;
        }

        private ProvedorDeControle CriarProvedor()
        {
            if (_estilo == EstiloDeBotao.Navegacao)
            {
                return new ProvedorDeAba(this);
            }

            if (AccessibleRole == AccessibleRole.CheckButton)
            {
                return new ProvedorDeAlternancia(this, () => _selecionado);
            }

            return new ProvedorDeBotao(this);
        }

        private void ObterCores(out Color fundo, out Color borda, out Color texto)
        {
            bool realce = !_travado && (_sobMouse || _pressionado);
            if (_estilo == EstiloDeBotao.Navegacao)
            {
                Color semSelecao = realce ? Aparencia.FundoSuave : (Parent?.BackColor ?? Color.White);
                fundo = _selecionado ? Aparencia.FundoLigado : semSelecao;
                borda = fundo;
                texto = _selecionado ? Aparencia.LigadoSobMouse : Aparencia.TextoSecundario;
            }
            else if (!Enabled)
            {
                fundo = Aparencia.FundoSuave;
                borda = Aparencia.Linha;
                texto = Aparencia.Destravado;
            }
            else if (_travado)
            {
                fundo = Aparencia.FundoSuave;
                borda = Aparencia.Linha;
                texto = Aparencia.TextoSecundario;
            }
            else if (_estilo == EstiloDeBotao.Edicao)
            {
                fundo = realce ? Aparencia.EdicaoSobMouse : Aparencia.Edicao;
                borda = Aparencia.TextoSobreEdicao;
                texto = Aparencia.TextoSobreEdicao;
            }
            else if (_estilo == EstiloDeBotao.Primario)
            {
                fundo = realce ? Aparencia.LigadoSobMouse : Aparencia.Ligado;
                borda = fundo;
                texto = Color.White;
            }
            else
            {
                fundo = realce ? Aparencia.FundoSuave : Color.White;
                borda = Aparencia.Contorno;
                texto = Aparencia.Texto;
            }
        }
    }
}
