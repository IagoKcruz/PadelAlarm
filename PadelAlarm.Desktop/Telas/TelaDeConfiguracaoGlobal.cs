using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Controles;
using PadelAlarm.Desktop.Desenho;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Padrao global e audio. Tudo e gravado sozinho, sem botao de salvar.</summary>
    internal sealed class TelaDeConfiguracaoGlobal : TelaBase
    {
        private const int EsperaParaGravarMinutos = 1500;
        private const int EsperaParaGravarVolume = 600;
        private const string TextoDeAdicionar = "Adicionar som";

        private readonly IConfiguracaoService _configuracaoService;
        private readonly IAudioService _audioService;
        private readonly ICadastroDeSons _cadastroDeSons;
        private readonly ISeletorDeArquivo _seletor;
        private readonly CaminhosDoApp _caminhos;

        private readonly CheckBox _preFinalLigado =
            new Chave { Text = "Tocar este bip", AccessibleName = "Tocar o bip pré-final" };
        private readonly CheckBox _finalLigado =
            new Chave { Text = "Tocar este bip", AccessibleName = "Tocar o bip final" };
        private readonly CampoNumerico _minutos = CampoDeMinutos.Criar(ConfiguracaoBip.MinutosPreFinalPadrao);
        private readonly ComboBox _somPreFinal = CriarLista("Som do pré-final");
        private readonly ComboBox _somFinal = CriarLista("Som do final");
        private readonly Button _testarPreFinal =
            Aparencia.CriarBotao("Testar som", EstiloDeBotao.Secundario, "Testar som do pré-final");
        private readonly Button _testarFinal =
            Aparencia.CriarBotao("Testar som", EstiloDeBotao.Secundario, "Testar som do final");
        private readonly Button _adicionarSom = Aparencia.CriarBotao(TextoDeAdicionar, EstiloDeBotao.Primario);
        private readonly Label _forasDoPreFinal = CriarAviso("HorariosForaDoPreFinal");
        private readonly Label _forasDoFinal = CriarAviso("HorariosForaDoFinal");
        private readonly Label _situacaoDoSom = CriarExplicacao(string.Empty);
        private readonly BarraDeVolume _volume = new BarraDeVolume
        {
            AccessibleName = "Volume da música",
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
        private readonly ComboBox _saidaDaMusica = CriarLista("Saída da música");
        private readonly ComboBox _saidaDoBip = CriarLista("Saída dos bips");
        private readonly Label _efeitoDasSaidas = CriarExplicacao(string.Empty);
        private readonly GravacaoAdiada _gravacaoDosMinutos;
        private readonly GravacaoAdiada _gravacaoDoVolume;

        private IReadOnlyList<DispositivoDeSaida> _dispositivos = Array.Empty<DispositivoDeSaida>();
        private IReadOnlyList<string> _sons = Array.Empty<string>();
        private bool _atualizando;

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
            _configuracaoService = configuracaoService;
            _audioService = audioService;
            _cadastroDeSons = cadastroDeSons;
            _seletor = seletor;
            _caminhos = caminhos;
            _gravacaoDosMinutos = new GravacaoAdiada(EsperaParaGravarMinutos, GravarMinutos, TentarGravarPendencias);
            _gravacaoDoVolume = new GravacaoAdiada(EsperaParaGravarVolume, GravarVolume, TentarGravarPendencias);

            AutoScroll = true;
            MontarTela();
            LigarEventos();

            modoEdicao.Desligando += (remetente, argumentos) => TentarGravarPendencias();
            modoEdicao.Alterado += (remetente, argumentos) =>
            {
                AplicarTrava();
                if (!modoEdicao.Ligado)
                {
                    // Uma lista que estava aberta pode estar mostrando uma opcao que nao foi gravada.
                    Atualizar();
                }
            };
            AplicarTrava();
        }

        /// <summary>Dispositivos e sons mudam com o app aberto: adaptador USB plugado, arquivo novo na pasta.</summary>
        public void RecarregarListas()
        {
            Tentar(() =>
            {
                _dispositivos = _audioService.ListarDispositivos();
                _sons = _audioService.ListarSons();
            });
            Atualizar();
        }

        public override void Atualizar()
        {
            ConfiguracaoBip padrao = _configuracaoService.Atual.PadraoGlobal;
            ConfiguracaoDeAudio audio = _configuracaoService.Atual.Audio;
            _atualizando = true;
            try
            {
                _preFinalLigado.Checked = padrao.PreFinalLigado;
                _finalLigado.Checked = padrao.FinalLigado;
                PreencherSons(_somPreFinal, padrao.SomPreFinal);
                PreencherSons(_somFinal, padrao.SomFinal);
                PreencherDispositivos(_saidaDaMusica, audio.DispositivoMusicaId);
                PreencherDispositivos(_saidaDoBip, audio.DispositivoBipId);

                // O que ainda nao foi gravado e a mao do usuario no controle: nao pode ser desfeito por outra mudanca.
                if (!_gravacaoDosMinutos.Pendente)
                {
                    _minutos.Value = padrao.MinutosPreFinal;
                }

                if (!_gravacaoDoVolume.Pendente)
                {
                    _volume.Valor = audio.VolumeMusica;
                }
            }
            finally
            {
                _atualizando = false;
            }

            _valorDoVolume.Text = _volume.Valor + "%";
            DescreverSaidas(audio);
            DescreverHorariosProprios(_configuracaoService.Atual.Grade.Horarios);
        }

        /// <summary>Lanca excecao se nao conseguir gravar.</summary>
        public void GravarPendencias()
        {
            try
            {
                _gravacaoDosMinutos.GravarAgora();
            }
            finally
            {
                // Uma falha nos minutos nao pode levar junto o volume.
                _gravacaoDoVolume.GravarAgora();
            }
        }

        public void TentarGravarPendencias()
        {
            Tentar(GravarPendencias);
        }

        internal void MoverVolume(int volume)
        {
            _volume.Valor = volume;
            AplicarVolumeAoVivo();
        }

        internal string SituacaoDoSom
        {
            get { return _situacaoDoSom.Text; }
        }

        internal async Task AdicionarSomAsync()
        {
            string origem = ModoEdicao.Ligado ? _seletor.EscolherSom() : null;

            // De novo: a janela pode ter ido para a bandeja com o seletor aberto.
            if (origem == null || !ModoEdicao.Ligado)
            {
                return;
            }

            _situacaoDoSom.Text = string.Empty;
            _adicionarSom.Enabled = false;
            _adicionarSom.Text = "Conferindo o arquivo...";
            try
            {
                ResultadoDoCadastroDeSom resultado =
                    await _cadastroDeSons.AdicionarAsync(origem, AcaoParaNomeExistente.Perguntar);
                if (!IsDisposed && resultado.Situacao == SituacaoDoCadastroDeSom.NomeJaExiste)
                {
                    resultado = await ResolverNomeExistenteAsync(origem, resultado);
                }

                if (!IsDisposed && resultado != null)
                {
                    MostrarCadastroDeSom(resultado);
                }
            }
            catch (Exception falha)
            {
                if (!IsDisposed)
                {
                    Mensageiro.Informar("O som não foi adicionado. " + DescricaoDeErro.Descrever(falha));
                }
            }
            finally
            {
                if (!IsDisposed)
                {
                    _adicionarSom.Text = TextoDeAdicionar;
                    _adicionarSom.Enabled = true;
                }
            }
        }

        internal async Task TestarSomAsync(TipoBip tipo)
        {
            if (!ModoEdicao.Ligado)
            {
                return;
            }

            TentarGravarPendencias();

            if (!_configuracaoService.Atual.Audio.VolumeConhecido)
            {
                // O Chrome pode ter sido aberto depois do programa, e o teste termina devolvendo o volume.
                VolumeSemConfiguracao.AdotarDoChrome(_configuracaoService, _audioService);
                Atualizar();
            }

            ConfiguracaoDoApp configuracao = _configuracaoService.Atual;
            string som = tipo == TipoBip.PreFinal
                ? configuracao.PadraoGlobal.SomPreFinal
                : configuracao.PadraoGlobal.SomFinal;

            HabilitarTestes(false);
            try
            {
                await _audioService.TestarSomAsync(som, configuracao.Audio, CancellationToken.None);
            }
            catch (OperationCanceledException)
            {
                // O programa foi desligado durante o teste.
            }
            catch (Exception falha)
            {
                if (!IsDisposed)
                {
                    Mensageiro.Informar("O som não tocou. " + DescricaoDeErro.Descrever(falha));
                }
            }
            finally
            {
                if (!IsDisposed)
                {
                    HabilitarTestes(true);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _gravacaoDosMinutos.Dispose();
                _gravacaoDoVolume.Dispose();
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

        private static void Selecionar(ComboBox lista, List<OpcaoDeLista> opcoes, string valor, string textoSeAusente)
        {
            if (!opcoes.Any(opcao => EhMesmoValor(opcao.Valor, valor)))
            {
                opcoes.Add(new OpcaoDeLista(valor, textoSeAusente));
            }

            // Refazer a lista a cada gravacao fecharia o menu que o usuario pode estar usando.
            if (!lista.Items.Cast<OpcaoDeLista>().Select(opcao => opcao.Texto).SequenceEqual(opcoes.Select(opcao => opcao.Texto)))
            {
                lista.Items.Clear();
                lista.Items.AddRange(opcoes.ToArray<object>());
            }

            lista.SelectedIndex = opcoes.FindIndex(opcao => EhMesmoValor(opcao.Valor, valor));
        }

        private static bool EhMesmoValor(string primeiro, string segundo)
        {
            return string.Equals(primeiro ?? string.Empty, segundo ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        }

        private void MontarTela()
        {
            Button atualizarListas = Aparencia.CriarBotao("Procurar sons e saídas de novo");
            atualizarListas.Click += (remetente, argumentos) => SeEditando(RecarregarListas);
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
                    "Pré-final de quadra",
                    "Aviso antecipado, alguns minutos antes de o horário acabar.",
                    _preFinalLigado,
                    CampoDeMinutos.CriarLinha(_minutos),
                    _forasDoPreFinal,
                    CriarLinha(_somPreFinal, _testarPreFinal)),
                CriarSecao(
                    "Final de quadra",
                    "Toca na hora exata em que o horário acaba.",
                    _finalLigado,
                    _forasDoFinal,
                    CriarLinha(_somFinal, _testarFinal)),
                CriarSecao(
                    "Seus sons",
                    "Escolha um arquivo WAV ou MP3 de até 30 segundos e 10 MB. Ele é copiado para "
                        + _caminhos.PastaSons + ", então o pendrive pode sair depois.",
                    CriarLinha(_adicionarSom, atualizarListas),
                    _situacaoDoSom)));
            colunas.Controls.Add(CriarColuna(
                CriarSecao(
                    "Volume da música",
                    "Controla só o Chrome; o volume geral do Windows não muda.",
                    CriarLinha(_volume, _valorDoVolume),
                    _situacaoDoVolume),
                CriarSecao(
                    "Saídas de som",
                    "Por onde sai a música e por onde saem os bips.",
                    new Label { Text = "Saída em que a música do Chrome está tocando:", AutoSize = true },
                    _saidaDaMusica,
                    CriarExplicacao(
                        "Esta opção NÃO muda a música de saída: só diz ao PadelAlarm onde procurar o Chrome. "
                        + "O Chrome toca na saída padrão do Windows."),
                    new Label { Text = "Saída dos bips:", AutoSize = true, Margin = new Padding(3, 8, 3, 0) },
                    _saidaDoBip,
                    _efeitoDasSaidas),
                CriarExplicacao(
                    "O teste de som abaixa a música e toca de verdade, igual ao bip. As alterações desta tela são "
                    + "salvas sozinhas.")));
            Controls.Add(colunas);
        }

        private void LigarEventos()
        {
            _preFinalLigado.Click += (remetente, argumentos) => AlterarPadrao(padrao => new ConfiguracaoBip(
                _preFinalLigado.Checked, padrao.FinalLigado, padrao.MinutosPreFinal, padrao.SomPreFinal, padrao.SomFinal));
            _finalLigado.Click += (remetente, argumentos) => AlterarPadrao(padrao => new ConfiguracaoBip(
                padrao.PreFinalLigado, _finalLigado.Checked, padrao.MinutosPreFinal, padrao.SomPreFinal, padrao.SomFinal));
            _somPreFinal.SelectionChangeCommitted += (remetente, argumentos) => AlterarPadrao(padrao => new ConfiguracaoBip(
                padrao.PreFinalLigado,
                padrao.FinalLigado,
                padrao.MinutosPreFinal,
                ObterSelecionado(_somPreFinal),
                padrao.SomFinal));
            _somFinal.SelectionChangeCommitted += (remetente, argumentos) => AlterarPadrao(padrao => new ConfiguracaoBip(
                padrao.PreFinalLigado,
                padrao.FinalLigado,
                padrao.MinutosPreFinal,
                padrao.SomPreFinal,
                ObterSelecionado(_somFinal)));

            // TextChanged, e nao ValueChanged: o numero digitado so vira Value quando o campo perde o foco.
            _minutos.TextChanged += (remetente, argumentos) =>
            {
                if (_atualizando)
                {
                    return;
                }

                if (ModoEdicao.Ligado)
                {
                    _gravacaoDosMinutos.Agendar();
                }
                else
                {
                    Atualizar();
                }
            };
            _minutos.Leave += (remetente, argumentos) => TentarGravarPendencias();

            _volume.Movida += (remetente, argumentos) => AplicarVolumeAoVivo();
            _volume.MouseUp += (remetente, argumentos) => TentarGravarPendencias();
            _saidaDaMusica.SelectionChangeCommitted += (remetente, argumentos) => MudarSaidaDaMusica();
            _saidaDoBip.SelectionChangeCommitted += (remetente, argumentos) => AlterarAudio(audio =>
                new ConfiguracaoDeAudio(audio.VolumeMusica, audio.DispositivoMusicaId, ObterSelecionado(_saidaDoBip)));

            _testarPreFinal.Click += async (remetente, argumentos) => await TestarSomAsync(TipoBip.PreFinal);
            _testarFinal.Click += async (remetente, argumentos) => await TestarSomAsync(TipoBip.Final);
            _adicionarSom.Click += async (remetente, argumentos) => await AdicionarSomAsync();
        }

        private static string ObterSelecionado(ComboBox lista)
        {
            return ((OpcaoDeLista)lista.SelectedItem).Valor;
        }

        private void AlterarPadrao(Func<ConfiguracaoBip, ConfiguracaoBip> alteracao)
        {
            AlterarSeEditando(
                configuracao => configuracao.ComPadraoGlobal(alteracao(configuracao.PadraoGlobal)));
        }

        private bool AlterarAudio(Func<ConfiguracaoDeAudio, ConfiguracaoDeAudio> alteracao)
        {
            return AlterarSeEditando(configuracao => configuracao.ComAudio(alteracao(configuracao.Audio)));
        }

        private bool AlterarSeEditando(Func<ConfiguracaoDoApp, ConfiguracaoDoApp> alteracao)
        {
            if (ModoEdicao.Ligado)
            {
                return Tentar(() => _configuracaoService.Alterar(alteracao));
            }

            // O controle ja mostra a escolha nova; volta para o que esta valendo.
            Atualizar();
            return false;
        }

        /// <summary>Devolve null se o usuario desistir.</summary>
        private async Task<ResultadoDoCadastroDeSom> ResolverNomeExistenteAsync(
            string origem,
            ResultadoDoCadastroDeSom existente)
        {
            int? escolha = Mensageiro.Escolher(
                existente.Mensagem, "Guardar como " + existente.NomeSugerido, "Substituir");
            if (!escolha.HasValue || !ModoEdicao.Ligado)
            {
                return null;
            }

            return await _cadastroDeSons.AdicionarAsync(
                origem, escolha == 0 ? AcaoParaNomeExistente.Renomear : AcaoParaNomeExistente.Substituir);
        }

        private void MostrarCadastroDeSom(ResultadoDoCadastroDeSom resultado)
        {
            if (resultado.Situacao != SituacaoDoCadastroDeSom.Adicionado)
            {
                Mensageiro.Informar(resultado.Mensagem);
                return;
            }

            RecarregarListas();
            _situacaoDoSom.Text = "Som " + resultado.Nome
                + " adicionado. Ele já está nas listas: escolha e clique em \"Testar som\".";
        }

        private void MudarSaidaDaMusica()
        {
            string dispositivo = ObterSelecionado(_saidaDaMusica);
            if (AlterarAudio(audio =>
                new ConfiguracaoDeAudio(audio.VolumeMusica, dispositivo, audio.DispositivoBipId)))
            {
                AplicarNoChrome(_volume.Valor);
            }
        }

        private void AplicarVolumeAoVivo()
        {
            if (!ModoEdicao.Ligado)
            {
                Atualizar();
                return;
            }

            _valorDoVolume.Text = _volume.Valor + "%";
            _gravacaoDoVolume.Agendar();
            AplicarNoChrome(_volume.Valor);
        }

        private void AplicarNoChrome(int volume)
        {
            bool aplicado = _audioService.DefinirVolumeDaMusica(
                _configuracaoService.Atual.Audio.DispositivoMusicaId, volume);
            _situacaoDoVolume.Text = aplicado
                ? string.Empty
                : "O Chrome não está tocando nesta saída agora. O volume entra quando a música começar.";
        }

        private void GravarMinutos()
        {
            int minutos = _minutos.ValorDigitado;
            _configuracaoService.Alterar(configuracao =>
            {
                ConfiguracaoBip padrao = configuracao.PadraoGlobal;
                return padrao.MinutosPreFinal == minutos
                    ? configuracao
                    : configuracao.ComPadraoGlobal(new ConfiguracaoBip(
                        padrao.PreFinalLigado, padrao.FinalLigado, minutos, padrao.SomPreFinal, padrao.SomFinal));
            });
        }

        private void GravarVolume()
        {
            int volume = _volume.Valor;
            if (_configuracaoService.ArquivoProtegido)
            {
                _configuracaoService.ManterVolumeEmMemoria(volume);
                return;
            }

            try
            {
                _configuracaoService.Alterar(configuracao => configuracao.Audio.VolumeMusica == volume
                    ? configuracao
                    : configuracao.ComAudio(new ConfiguracaoDeAudio(
                        volume, configuracao.Audio.DispositivoMusicaId, configuracao.Audio.DispositivoBipId)));
            }
            catch (Exception)
            {
                // A barrinha vai voltar para o valor gravado; a musica precisa voltar junto.
                AplicarNoChrome(_configuracaoService.Atual.Audio.VolumeMusica);
                throw;
            }
        }

        private void PreencherSons(ComboBox lista, string som)
        {
            Selecionar(
                lista,
                _sons.Select(nome => new OpcaoDeLista(nome, nome)).ToList(),
                som,
                string.IsNullOrEmpty(som) ? "(escolha um som)" : som + " (arquivo não encontrado)");
        }

        private void PreencherDispositivos(ComboBox lista, string dispositivoId)
        {
            DispositivoDeSaida padrao = _dispositivos.FirstOrDefault(dispositivo => dispositivo.Padrao);
            List<OpcaoDeLista> opcoes = new List<OpcaoDeLista>
            {
                new OpcaoDeLista(null, "Padrão do Windows" + (padrao == null ? string.Empty : " (" + padrao.Nome + ")"))
            };
            opcoes.AddRange(_dispositivos.Select(dispositivo => new OpcaoDeLista(dispositivo.Id, dispositivo.Nome)));
            Selecionar(lista, opcoes, dispositivoId, "Saída desconectada (usando a padrão do Windows)");
        }

        internal string HorariosForaDoPreFinal
        {
            get { return _forasDoPreFinal.Text; }
        }

        internal string HorariosForaDoFinal
        {
            get { return _forasDoFinal.Text; }
        }

        /// <summary>Sem isto, mudar o padrao pareceria funcionar e o bip continuaria saindo como antes.</summary>
        private void DescreverHorariosProprios(IReadOnlyList<Horario> horarios)
        {
            MostrarForas(
                _forasDoPreFinal,
                horarios.Count(horario => horario.PreFinalLigado.HasValue || horario.MinutosPreFinal.HasValue),
                horarios.Count);
            MostrarForas(_forasDoFinal, horarios.Count(horario => horario.FinalLigado.HasValue), horarios.Count);
        }

        private static void MostrarForas(Label aviso, int quantidade, int total)
        {
            string horarios = total == 1 ? " horário tem" : " horários têm";
            aviso.Text = quantidade == 0
                ? string.Empty
                : quantidade + " de " + total + horarios
                    + " ajuste próprio deste bip e não seguem tudo o que está aqui. Para seguir, clique em "
                    + "\"Voltar ao padrão global\" na aba Cadastro de horários.";
            aviso.Visible = quantidade > 0;
        }

        private void DescreverSaidas(ConfiguracaoDeAudio audio)
        {
            bool mesmaSaida = EhMesmoValor(
                ObterSaidaEmUso(audio.DispositivoMusicaId), ObterSaidaEmUso(audio.DispositivoBipId));
            _efeitoDasSaidas.ForeColor = mesmaSaida ? Aparencia.TextoSecundario : Aparencia.TextoDeAviso;
            _efeitoDasSaidas.Text = mesmaSaida
                ? "Mesma saída nos dois: a música abaixa sozinha na hora do bip."
                : "Saídas diferentes: a música NÃO abaixa na hora do bip.";
        }

        /// <summary>So para o texto da tela; quem decide de verdade e o IAudioService, na hora do bip.</summary>
        private string ObterSaidaEmUso(string dispositivoId)
        {
            return _dispositivos.Any(dispositivo => EhMesmoValor(dispositivo.Id, dispositivoId))
                ? dispositivoId
                : _dispositivos.FirstOrDefault(dispositivo => dispositivo.Padrao)?.Id;
        }

        private void HabilitarTestes(bool habilitado)
        {
            _testarPreFinal.Enabled = habilitado;
            _testarFinal.Enabled = habilitado;
            _testarPreFinal.Text = habilitado ? "Testar som" : "Tocando...";
            _testarFinal.Text = _testarPreFinal.Text;
        }
    }
}
