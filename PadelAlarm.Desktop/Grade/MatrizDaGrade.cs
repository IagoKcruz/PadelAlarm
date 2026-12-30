using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Acessibilidade;
using PadelAlarm.Desktop.Controles;

namespace PadelAlarm.Desktop.Grade
{
    /// <summary>
    /// Horarios x dias, desenhada em um controle so: com um controle por checkbox seriam centenas de janelas do
    /// Windows, lentas no PC do clube. Nao decide nada, apenas avisa onde clicaram. Como o Windows so enxerga um
    /// controle, cada parte aparece para o leitor de tela e o UI Automation por AcessoDaMatriz.
    /// </summary>
    internal sealed class MatrizDaGrade : Control
    {
        /// <summary>Pixels em volta do que mudou, para nenhuma borda ficar pela metade.</summary>
        private const int FolgaDaRepintura = 2;

        private readonly BarraDeRolagem _rolagem = new BarraDeRolagem { Dock = DockStyle.Right };
        private readonly RealceDaMatriz _realce;
        private readonly RecursosDaMatriz _recursos = new RecursosDaMatriz();
        private readonly PintorDaMatriz _pintor;
        private GeometriaDaMatriz _geometria;
        private ConteudoDaMatriz _conteudo = ConteudoDaMatriz.Vazio;
        private bool _editavel;
        private ProvedorDaMatriz _provedor;

