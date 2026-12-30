using System;
using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Desktop.Controles;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>
    /// Faixa do topo da janela: marca, abas, estado dos bips, pausa e Modo Edicao. So mostra e avisa o clique; quem
    /// decide e a janela.
    /// </summary>
    internal sealed class CabecalhoDaJanela : TableLayoutPanel
    {
        private readonly FlowLayoutPanel _abas;
        private readonly Etiqueta _estado = new Etiqueta { Anchor = AnchorStyles.Right };
        private readonly Botao _pausa =
            Aparencia.CriarBotao(Textos.PausarOsBips, EstiloDeBotao.Secundario, Textos.LeitorPausarOuRetomar);

        private readonly Botao _edicao = Aparencia.CriarBotao(
            Textos.ModoEdicaoDesligado, EstiloDeBotao.Secundario, Textos.ModoEdicao);

        public CabecalhoDaJanela(Image logotipo, FlowLayoutPanel abas)
        {
            _abas = abas;
            Dock = DockStyle.Top;
            AutoSize = true;
            ColumnCount = 6;
            Padding = new Padding(16, 7, 16, 8);
            BackColor = Color.White;
            ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            Controls.Add(
                new PictureBox
                {
                    Image = logotipo,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Size = new Size(26, 26),
                    Anchor = AnchorStyles.Left,
                    Margin = new Padding(0)
                },
                0,
                0);
            Controls.Add(
                new Label
                {
                    Text = Textos.NomeDoApp,
                    AutoSize = true,
                    Font = Aparencia.CriarFonteForte(12.5F),
                    Anchor = AnchorStyles.Left,
                    Margin = new Padding(6, 0, 0, 0)
                },
                1,
                0);
            Controls.Add(_abas, 2, 0);
            Controls.Add(_estado, 3, 0);
            Controls.Add(_pausa, 4, 0);
            Controls.Add(_edicao, 5, 0);
            _pausa.Margin = new Padding(10, 3, 0, 3);
            _edicao.Margin = new Padding(8, 3, 0, 3);
            _estado.Name = "EstadoDosBips";
            _edicao.AccessibleRole = AccessibleRole.CheckButton;
        }

        public event EventHandler PausaClicada
        {
            add { _pausa.Click += value; }
            remove { _pausa.Click -= value; }
        }

        public event EventHandler EdicaoClicada
        {
            add { _edicao.Click += value; }
            remove { _edicao.Click -= value; }
        }

        /// <summary>Quem chama arruma o cabecalho em seguida: o texto do estado muda de largura.</summary>
        public void MostrarEstado(bool pausado, string horaDoUltimoBip)
        {
            BackColor = pausado ? Aparencia.FundoDePerigo : Color.White;
            _pausa.Text = pausado ? Textos.RetomarOsBips : Textos.PausarOsBips;
            _pausa.Estilo = pausado ? EstiloDeBotao.Primario : EstiloDeBotao.Secundario;
            if (pausado)
            {
                _estado.Mostrar(Textos.EstadoPausado, Color.White, Aparencia.Perigo);
            }
            else
            {
                string rodando = horaDoUltimoBip == null
                    ? Textos.EstadoRodando
                    : Modelo.Preencher(Textos.EstadoRodandoComUltimoBip, horaDoUltimoBip);
                _estado.Mostrar(rodando, Aparencia.LigadoSobMouse, Aparencia.FundoLigado);
            }
        }

        public void MostrarModo(bool ligado)
        {
            _edicao.Text = ligado ? Textos.DesligarModoEdicao : Textos.ModoEdicaoDesligado;
            _edicao.Estilo = ligado ? EstiloDeBotao.Edicao : EstiloDeBotao.Secundario;
            _edicao.Selecionado = ligado;
            _pausa.Travado = !ligado;
        }

        /// <summary>As abas descem para uma segunda linha quando nao cabem ao lado dos botoes.</summary>
        public void Arrumar(int larguraDaJanela)
        {
            int ocupado = Padding.Horizontal;
            foreach (Control controle in Controls)
            {
                ocupado += controle.PreferredSize.Width + controle.Margin.Horizontal;
            }

            bool cabe = ocupado <= larguraDaJanela;
            if (cabe == (GetRow(_abas) == 0))
            {
                return;
            }

            SuspendLayout();
            SetCellPosition(_abas, new TableLayoutPanelCellPosition(cabe ? 2 : 0, cabe ? 0 : 1));
            SetColumnSpan(_abas, cabe ? 1 : ColumnCount);
            _abas.Margin = cabe ? new Padding(14, 0, 0, 0) : new Padding(0, 4, 0, 0);
            ResumeLayout(true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen linha = new Pen(Aparencia.Linha))
            {
                e.Graphics.DrawLine(linha, 0, Height - 1, Width, Height - 1);
            }
        }
    }
}
