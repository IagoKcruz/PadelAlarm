using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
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
        private readonly CaminhosDoApp _caminhos;

        private readonly ModoEdicao _modoEdicao = new ModoEdicao();
        private readonly TelaDeGrade _grade;
        private readonly TelaDeCadastro _cadastro;
        private readonly TelaDeConfiguracaoGlobal _configuracaoGlobal;
        private readonly TelaDeLog _log;
        private readonly AbasDaJanela _abas;
        private readonly PainelDeAvisos _avisos = new PainelDeAvisos { Dock = DockStyle.Top };
        private readonly CabecalhoDaJanela _cabecalho;
        private readonly Toast _toast = new Toast();
        private readonly List<Panel> _moldura = new List<Panel>();
        private readonly Timer _timer = new Timer { Interval = IntervaloDeAtualizacaoEmMilissegundos };
        private readonly Icon _icone = IconeDoApp.Criar(32, false);
        private readonly Bitmap _logotipo;

        private int _recuoDaMoldura;
        private bool _minimizada;
        private string _horaDoUltimoBip;

        public JanelaPrincipal(
            IConfiguracaoService configuracaoService,
            IGradeService gradeService,
            IAgendador agendador,
            IAudioService audioService,
            ICadastroDeSons cadastroDeSons,
            IRegistroDeBips registro,
            IRelogio relogio,
            CaminhosDoApp caminhos,
            IMensageiro mensageiro,
            ISeletorDeArquivo seletor)
        {
            _configuracaoService = configuracaoService;
            _agendador = agendador;
            _audioService = audioService;
            _relogio = relogio;
            _caminhos = caminhos;

            _grade = new TelaDeGrade(gradeService, configuracaoService, relogio, mensageiro, _modoEdicao);
            _cadastro = new TelaDeCadastro(gradeService, configuracaoService, relogio, mensageiro, _modoEdicao);
            _configuracaoGlobal = new TelaDeConfiguracaoGlobal(
                configuracaoService, audioService, cadastroDeSons, seletor, caminhos, mensageiro, _modoEdicao);
            _log = new TelaDeLog(registro, relogio, mensageiro, _modoEdicao);

            SuspendLayout();
            Font = Aparencia.CriarFonte();
            AutoScaleDimensions = Aparencia.DimensoesDaFonte;
            AutoScaleMode = AutoScaleMode.Font;
            Text = Textos.NomeDoApp;
            Icon = _icone;
            BackColor = Aparencia.Fundo;
            ForeColor = Aparencia.Texto;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1280, 690);
            MinimumSize = new Size(960, 480);

            _abas = new AbasDaJanela(MostrarTela, _toast.Mostrar);
            _abas.Adicionar(Textos.AbaGrade, _grade);
            _abas.Adicionar(Textos.AbaCadastro, _cadastro);
            _abas.Adicionar(Textos.AbaConfiguracao, _configuracaoGlobal);
            _abas.Adicionar(Textos.AbaRegistro, _log);
            _abas.Adicionar(Textos.AbaRegras, new TelaDeRegras(mensageiro, _modoEdicao));
            _logotipo = _icone.ToBitmap();
            _cabecalho = new CabecalhoDaJanela(_logotipo, _abas.Botoes);
            Controls.Add(_abas.Conteudo);
            Controls.Add(_avisos);
            AdicionarMoldura(DockStyle.Left);
            AdicionarMoldura(DockStyle.Right);
            AdicionarMoldura(DockStyle.Bottom);
            Controls.Add(_toast);
            Controls.Add(_cabecalho);
            ResumeLayout(true);

            _avisos.AccessibleName = Textos.LeitorAvisos;
            _cabecalho.PausaClicada += (remetente, argumentos) => SolicitarPausa();
            _cabecalho.EdicaoClicada += (remetente, argumentos) => _modoEdicao.Alternar();
            _modoEdicao.Alterado += (remetente, argumentos) => MostrarModo();
            MostrarModo();
            Identificador.Preencher(this);
            _timer.Tick += (remetente, argumentos) => Atualizar();
            _configuracaoService.ConfiguracaoAlterada += AoAlterarConfiguracao;
            _agendador.BipTocado += AoTocarBip;
        }

        public event EventHandler PausaSolicitada;

        /// <summary>O Windows esta desligando e pode matar o processo assim que este evento terminar.</summary>
        public event EventHandler SessaoEncerrada;

        /// <summary>So esconde no fechamento enquanto for falso.</summary>
        public bool Encerrando { get; set; }

        internal ModoEdicao ModoEdicao
        {
            get { return _modoEdicao; }
        }

        /// <summary>
        /// Cria a janela ainda escondida: sem ela nao ha como receber os avisos de outras threads nem o
        /// encerramento do Windows.
        /// </summary>
        public void Preparar()
        {
            CreateControl();
            // CreateControl nao cria a janela enquanto ela esta invisivel; ler Handle cria.
            _ = Handle;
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
            _abas.AtualizarOuAdiar(_grade);
            _abas.AtualizarOuAdiar(_cadastro);
            _abas.AtualizarOuAdiar(_configuracaoGlobal);
            MostrarAvisos();
            AtualizarEstado();
        }

        public void AtualizarEstado()
        {
            _cabecalho.MostrarEstado(_agendador.Pausado, _horaDoUltimoBip);
            _cabecalho.Arrumar(ClientSize.Width);
        }

        internal void MostrarTela(int indice)
        {
            _abas.Escolher(indice);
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

        protected override void OnLayout(LayoutEventArgs levent)
        {
            // Antes do base, que ja precisa da altura certa do cabecalho para posicionar o resto.
            if (_cabecalho != null)
            {
                _cabecalho.Arrumar(ClientSize.Width);
            }

            base.OnLayout(levent);
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible)
            {
                PrepararTelaAtual();
                Atualizar();
                CentralizarGrade();
            }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            bool minimizada = WindowState == FormWindowState.Minimized;
            if (_minimizada && !minimizada)
            {
                CentralizarGrade();
            }

            _minimizada = minimizada;
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);

            // Quem acabou de copiar um som para a pasta volta para ca esperando ver o aviso sumir.
            MostrarAvisos();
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
                _modoEdicao.Desligar();
                Hide();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            _abas.Atual.Rolar(e.Delta);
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

        /// <summary>Barra amarela em volta de tudo enquanto o Modo Edicao estiver ligado.</summary>
        private void AdicionarMoldura(DockStyle lado)
        {
            Panel barra = new Panel { Dock = lado, Size = new Size(5, 5), BackColor = Aparencia.Edicao, Visible = false };
            _moldura.Add(barra);
            Controls.Add(barra);
        }

        private void MostrarModo()
        {
            bool ligado = _modoEdicao.Ligado;
            SuspendLayout();
            _cabecalho.MostrarModo(ligado);
            _toast.Esconder();
            _moldura.ForEach(barra => barra.Visible = ligado);
            DescontarMoldura(ligado ? _moldura[0].Width : 0);
            OrdenarPaineis();
            ResumeLayout(true);
        }

        /// <summary>A moldura ocupa a margem do conteudo: se a grade estreitasse, perderia as legendas.</summary>
        private void DescontarMoldura(int recuo)
        {
            int diferenca = recuo - _recuoDaMoldura;
            Padding margem = _abas.Conteudo.Padding;
            _abas.Conteudo.Padding = new Padding(
                margem.Left - diferenca, margem.Top, margem.Right - diferenca, margem.Bottom - diferenca);
            _recuoDaMoldura = recuo;
        }

        private void MostrarAvisos()
        {
            _avisos.Mostrar(ObterAvisos());
            OrdenarPaineis();
        }

        /// <summary>
        /// O Windows Forms muda a ordem dos controles quando um deles aparece pela primeira vez, e o Dock segue essa
        /// ordem: o aviso ia parar em cima do cabecalho.
        /// </summary>
        private void OrdenarPaineis()
        {
            List<Control> ordem = new List<Control> { _toast, _abas.Conteudo, _avisos };
            ordem.AddRange(_moldura);
            ordem.Add(_cabecalho);
            for (int posicao = 0; posicao < ordem.Count; posicao++)
            {
                if (Controls.GetChildIndex(ordem[posicao]) != posicao)
                {
                    Controls.SetChildIndex(ordem[posicao], posicao);
                }
            }
        }

        private void SolicitarPausa()
        {
            if (_modoEdicao.Ligado)
            {
                PausaSolicitada?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>So ao abrir: durante o uso, a rolagem e de quem esta mexendo.</summary>
        private void CentralizarGrade()
        {
            if (IsHandleCreated)
            {
                // Adiado: so depois deste evento a grade tem o tamanho final.
                BeginInvoke((Action)(() =>
                {
                    _abas.AtualizarSeAtrasada(_grade);
                    _grade.CentralizarAgora();
                }));
            }
        }

        private void PrepararTelaAtual()
        {
            _configuracaoGlobal.TentarGravarPendencias();
            if (_abas.Atual == _configuracaoGlobal)
            {
                _configuracaoGlobal.RecarregarListas();
            }
            else if (_abas.Atual == _log)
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
                return new[] { Modelo.Preencher(Textos.AvisoPastaDeSonsIlegivel, DescricaoDeErro.Descrever(falha)) };
            }

            return AvisosDaConfiguracao.Obter(
                _configuracaoService.Atual,
                sons,
                _caminhos.PastaSons,
                _relogio.Agora,
                _configuracaoService.AvisoDeLeitura,
                _caminhos.Avisos);
        }

        private void AoAlterarConfiguracao(object remetente, EventArgs argumentos)
        {
            NaThreadDaTela(Atualizar);
        }

        private void AoTocarBip(object remetente, BipTocadoEventArgs argumentos)
        {
            NaThreadDaTela(() =>
            {
                _horaDoUltimoBip = argumentos.TocadoEm.ToString("HH:mm", CultureInfo.InvariantCulture);
                AtualizarEstado();
                _abas.AtualizarOuAdiar(_grade);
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