        public MatrizDaGrade()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                    | ControlStyles.ResizeRedraw | ControlStyles.Selectable,
                true);
            BackColor = Color.White;
            Name = "Matriz";
            AccessibleName = Textos.LeitorGrade;
            _rolagem.AccessibleName = Textos.LeitorRolagemDaGrade;
            _recursos.Usar(Font);
            _pintor = new PintorDaMatriz(_recursos);
            _realce = new RealceDaMatriz(this);
            _rolagem.ValorAlterado += (remetente, argumentos) => Invalidate();
            Controls.Add(_rolagem);
        }

        public event EventHandler<AlvoAcionadoEventArgs> AlvoAcionado;

        /// <summary>So muda a aparencia: quem recusa a acao com o Modo Edicao desligado e a TelaDeGrade.</summary>
        public bool Editavel
        {
            get
            {
                return _editavel;
            }

            set
            {
                _editavel = value;
                Invalidate();
            }
        }

        /// <summary>Tudo o que existe na matriz, na ordem de leitura.</summary>
        internal IReadOnlyList<AlvoDaMatriz> Alvos { get; private set; } = Array.Empty<AlvoDaMatriz>();

        /// <summary>
        /// A mesma enquanto nada mudar. Largura e rolagem sao conferidas aqui porque mudam por fora: a barra tambem muda
        /// de largura com o DPI. As linhas e a fonte descartam a guardada.
        /// </summary>
        internal GeometriaDaMatriz Geometria
        {
            get
            {
                int largura = ClientSize.Width - _rolagem.Width;
                if (_geometria == null || _geometria.LarguraUtil != largura || _geometria.Deslocamento != _rolagem.Valor)
                {
                    _geometria = new GeometriaDaMatriz(
                        _recursos.AlturaDaFonte,
                        largura,
                        _rolagem.Valor,
                        _conteudo.Linhas.Select(linha => linha.PossuiHorarioProprio).ToList(),
                        _recursos.LarguraDoRotulo);
                }

                return _geometria;
            }
        }

        /// <param name="atual">O horario em andamento, ou null no intervalo entre horarios.</param>
        public void Mostrar(
            IReadOnlyList<LinhaDaMatriz> linhas,
            DiaDaSemana hoje,
            HorarioNaData atual)
        {
            ConteudoDaMatriz conteudo = new ConteudoDaMatriz(linhas, hoje, atual);
            bool mudaTudo = AreaAlterada.MudaTudo(_conteudo, conteudo);
            Rectangle area = mudaTudo
                ? ClientRectangle
                : AreaAlterada.Juntar(
                    AreaAlterada.Juntar(
                        AreaAlterada.Obter(_conteudo.Linhas, linhas, Geometria, ClientSize.Height),
                        AreaAlterada.Obter(_conteudo.Cabecalho, conteudo.Cabecalho, Geometria)),
                    _realce.ObterArea(Geometria, _editavel));

            _conteudo = conteudo;
            _realce.Esquecer();
            if (mudaTudo)
            {
                _geometria = null;
            }

            Alvos = AlvosDaMatriz.Atualizar(Alvos, linhas);
            AjustarRolagem();
            Repintar(area);
        }

        /// <summary>Rola ate a linha ficar no meio da area visivel, ou o mais perto disso que a lista permitir.</summary>
        internal void Centralizar(int horarioId)
        {
            int linha = _conteudo.Linhas.ToList().FindIndex(candidata => candidata.Horario.Id == horarioId);
            if (linha < 0)
            {
                return;
            }

            GeometriaDaMatriz geometria = Geometria;
            Rectangle area = geometria.ObterHorario(linha);
            int visivel = ClientSize.Height - geometria.AlturaDoCabecalho;
            _rolagem.Valor += area.Y - geometria.AlturaDoCabecalho - ((visivel - area.Height) / 2);
        }

        internal bool EstaEmAndamento(int linha)
        {
            return _conteudo.EstaEmAndamento(linha);
        }

        internal AlvoDaMatriz LocalizarAlvo(Point ponto)
        {
            return AlvosDaMatriz.Localizar(Alvos, Geometria, ponto);
        }

        internal LinhaDaMatriz ObterLinha(AlvoDaMatriz alvo)
        {
            return _conteudo.ObterLinha(alvo);
        }

        internal CheckState ObterMarcacao(AlvoDaMatriz alvo)
        {
            return _conteudo.ObterMarcacao(alvo);
        }

        internal bool EstaVisivel(AlvoDaMatriz alvo)
        {
            GeometriaDaMatriz geometria = Geometria;
            Rectangle area = geometria.Obter(alvo);
            return Visible && (alvo.EhDoCabecalho
                || (area.Y >= geometria.AlturaDoCabecalho && area.Bottom <= ClientSize.Height));
        }

        /// <summary>Mesmo caminho do clique, para quem nao usa o mouse.</summary>
        internal void Acionar(AlvoDaMatriz alvo)
        {
            if (!EstaVisivel(alvo))
            {
                GeometriaDaMatriz geometria = Geometria;
                _rolagem.Valor += geometria.ObterHorario(alvo.Linha).Y - geometria.AlturaDoCabecalho;
            }

            Rectangle area = Geometria.Obter(alvo);
            Acionar(alvo, new Point(area.X, area.Bottom));
        }

        internal void Rolar(int delta)
        {
            _rolagem.Valor -= Math.Sign(delta) * Geometria.AlturaDaLinha;
        }

        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new AcessoDaMatriz(this);
        }

        protected override void WndProc(ref Message m)
        {
            if (!RespostaDeAutomacao.Responder(this, ref m, () => _provedor = _provedor ?? new ProvedorDaMatriz(this)))
            {
                base.WndProc(ref m);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            AlvoDaMatriz realcado = _editavel ? _realce.Alvo : null;
            _pintor.Pintar(
                e.Graphics, e.ClipRectangle, Geometria, _conteudo, ClientRectangle, Font, _editavel, realcado);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            base.OnMouseDown(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            Acionar(e);
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            // Dois cliques rapidos em um checkbox sao duas alteracoes, e nao um duplo clique.
            base.OnMouseDoubleClick(e);
            Acionar(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            AlvoDaMatriz alvo = LocalizarAlvo(e.Location);
            Cursor = alvo != null && _editavel ? Cursors.Hand : Cursors.Default;
            Repintar(_realce.Mover(alvo, _conteudo, Geometria, _editavel));
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            Rectangle area = _realce.ObterArea(Geometria, _editavel);
            _realce.Esquecer();
            Repintar(area);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            Rolar(e.Delta);

            // Sem isto o Windows repassa a roda para a janela, que rolaria de novo.
            HandledMouseEventArgs tratavel = e as HandledMouseEventArgs;
            if (tratavel != null)
            {
                tratavel.Handled = true;
            }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            AjustarRolagem();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            _recursos.Usar(Font);
            _geometria = null;
            AjustarRolagem();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _realce.Dispose();
                _recursos.Dispose();
            }

            base.Dispose(disposing);
        }

        /// <summary>Uma chamada por mudanca, com tudo junto: varias pequenas custam mais ao Windows.</summary>
        private void Repintar(Rectangle area)
        {
            if (!area.IsEmpty)
            {
                Invalidate(Rectangle.Inflate(area, FolgaDaRepintura, FolgaDaRepintura));
            }
        }

        private void Acionar(MouseEventArgs e)
        {
            AlvoDaMatriz alvo = e.Button == MouseButtons.Left ? LocalizarAlvo(e.Location) : null;
            if (alvo != null)
            {
                Acionar(alvo, e.Location);
            }
        }

        private void Acionar(AlvoDaMatriz alvo, Point posicao)
        {
            if (alvo.Elemento != ElementoDaMatriz.Horario)
            {
                AlvoAcionado?.Invoke(this, new AlvoAcionadoEventArgs(alvo, posicao));
            }
        }

        private void AjustarRolagem()
        {
            GeometriaDaMatriz geometria = Geometria;
            _rolagem.Ajustar(
                geometria.ObterAlturaTotal(_conteudo.Linhas.Count), ClientSize.Height - geometria.AlturaDoCabecalho);
        }
    }
}
