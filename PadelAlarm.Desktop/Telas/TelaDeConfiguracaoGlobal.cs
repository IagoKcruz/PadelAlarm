using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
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
        private readonly ComboBox _somPreFinal = CriarLista(Textos.LeitorSomDoPreFinal);
        private readonly ComboBox _somFinal = CriarLista(Textos.LeitorSomDoFinal);
        private readonly Button _testarPreFinal =
            Aparencia.CriarBotao(Textos.TestarSom, EstiloDeBotao.Secundario, Textos.LeitorTestarPreFinal);
        private readonly Button _testarFinal =
            Aparencia.CriarBotao(Textos.TestarSom, EstiloDeBotao.Secundario, Textos.LeitorTestarFinal);
        private readonly Button _adicionarSom = Aparencia.CriarBotao(Textos.AdicionarSom, EstiloDeBotao.Primario);
        private readonly Label _forasDoPreFinal = CriarAviso("HorariosForaDoPreFinal");
        private readonly Label _forasDoFinal = CriarAviso("HorariosForaDoFinal");
        private readonly Label _situacaoDoSom = CriarExplicacao(string.Empty);
        private readonly BarraDeVolume _volume = new BarraDeVolume
        {
            AccessibleName = Textos.VolumeDaMusica,
            Maximo = ConfiguracaoDeAudio.VolumeMaximo,
            Size = new Size(350, 32),
            Margin = new Padding(0, 6, 10, 3)
        };

        private readonly Label _valorDoVolume = new Label
        {
            AutoSize = true,
            Font = Aparencia.CriarFonteForte(15F),
            Margin = new Padding(3, 6, 3, 0)
        };

        private readonly Label _situacaoDoVolume = CriarExplicacao(string.Empty);
        private readonly ComboBox _saidaDaMusica = CriarLista(Textos.LeitorSaidaDaMusica);
        private readonly ComboBox _saidaDoBip = CriarLista(Textos.LeitorSaidaDosBips);
        private readonly Label _efeitoDasSaidas = CriarExplicacao(string.Empty);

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
            get { return _volume.Valor; }
            set { _volume.Valor = value; }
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
            Preencher(_somPreFinal, preFinal);
            Preencher(_somFinal, final);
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
            Preencher(_saidaDaMusica, musica);
            Preencher(_saidaDoBip, bip);
        }

        void IDispositivosView.MostrarEfeitoDasSaidas(string efeito, bool alerta)
        {
            _efeitoDasSaidas.ForeColor = alerta ? Aparencia.TextoDeAviso : Aparencia.TextoSecundario;
            _efeitoDasSaidas.Text = efeito;
        }

        void IVolumeView.MostrarValorDoVolume(string valor)
        {
            _valorDoVolume.Text = valor;
        }

        void IVolumeView.MostrarSituacaoDoVolume(string situacao)
        {
            _situacaoDoVolume.Text = situacao;
        }

        internal void MoverVolume(int volume)
        {
            _volume.Valor = volume;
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

        private static ComboBox CriarLista(string nome)
        {
            return new ListaSuspensa { Width = 310, Anchor = AnchorStyles.Left, AccessibleName = nome };
        }

        private static Label CriarExplicacao(string texto)
        {
            return new Label
            {
                Text = texto,
                AutoSize = true,
                MaximumSize = new Size(420, 0),
                ForeColor = Aparencia.TextoSecundario,
                Margin = new Padding(3, 3, 3, 6)
            };
        }

        private static Label CriarAviso(string nome)
        {
            Label aviso = CriarExplicacao(string.Empty);
            aviso.Name = nome;
            aviso.ForeColor = Aparencia.TextoDeAviso;
            aviso.Visible = false;
            return aviso;
        }

        private static FlowLayoutPanel CriarLinha(params Control[] controles)
        {
            FlowLayoutPanel linha = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Margin = new Padding(0)
            };
            linha.Controls.AddRange(controles);
            return linha;
        }

        private static Cartao CriarSecao(string titulo, string descricao, params Control[] controles)
        {
            FlowLayoutPanel conteudo = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                MinimumSize = new Size(450, 0),
                Location = new Point(18, 16)
            };
            conteudo.Controls.Add(new Label
            {
                Text = titulo,
                AutoSize = true,
                Font = Aparencia.CriarFonteForte(11F),
                Margin = new Padding(3, 0, 3, 0)
            });
            conteudo.Controls.Add(CriarExplicacao(descricao));
            conteudo.Controls.AddRange(controles);
            Cartao secao = new Cartao
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(0, 0, 18, 14),
                Margin = new Padding(0, 0, 14, 14)
            };
            secao.Controls.Add(conteudo);
            return secao;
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

        private static void Preencher(ComboBox lista, EscolhaDeLista escolha)
        {
            // Refazer a lista a cada gravacao fecharia o menu que o usuario pode estar usando.
            if (!lista.Items.Cast<OpcaoDeLista>().Select(opcao => opcao.Texto)
                .SequenceEqual(escolha.Opcoes.Select(opcao => opcao.Texto)))
            {
                lista.Items.Clear();
                lista.Items.AddRange(escolha.Opcoes.ToArray<object>());
            }

            lista.SelectedIndex = escolha.Selecionada;
        }

        private static void MostrarAviso(Label aviso, string texto)
        {
            aviso.Text = texto;
            aviso.Visible = texto.Length > 0;
        }

        private static string ObterSelecionado(ComboBox lista)
        {
            return ((OpcaoDeLista)lista.SelectedItem).Valor;
        }

        private void MontarTela()
        {
            Button atualizarListas = Aparencia.CriarBotao(Textos.ProcurarSonsESaidas);
            atualizarListas.Click += (remetente, argumentos) => _presenter.ProcurarDeNovo();
            _valorDoVolume.Name = "ValorDoVolume";
            _situacaoDoVolume.Name = "SituacaoDoVolume";
            _situacaoDoSom.Name = "SituacaoDoSom";
            _situacaoDoSom.ForeColor = Aparencia.LigadoSobMouse;
            _efeitoDasSaidas.Name = "EfeitoDasSaidas";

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
                    CriarLinha(_somPreFinal, _testarPreFinal)),
                CriarSecao(
                    Textos.SecaoFinal,
                    Textos.SecaoFinalExplicacao,
                    _finalLigado,
                    _forasDoFinal,
                    CriarLinha(_somFinal, _testarFinal)),
                CriarSecao(
                    Textos.SecaoSeusSons,
                    Modelo.Preencher(Textos.SecaoSeusSonsExplicacao, _caminhos.PastaSons),
                    CriarLinha(_adicionarSom, atualizarListas),
                    _situacaoDoSom)));
            colunas.Controls.Add(CriarColuna(
                CriarSecao(
                    Textos.VolumeDaMusica,
                    Textos.SecaoVolumeExplicacao,
                    CriarLinha(_volume, _valorDoVolume),
                    _situacaoDoVolume),
                CriarSecao(
                    Textos.SecaoSaidas,
                    Textos.SecaoSaidasExplicacao,
                    new Label { Text = Textos.SaidaDaMusica, AutoSize = true },
                    _saidaDaMusica,
                    CriarExplicacao(
                        Textos.SaidaDaMusicaExplicacao),
                    new Label { Text = Textos.SaidaDosBips, AutoSize = true, Margin = new Padding(3, 8, 3, 0) },
                    _saidaDoBip,
                    _efeitoDasSaidas),
                CriarExplicacao(
                    Textos.ConfiguracaoExplicacao)));
            Controls.Add(colunas);
        }

        private void LigarEventos()
        {
            _preFinalLigado.Click += (remetente, argumentos) =>
                _presenter.Minutagem.LigarPreFinal(_preFinalLigado.Checked);
            _finalLigado.Click += (remetente, argumentos) => _presenter.Minutagem.LigarFinal(_finalLigado.Checked);
            _somPreFinal.SelectionChangeCommitted += (remetente, argumentos) =>
                _presenter.Sons.EscolherSom(TipoBip.PreFinal, ObterSelecionado(_somPreFinal));
            _somFinal.SelectionChangeCommitted += (remetente, argumentos) =>
                _presenter.Sons.EscolherSom(TipoBip.Final, ObterSelecionado(_somFinal));

            // TextChanged, e nao ValueChanged: o numero digitado so vira Value quando o campo perde o foco.
            _minutos.TextChanged += (remetente, argumentos) => _presenter.Minutagem.MinutosMudaram();
            _minutos.Leave += (remetente, argumentos) => TentarGravarPendencias();

            _volume.Movida += (remetente, argumentos) => _presenter.Volume.VolumeMudou();
            _volume.MouseUp += (remetente, argumentos) => TentarGravarPendencias();
            _saidaDaMusica.SelectionChangeCommitted += (remetente, argumentos) =>
                _presenter.Dispositivos.EscolherSaidaDaMusica(ObterSelecionado(_saidaDaMusica));
            _saidaDoBip.SelectionChangeCommitted += (remetente, argumentos) =>
                _presenter.Dispositivos.EscolherSaidaDoBip(ObterSelecionado(_saidaDoBip));

            _testarPreFinal.Click += async (remetente, argumentos) => await TestarSomAsync(TipoBip.PreFinal);
            _testarFinal.Click += async (remetente, argumentos) => await TestarSomAsync(TipoBip.Final);
            _adicionarSom.Click += async (remetente, argumentos) => await AdicionarSomAsync();
        }
    }
}
