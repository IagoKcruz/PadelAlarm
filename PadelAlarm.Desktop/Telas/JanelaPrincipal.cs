using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Controles;
using PadelAlarm.Desktop.Desenho;
using PadelAlarm.Desktop.Grade;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>
    /// Unica tela que escuta os services. Eles avisam de outras threads, entao tudo entra por NaThreadDaTela.
    /// </summary>
    internal sealed class JanelaPrincipal : Form
    {
        private const int WmEndSession = 0x0016;
        private const int IntervaloDeAtualizacaoEmMilissegundos = 30000;

        private readonly IConfiguracaoService _configuracaoService;
        private readonly IAgendador _agendador;
        private readonly IAudioService _audioService;
        private readonly IRelogio _relogio;
        private readonly IMensageiro _mensageiro;
        private readonly CaminhosDoApp _caminhos;

        private readonly TelaDeGrade _grade;
        private readonly TelaDeConfiguracaoGlobal _configuracaoGlobal;
        private readonly TelaDeLog _log;
        private readonly List<TelaBase> _telas = new List<TelaBase>();
        private readonly List<Botao> _navegacao = new List<Botao>();
        private readonly Panel _conteudo = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 14, 20, 8) };
        private readonly PainelDeAvisos _avisos = new PainelDeAvisos { Dock = DockStyle.Top };
        private readonly TableLayoutPanel _cabecalho;
        private readonly Etiqueta _estado = new Etiqueta { Anchor = AnchorStyles.Right };
        private readonly Label _rodape = new Label
        {
            Dock = DockStyle.Bottom,
            AutoSize = true,
            Padding = new Padding(20, 0, 20, 8),
            ForeColor = Aparencia.TextoSecundario
        };

        private readonly Botao _pausa = Aparencia.CriarBotao("Pausar os bips");
        private readonly Timer _timer = new Timer { Interval = IntervaloDeAtualizacaoEmMilissegundos };
        private readonly Icon _icone = IconeDoApp.Criar(32, false);
        private readonly Bitmap _logotipo;

        private int _telaAtual;
        private string _ultimoBip = string.Empty;

        public JanelaPrincipal(
            IConfiguracaoService configuracaoService,
            IGradeService gradeService,
            IAgendador agendador,
            IAudioService audioService,
            IRegistroDeBips registro,
            IRelogio relogio,
            CaminhosDoApp caminhos,
            IMensageiro mensageiro)
        {
            _configuracaoService = configuracaoService;
            _agendador = agendador;
            _audioService = audioService;
            _relogio = relogio;
            _mensageiro = mensageiro;
            _caminhos = caminhos;

            _grade = new TelaDeGrade(gradeService, configuracaoService, relogio, mensageiro);
            _configuracaoGlobal =
                new TelaDeConfiguracaoGlobal(configuracaoService, audioService, caminhos, mensageiro);
            _log = new TelaDeLog(registro, relogio, mensageiro);

            SuspendLayout();
            Font = Aparencia.CriarFonte();
            AutoScaleDimensions = Aparencia.DimensoesDaFonte;
            AutoScaleMode = AutoScaleMode.Font;
            Text = "PadelAlarm";
            Icon = _icone;
            BackColor = Aparencia.Fundo;
            ForeColor = Aparencia.Texto;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1280, 690);
            MinimumSize = new Size(900, 480);

            FlowLayoutPanel navegacao = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(20, 0, 0, 0)
            };
            AdicionarTela(navegacao, "Grade", _grade);
            AdicionarTela(navegacao, "Configuração geral", _configuracaoGlobal);
            AdicionarTela(navegacao, "Registro de bips", _log);
            _logotipo = _icone.ToBitmap();
            _cabecalho = MontarCabecalho(navegacao);
            Controls.Add(_conteudo);
            Controls.Add(_avisos);
            Controls.Add(_rodape);
            Controls.Add(_cabecalho);
            ResumeLayout(true);

            _pausa.Click += (remetente, argumentos) => PausaSolicitada?.Invoke(this, EventArgs.Empty);
            _timer.Tick += (remetente, argumentos) => Atualizar();
            _configuracaoService.ConfiguracaoAlterada += AoAlterarConfiguracao;
            _agendador.BipTocado += AoTocarBip;
        }

        public event EventHandler PausaSolicitada;

        /// <summary>O Windows esta desligando e pode matar o processo assim que este evento terminar.</summary>
        public event EventHandler SessaoEncerrada;

        /// <summary>So esconde no fechamento enquanto for falso.</summary>
        public bool Encerrando { get; set; }

        /// <summary>
        /// Cria a janela ainda escondida: sem ela nao ha como receber os avisos de outras threads nem o
        /// encerramento do Windows.
        /// </summary>
        public void Preparar()
        {
            CreateControl();
            IntPtr identificador = Handle;
            _timer.Start();
        }

        public void Abrir()
        {
            if (!Visible)
            {
                Show();
            }

            if (WindowState == FormWindowState.Minimized)
            {
                WindowState = FormWindowState.Normal;
            }

            Activate();
        }

        public void Atualizar()
        {
            _grade.Atualizar();
            _configuracaoGlobal.Atualizar();
            _avisos.Mostrar(ObterAvisos());
            AtualizarEstado();
        }

        public void AtualizarEstado()
        {
            bool pausado = _agendador.Pausado;
            _cabecalho.BackColor = pausado ? Aparencia.FundoDePerigo : Color.White;
            _pausa.Text = pausado ? "Retomar os bips" : "Pausar os bips";
            _pausa.Estilo = pausado ? EstiloDeBotao.Primario : EstiloDeBotao.Secundario;
            if (pausado)
            {
                _estado.Mostrar("PAUSADO: nenhum bip toca", Color.White, Aparencia.Perigo);
            }
            else
            {
                _estado.Mostrar("Rodando", Aparencia.LigadoSobMouse, Aparencia.FundoLigado);
            }

            _rodape.Text = "Fechar esta janela não desliga o PadelAlarm: ele continua no ícone perto do relógio."
                + _ultimoBip;
        }

        internal void MostrarTela(int indice)
        {
            _telaAtual = indice;
            for (int posicao = 0; posicao < _telas.Count; posicao++)
            {
                _telas[posicao].Visible = posicao == indice;
                _navegacao[posicao].Selecionado = posicao == indice;
            }

            PrepararTelaAtual();
        }

        /// <summary>Lanca excecao se nao conseguir gravar.</summary>
        public void GravarPendencias()
        {
            _configuracaoGlobal.GravarPendencias();
        }

        /// <summary>Depois disto nenhum aviso dos services chega mais na tela.</summary>
        public void PararDeEscutar()
        {
            _timer.Stop();
            _configuracaoService.ConfiguracaoAlterada -= AoAlterarConfiguracao;
            _agendador.BipTocado -= AoTocarBip;
        }

        protected override void OnLoad(EventArgs e)
        {
            // Em tela pequena ou com DPI alto a janela nao pode nascer maior que a area visivel.
            Rectangle area = Screen.FromControl(this).WorkingArea;
            MinimumSize = new Size(Math.Min(MinimumSize.Width, area.Width), Math.Min(MinimumSize.Height, area.Height));
            Size = new Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
            base.OnLoad(e);
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible)
            {
                PrepararTelaAtual();
                Atualizar();
            }
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);

            // Quem acabou de copiar um som para a pasta volta para ca esperando ver o aviso sumir.
            _avisos.Mostrar(ObterAvisos());
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            bool deveFechar = Encerrando
                || e.CloseReason == CloseReason.WindowsShutDown
                || e.CloseReason == CloseReason.ApplicationExitCall;
            if (!deveFechar)
            {
                e.Cancel = true;
                _configuracaoGlobal.TentarGravarPendencias();
                Hide();
            }
        }

        protected override void WndProc(ref Message m)
        {
            // Antes do base, que descarta a janela. O pedido (WM_QUERYENDSESSION) nao serve: outro programa ainda
            // pode cancelar o desligamento, e o PadelAlarm teria parado de tocar.
            if (m.Msg == WmEndSession && m.WParam != IntPtr.Zero)
            {
                SessaoEncerrada?.Invoke(this, EventArgs.Empty);
            }

            base.WndProc(ref m);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                PararDeEscutar();
                _timer.Dispose();
                _icone.Dispose();
                _logotipo.Dispose();
            }

            base.Dispose(disposing);
        }

        private TableLayoutPanel MontarCabecalho(Control navegacao)
        {
            TableLayoutPanel cabecalho = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 5,
                Padding = new Padding(20, 9, 20, 10),
                BackColor = Color.White
            };
            cabecalho.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            cabecalho.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            cabecalho.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            cabecalho.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            cabecalho.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            cabecalho.Paint += (remetente, argumentos) =>
            {
                using (Pen linha = new Pen(Aparencia.Linha))
                {
                    argumentos.Graphics.DrawLine(linha, 0, cabecalho.Height - 1, cabecalho.Width, cabecalho.Height - 1);
                }
            };

            cabecalho.Controls.Add(
                new PictureBox
                {
                    Image = _logotipo,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Size = new Size(26, 26),
                    Anchor = AnchorStyles.Left,
                    Margin = new Padding(0)
                },
                0,
                0);
            cabecalho.Controls.Add(
                new Label
                {
                    Text = "PadelAlarm",
                    AutoSize = true,
                    Font = Aparencia.CriarFonteForte(12.5F),
                    Anchor = AnchorStyles.Left,
                    Margin = new Padding(6, 0, 0, 0)
                },
                1,
                0);
            cabecalho.Controls.Add(navegacao, 2, 0);
            cabecalho.Controls.Add(_estado, 3, 0);
            cabecalho.Controls.Add(_pausa, 4, 0);
            _pausa.Margin = new Padding(12, 3, 0, 3);
            return cabecalho;
        }

        private void AdicionarTela(Control navegacao, string titulo, TelaBase tela)
        {
            int indice = _telas.Count;
            Botao botao = Aparencia.CriarBotao(titulo, EstiloDeBotao.Navegacao);
            botao.Selecionado = indice == 0;
            botao.Click += (remetente, argumentos) => MostrarTela(indice);
            tela.Visible = indice == 0;
            _navegacao.Add(botao);
            _telas.Add(tela);
            navegacao.Controls.Add(botao);
            _conteudo.Controls.Add(tela);
        }

        private void PrepararTelaAtual()
        {
            _configuracaoGlobal.TentarGravarPendencias();
            if (_telaAtual == 1)
            {
                _configuracaoGlobal.RecarregarListas();
            }
            else if (_telaAtual == 2)
            {
                _log.Atualizar();
            }
        }

        private IReadOnlyList<string> ObterAvisos()
        {
            IReadOnlyList<string> sons;
            try
            {
                sons = _audioService.ListarSons();
            }
            catch (Exception falha)
            {
                return new[] { "Não foi possível ler a pasta de sons: " + DescricaoDeErro.Descrever(falha) };
            }

            return AvisosDaConfiguracao.Obter(
                _configuracaoService.Atual, sons, _caminhos.PastaSons, _relogio.Agora);
        }

        private void AoAlterarConfiguracao(object remetente, EventArgs argumentos)
        {
            NaThreadDaTela(Atualizar);
        }

        private void AoTocarBip(object remetente, BipTocadoEventArgs argumentos)
        {
            NaThreadDaTela(() =>
            {
                _ultimoBip = " Último bip: " + argumentos.TocadoEm.ToString("HH:mm") + ", "
                    + (argumentos.Bip.Tipo == TipoBip.PreFinal ? "pré-final" : "final")
                    + " de " + argumentos.Bip.Horario + ".";
                AtualizarEstado();
                _log.Atualizar();
            });
        }

        private void NaThreadDaTela(Action acao)
        {
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }

            if (!InvokeRequired)
            {
                acao();
                return;
            }

            try
            {
                // BeginInvoke: com Invoke, uma tela ocupada atrasaria o relogio dos bips.
                BeginInvoke(acao);
            }
            catch (InvalidOperationException)
            {
                // A janela foi descartada entre a verificacao e a chamada.
            }
        }
    }
}
