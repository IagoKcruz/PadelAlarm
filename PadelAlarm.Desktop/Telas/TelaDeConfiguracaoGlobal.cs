using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Controles;
using PadelAlarm.Desktop.Desenho;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Padrao global e audio. Tudo e gravado sozinho, sem botao de salvar. As decisoes estao nos presenters.</summary>
    internal sealed class TelaDeConfiguracaoGlobal : TelaBase, ITelaDeConfiguracaoGlobalView
    {
        private readonly TelaDeConfiguracaoGlobalPresenter _presenter;
        private readonly CaminhosDoApp _caminhos;

        private readonly CheckBox _preFinalLigado =
            new Chave { Text = Textos.TocarEsteBip, AccessibleName = Textos.LeitorTocarPreFinal };
        private readonly CheckBox _finalLigado =
            new Chave { Text = Textos.TocarEsteBip, AccessibleName = Textos.LeitorTocarFinal };
        private readonly CampoNumerico _minutos = CampoDeMinutos.Criar(ConfiguracaoBip.MinutosPreFinalPadrao);
        private readonly ComboBox _somPreFinal = PecasDaConfiguracao.CriarLista(Textos.LeitorSomDoPreFinal);
        private readonly ComboBox _somFinal = PecasDaConfiguracao.CriarLista(Textos.LeitorSomDoFinal);
        private readonly Button _testarPreFinal =
            Aparencia.CriarBotao(Textos.TestarSom, EstiloDeBotao.Secundario, Textos.LeitorTestarPreFinal);
        private readonly Button _testarFinal =
            Aparencia.CriarBotao(Textos.TestarSom, EstiloDeBotao.Secundario, Textos.LeitorTestarFinal);
        private readonly Button _adicionarSom = Aparencia.CriarBotao(Textos.AdicionarSom, EstiloDeBotao.Primario);
        private readonly Label _forasDoPreFinal = CriarAviso("HorariosForaDoPreFinal");
        private readonly Label _forasDoFinal = CriarAviso("HorariosForaDoFinal");
        private readonly Label _situacaoDoSom = PecasDaConfiguracao.CriarExplicacao(string.Empty);
        private readonly CartaoDoVolume _cartaoDoVolume = new CartaoDoVolume();
        private readonly CartaoDasSaidas _cartaoDasSaidas = new CartaoDasSaidas();

        public TelaDeConfiguracaoGlobal(
            IConfiguracaoService configuracaoService,
            IAudioService audioService,
            ICadastroDeSons cadastroDeSons,
            ISeletorDeArquivo seletor,
            CaminhosDoApp caminhos,
            IMensageiro mensageiro,
            ModoEdicao modoEdicao)
            : base(mensageiro, modoEdicao)
        {
            _caminhos = caminhos;
            _presenter = new TelaDeConfiguracaoGlobalPresenter(
                this,
                configuracaoService,
                audioService,
                cadastroDeSons,
                seletor,
                mensageiro,
                modoEdicao,
                espera => new TemporizadorDaTela(espera));

            AutoScroll = true;
            MontarTela();
            LigarEventos();

            AplicarTrava();
        }

        bool ISonsView.Descartada
        {
            get { return IsDisposed; }
        }

        int IMinutagemView.MinutosDigitados
        {
            get { return _minutos.ValorDigitado; }
        }

        int IVolumeView.Volume
        {
            get { return _cartaoDoVolume.Volume; }
            set { _cartaoDoVolume.Volume = value; }
        }

        /// <summary>Dispositivos e sons mudam com o app aberto: adaptador USB plugado, arquivo novo na pasta.</summary>
        public void RecarregarListas()
        {
            _presenter.RecarregarListas();
        }

        public override void Atualizar()
        {
            _presenter.Atualizar();
        }

        /// <summary>Lanca excecao se nao conseguir gravar.</summary>
        public void GravarPendencias()
        {
            _presenter.GravarPendencias();
        }

        public void TentarGravarPendencias()
        {
            _presenter.TentarGravarPendencias();
        }

        void ITelaDeConfiguracaoGlobalView.MostrarTrava()
        {
            AplicarTrava();
        }

        void IMinutagemView.MostrarBipsLigados(bool preFinal, bool final)
        {
            _preFinalLigado.Checked = preFinal;
            _finalLigado.Checked = final;
        }

        void IMinutagemView.MostrarMinutos(int minutos)
        {
            _minutos.Value = minutos;
        }

        void IMinutagemView.MostrarForaDoPadrao(string preFinal, string final)
        {
            MostrarAviso(_forasDoPreFinal, preFinal);
            MostrarAviso(_forasDoFinal, final);
        }

        void ISonsView.MostrarSons(EscolhaDeLista preFinal, EscolhaDeLista final)
        {
            PecasDaConfiguracao.Preencher(_somPreFinal, preFinal);
            PecasDaConfiguracao.Preencher(_somFinal, final);
        }

        void ISonsView.MostrarBotoesDeTeste(string texto, bool habilitados)
        {
            _testarPreFinal.Enabled = habilitados;
            _testarFinal.Enabled = habilitados;
            _testarPreFinal.Text = texto;
            _testarFinal.Text = texto;
        }

        void ISonsView.MostrarBotaoDeAdicionar(string texto, bool habilitado)
        {
            _adicionarSom.Enabled = habilitado;
            _adicionarSom.Text = texto;
        }

        void ISonsView.MostrarSituacaoDoSom(string situacao)
        {
            _situacaoDoSom.Text = situacao;
        }

        void IDispositivosView.MostrarSaidas(EscolhaDeLista musica, EscolhaDeLista bip)
        {
            _cartaoDasSaidas.MostrarSaidas(musica, bip);
        }

        void IDispositivosView.MostrarEfeitoDasSaidas(string efeito, bool alerta)
        {
            _cartaoDasSaidas.MostrarEfeitoDasSaidas(efeito, alerta);
        }

        void IVolumeView.MostrarValorDoVolume(string valor)
        {
            _cartaoDoVolume.MostrarValorDoVolume(valor);
        }

        void IVolumeView.MostrarSituacaoDoVolume(string situacao)
        {
            _cartaoDoVolume.MostrarSituacaoDoVolume(situacao);
        }

        internal void MoverVolume(int volume)
        {
            _cartaoDoVolume.Volume = volume;
            _presenter.Volume.VolumeMudou();
        }

        internal string SituacaoDoSom
        {
            get { return _situacaoDoSom.Text; }
        }

        internal string HorariosForaDoPreFinal
        {
            get { return _forasDoPreFinal.Text; }
        }

        internal string HorariosForaDoFinal
        {
            get { return _forasDoFinal.Text; }
        }

        internal Task AdicionarSomAsync()
        {
            return _presenter.Sons.AdicionarAsync();
        }

        internal Task TestarSomAsync(TipoBip tipo)
        {
            return _presenter.Sons.TestarAsync(tipo);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _presenter.Dispose();
            }

            base.Dispose(disposing);
        }

        private static Label CriarAviso(string nome)
        {
            Label aviso = PecasDaConfiguracao.CriarExplicacao(string.Empty);
            aviso.Name = nome;
            aviso.ForeColor = Aparencia.TextoDeAviso;
            aviso.Visible = false;
            return aviso;
        }

        private static Cartao CriarSecao(string titulo, string descricao, params Control[] controles)
        {
            return PecasDaConfiguracao.MontarSecao(new Cartao(), titulo, descricao, controles);
        }

        private static FlowLayoutPanel CriarColuna(params Control[] secoes)
        {
            FlowLayoutPanel coluna = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false
            };
            coluna.Controls.AddRange(secoes);
            return coluna;
        }

        private static void MostrarAviso(Label aviso, string texto)
        {
            aviso.Text = texto;
            aviso.Visible = texto.Length > 0;
        }

        private void MontarTela()
        {
            Button atualizarListas = Aparencia.CriarBotao(Textos.ProcurarSonsESaidas);
            atualizarListas.Click += (remetente, argumentos) => _presenter.ProcurarDeNovo();
            _situacaoDoSom.Name = "SituacaoDoSom";
            _situacaoDoSom.ForeColor = Aparencia.LigadoSobMouse;

            FlowLayoutPanel colunas = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };
            colunas.Controls.Add(CriarColuna(
                CriarSecao(
                    Textos.SecaoPreFinal,
                    Textos.SecaoPreFinalExplicacao,
                    _preFinalLigado,
                    CampoDeMinutos.CriarLinha(_minutos),
                    _forasDoPreFinal,
                    PecasDaConfiguracao.CriarLinha(_somPreFinal, _testarPreFinal)),
                CriarSecao(
                    Textos.SecaoFinal,
                    Textos.SecaoFinalExplicacao,
                    _finalLigado,
                    _forasDoFinal,
                    PecasDaConfiguracao.CriarLinha(_somFinal, _testarFinal)),
                CriarSecao(
                    Textos.SecaoSeusSons,
                    Modelo.Preencher(Textos.SecaoSeusSonsExplicacao, _caminhos.PastaSons),
                    PecasDaConfiguracao.CriarLinha(_adicionarSom, atualizarListas),
                    _situacaoDoSom)));
            colunas.Controls.Add(CriarColuna(
                _cartaoDoVolume.Montar(),
                _cartaoDasSaidas.Montar(),
                PecasDaConfiguracao.CriarExplicacao(Textos.ConfiguracaoExplicacao)));
            Controls.Add(colunas);
        }

        private void LigarEventos()
        {
            _preFinalLigado.Click += (remetente, argumentos) =>
                _presenter.Minutagem.LigarPreFinal(_preFinalLigado.Checked);
            _finalLigado.Click += (remetente, argumentos) => _presenter.Minutagem.LigarFinal(_finalLigado.Checked);
            _somPreFinal.SelectionChangeCommitted += (remetente, argumentos) =>
                _presenter.Sons.EscolherSom(TipoBip.PreFinal, PecasDaConfiguracao.ObterSelecionado(_somPreFinal));
            _somFinal.SelectionChangeCommitted += (remetente, argumentos) =>
                _presenter.Sons.EscolherSom(TipoBip.Final, PecasDaConfiguracao.ObterSelecionado(_somFinal));

            // TextChanged, e nao ValueChanged: o numero digitado so vira Value quando o campo perde o foco.
            _minutos.TextChanged += (remetente, argumentos) => _presenter.Minutagem.MinutosMudaram();
            _minutos.Leave += (remetente, argumentos) => TentarGravarPendencias();

            _cartaoDoVolume.LigarEventos(_presenter.Volume, TentarGravarPendencias);
            _cartaoDasSaidas.LigarEventos(_presenter.Dispositivos);

            _testarPreFinal.Click += async (remetente, argumentos) => await TestarSomAsync(TipoBip.PreFinal);
            _testarFinal.Click += async (remetente, argumentos) => await TestarSomAsync(TipoBip.Final);
            _adicionarSom.Click += async (remetente, argumentos) => await AdicionarSomAsync();
        }
    }
}
