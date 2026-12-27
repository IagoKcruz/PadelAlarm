using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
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
        private readonly TabControl _abas = new TabControl { Dock = DockStyle.Fill, Padding = new Point(16, 6) };
        private readonly PainelDeAvisos _avisos = new PainelDeAvisos { Dock = DockStyle.Top };
        private readonly TableLayoutPanel _faixaDeEstado;
        private readonly Label _estado = new Label { AutoSize = true, Anchor = AnchorStyles.Left };
        private readonly Button _pausa = Aparencia.CriarBotao("Pausar os bips");
        private readonly Timer _timer = new Timer { Interval = IntervaloDeAtualizacaoEmMilissegundos };
        private readonly Icon _icone = IconeDoApp.Criar(32, false);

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
            BackColor = Color.White;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1280, 690);
            MinimumSize = new Size(900, 480);

            _faixaDeEstado = MontarFaixaDeEstado();
            AdicionarAba("Grade", _grade);
            AdicionarAba("Configuração geral", _configuracaoGlobal);
            AdicionarAba("Registro de bips", _log);
            Controls.Add(_abas);
            Controls.Add(_avisos);
            Controls.Add(_faixaDeEstado);
            ResumeLayout(true);

            _pausa.Click += (remetente, argumentos) => PausaSolicitada?.Invoke(this, EventArgs.Empty);
            _abas.SelectedIndexChanged += (remetente, argumentos) => MostrarAba();
            _timer.Tick += (remetente, argumentos) => Atualizar();
            _configuracaoService.ConfiguracaoAlterada += AoAlterarConfiguracao;
            _agendador.BipTocado += AoTocarBip;
        }

        public event EventHandler PausaSolicitada;

        /// <summary>O Windows esta desligando e pode matar o processo assim que este evento terminar.</summary>
        public event EventHandler SessaoEncerrada;

        /// <summary>So esconde no fechamento enquanto for falso.</summary>
        public bool Encerrando { get; set; }

        internal TabControl Abas
        {
            get { return _abas; }
        }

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
            _faixaDeEstado.BackColor = pausado ? Aparencia.Travado : Aparencia.FundoDoCabecalho;
            _pausa.Text = pausado ? "Retomar os bips" : "Pausar os bips";
            _estado.Text = pausado
                ? "PAUSADO: nenhum bip toca até você clicar em Retomar."
                : "Rodando. Fechar esta janela não desliga o PadelAlarm: ele continua no ícone perto do relógio."
                    + _ultimoBip;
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
                MostrarAba();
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
            }

            base.Dispose(disposing);
        }

        private TableLayoutPanel MontarFaixaDeEstado()
        {
            TableLayoutPanel faixa = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 2,
                Padding = new Padding(8, 4, 8, 4),
                ForeColor = Color.White
            };
            faixa.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            faixa.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _pausa.ForeColor = Aparencia.Texto;
            faixa.Controls.Add(_estado, 0, 0);
            faixa.Controls.Add(_pausa, 1, 0);
            return faixa;
        }

        private void AdicionarAba(string titulo, TelaBase tela)
        {
            TabPage aba = new TabPage(titulo) { BackColor = Color.White };
            aba.Controls.Add(tela);
            _abas.TabPages.Add(aba);
        }

        private void MostrarAba()
        {
            _configuracaoGlobal.TentarGravarPendencias();
            if (_abas.SelectedIndex == 1)
            {
                _configuracaoGlobal.RecarregarListas();
            }
            else if (_abas.SelectedIndex == 2)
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
