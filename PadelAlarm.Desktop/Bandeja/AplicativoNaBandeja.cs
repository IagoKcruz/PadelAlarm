using System;
using System.Drawing;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Desenho;
using PadelAlarm.Desktop.Mensagens;
using PadelAlarm.Desktop.Startup;
using PadelAlarm.Desktop.Telas;

namespace PadelAlarm.Desktop.Bandeja
{
    /// <summary>Mantem o processo vivo pelo icone da bandeja. So "desligar programa" e o Windows o encerram.</summary>
    internal sealed class AplicativoNaBandeja : ApplicationContext
    {
        private readonly IConfiguracaoService _configuracaoService;
        private readonly IAudioService _audioService;
        private readonly IAgendador _agendador;
        private readonly IRegistroDeBips _registro;
        private readonly IMensageiro _mensageiro;
        private readonly Action _descartarServicos;
        private readonly JanelaPrincipal _janela;
        private readonly ContextMenuStrip _menu = Aparencia.CriarMenu();
        private readonly ToolStripMenuItem _itemDePausa;
        private readonly Icon _iconeRodando = IconeDoApp.Criar(SystemInformation.SmallIconSize.Width, false);
        private readonly Icon _iconePausado = IconeDoApp.Criar(SystemInformation.SmallIconSize.Width, true);
        private readonly NotifyIcon _bandeja;
        private bool _encerrado;

        /// <param name="descartarServicos">Descarta o container, o que devolve o volume da musica.</param>
        public AplicativoNaBandeja(
            IConfiguracaoService configuracaoService,
            IGradeService gradeService,
            IAgendador agendador,
            IAudioService audioService,
            ICadastroDeSons cadastroDeSons,
            IRegistroDeBips registro,
            IRelogio relogio,
            CaminhosDoApp caminhos,
            IMensageiro mensageiro,
            ISeletorDeArquivo seletor,
            Action descartarServicos)
        {
            _configuracaoService = configuracaoService;
            _audioService = audioService;
            _agendador = agendador;
            _registro = registro;
            _mensageiro = mensageiro;
            _descartarServicos = descartarServicos;

            _janela = new JanelaPrincipal(
                configuracaoService,
                gradeService,
                agendador,
                audioService,
                cadastroDeSons,
                registro,
                relogio,
                caminhos,
                mensageiro,
                seletor);
            _janela.PausaSolicitada += (remetente, argumentos) => AlternarPausa();
            _janela.SessaoEncerrada += (remetente, argumentos) => Encerrar();

            ToolStripItem abrir = _menu.Items.Add(
                Modelo.Preencher(Textos.AbrirComVersao, VersaoDoPrograma.Numero),
                null,
                (remetente, argumentos) => _janela.Abrir());
            abrir.Font = new Font(abrir.Font, FontStyle.Bold);
            _itemDePausa = new ToolStripMenuItem(
                string.Empty, null, (remetente, argumentos) => AlternarPausaPelaBandeja());
            _menu.Items.Add(_itemDePausa);
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(Textos.DesligarPrograma, null, (remetente, argumentos) => Desligar());

            _bandeja = new NotifyIcon { ContextMenuStrip = _menu };
            _bandeja.MouseClick += (remetente, argumentos) =>
            {
                if (argumentos.Button == MouseButtons.Left)
                {
                    _janela.Abrir();
                }
            };
        }

        internal JanelaPrincipal Janela
        {
            get { return _janela; }
        }

        internal string TextoDeAbrir
        {
            get { return _menu.Items[0].Text; }
        }

        internal string TextoDaPausa
        {
            get { return _itemDePausa.Text; }
        }

        public void Iniciar()
        {
            _janela.Preparar();
            RecuperarVolumeDaMusica();
            _agendador.Iniciar();
            MostrarPausa();
            _bandeja.Visible = true;
            _janela.Abrir();
        }

        /// <summary>Alguem abriu o programa de novo. Vem de outra thread; falso se ja esta encerrando.</summary>
        internal bool AbrirAPedido()
        {
            if (_janela.Encerrando)
            {
                return false;
            }

            _janela.BeginInvoke((Action)_janela.Abrir);
            return true;
        }

        internal void AlternarPausa()
        {
            if (_agendador.Pausado)
            {
                _agendador.Retomar();
            }
            else
            {
                _agendador.Pausar();
            }

            MostrarPausa();
        }

        /// <summary>O icone fica fora da trava do Modo Edicao, entao silenciar tudo por ele pede confirmacao.</summary>
        internal void AlternarPausaPelaBandeja()
        {
            if (_agendador.Pausado)
            {
                AlternarPausa();
                return;
            }

            bool confirmado = _mensageiro.Confirmar(
                Textos.PerguntaPausar,
                Textos.PausarOsBips);

            // De novo: com a pergunta aberta, a pausa pode ter vindo pela janela, e alternar retomaria.
            if (confirmado && !_agendador.Pausado)
            {
                AlternarPausa();
            }
        }

        internal void Desligar()
        {
            if (_mensageiro.Confirmar(
                Textos.PerguntaDesligar, Textos.DesligarPrograma))
            {
                Encerrar();
            }
        }

        /// <summary>
        /// Sincrono do comeco ao fim: ao voltar daqui durante o desligamento do Windows, o processo pode morrer.
        /// </summary>
        internal void Encerrar()
        {
            if (_encerrado)
            {
                return;
            }

            _encerrado = true;
            _janela.Encerrando = true;
            _janela.PararDeEscutar();
            TentarOuRegistrar(_janela.GravarPendencias, Textos.FalhaAoGravarNoDesligamento);
            _janela.Hide();
            _bandeja.Visible = false;
            TentarOuRegistrar(_descartarServicos, Textos.FalhaAoDesligarOAudio);
            ExitThread();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _bandeja.Dispose();
                _menu.Dispose();
                _janela.Dispose();
                _iconeRodando.Dispose();
                _iconePausado.Dispose();
            }

            base.Dispose(disposing);
        }

        private void RecuperarVolumeDaMusica()
        {
            // Se o app morreu no meio de um bip, o Chrome ficou mudo e so volta por aqui.
            TentarOuRegistrar(
                () =>
                {
                    ConfiguracaoDeAudio audio = _configuracaoService.Atual.Audio;
                    if (audio.VolumeConhecido)
                    {
                        _audioService.DefinirVolumeDaMusica(audio.DispositivoMusicaId, audio.VolumeMusica);
                    }
                    else
                    {
                        VolumeSemConfiguracao.AdotarDoChrome(_configuracaoService, _audioService);
                    }
                },
                Textos.FalhaAoRecuperarOVolume);
        }

        private void TentarOuRegistrar(Action acao, string modeloDaFalha)
        {
            try
            {
                acao();
            }
            catch (Exception falha)
            {
                _registro.RegistrarFalha(Modelo.Preencher(modeloDaFalha, falha.Message));
            }
        }

        private void MostrarPausa()
        {
            bool pausado = _agendador.Pausado;
            _itemDePausa.Text = pausado ? Textos.RetomarOsBips : Textos.PausarOsBips;
            _bandeja.Icon = pausado ? _iconePausado : _iconeRodando;
            _bandeja.Text = pausado ? Textos.BandejaPausado : Textos.BandejaRodando;
            _janela.AtualizarEstado();
        }
    }
}
