using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Automation;
using System.Windows.Forms;
using PadelAlarm.Desktop.Acessibilidade;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Controles
{
    internal sealed class BarraDeVolume : Control, ITravavel, IValorAjustavel
    {
        private const int PassoDoTeclado = 5;

        private int _valor;
        private bool _arrastando;
        private bool _travado;
        private ProvedorDeValor _provedor;

        public BarraDeVolume()
        {
            SetStyle(
                ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                    | ControlStyles.ResizeRedraw | ControlStyles.Selectable,
                true);
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.Slider;
        }

        /// <summary>So quando o usuario mexe, e nao quando a tela muda o Valor.</summary>
        public event EventHandler Movida;

        public bool Travado
        {
            get
            {
                return _travado;
            }

            set
            {
                _travado = value;
                _arrastando = false;
                Cursor = value ? Cursors.Default : Cursors.Hand;
            }
        }

        public int Maximo { get; set; } = 100;

        public int Valor
        {
            get
            {
                return _valor;
            }

            set
            {
                _valor = Math.Max(0, Math.Min(Maximo, value));
                Invalidate();
            }
        }

        int IValorAjustavel.MenorValor
        {
            get { return 0; }
        }

        int IValorAjustavel.MaiorValor
        {
            get { return Maximo; }
        }

        int IValorAjustavel.ValorAtual
        {
            get { return _valor; }
        }

        private float Raio
        {
            get { return Font.Height * 0.6F; }
        }

        void IValorAjustavel.Ajustar(int valor)
        {
            Mover(valor);
        }

        /// <summary>Unico caminho do mouse, do teclado e do leitor de tela.</summary>
        internal void Mover(int valor)
        {
            if (_travado)
            {
                return;
            }

            int anterior = _valor;
            Valor = valor;
            if (_valor != anterior)
            {
                Movida?.Invoke(this, EventArgs.Empty);
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (!RespostaDeAutomacao.Responder(this, ref m, () => _provedor = _provedor ?? new ProvedorDeValor(this, this, ControlType.Slider)))
            {
                base.WndProc(ref m);
            }
        }

        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new AcessoDaBarraDeVolume(this);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.Clear(BackColor);
            float espessura = Font.Height * 0.4F;
            float topo = (Height - espessura) / 2;
            float centro = Raio + 1 + ((Width - (2 * Raio) - 2) * _valor / Maximo);
            RectangleF trilha = new RectangleF(Raio, topo, Width - (2 * Raio), espessura);
            Formas.Desenhar(graphics, trilha, (espessura - 1) / 2, Aparencia.Linha, Aparencia.Linha);
            if (_valor > 0)
            {
                RectangleF cheia = new RectangleF(Raio, topo, Math.Max(espessura, centro - Raio), espessura);
                Formas.Desenhar(graphics, cheia, (espessura - 1) / 2, Aparencia.Ligado, Aparencia.Ligado);
            }

            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float raio = Raio - 1;
            RectangleF botao = new RectangleF(centro - raio, (Height / 2F) - raio, raio * 2, raio * 2);
            using (Pen borda = new Pen(Aparencia.Ligado, Focused ? 4 : 2.5F))
            {
                graphics.FillEllipse(Brushes.White, botao);
                graphics.DrawEllipse(borda, RectangleF.Inflate(botao, -1.5F, -1.5F));
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            if (e.Button == MouseButtons.Left)
            {
                _arrastando = true;
                MoverPara(e.X);
            }

            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_arrastando)
            {
                MoverPara(e.X);
            }

            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _arrastando = false;
            base.OnMouseUp(e);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Left || keyData == Keys.Right || keyData == Keys.Up || keyData == Keys.Down
                || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down)
            {
                Mover(_valor - PassoDoTeclado);
            }
            else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up)
            {
                Mover(_valor + PassoDoTeclado);
            }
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

        private void MoverPara(int posicao)
        {
            Mover((int)Math.Round((posicao - Raio - 1) * Maximo / (Width - (2 * Raio) - 2)));
        }
    }
}
