using System;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Barrinha: o Chrome acompanha ao vivo, e a gravacao espera o usuario parar de mexer.</summary>
    internal sealed class VolumePresenter : IDisposable
    {
        private readonly IVolumeView _view;
        private readonly IConfiguracaoService _configuracaoService;
        private readonly IAudioService _audioService;
        private readonly AcoesDeEdicao _edicao;
        private readonly GravacaoAdiada _gravacao;

        public VolumePresenter(
            IVolumeView view,
            IConfiguracaoService configuracaoService,
            IAudioService audioService,
            AcoesDeEdicao edicao,
            ITemporizador temporizador,
            Action aoVencer)
        {
            _view = view;
            _configuracaoService = configuracaoService;
            _audioService = audioService;
            _edicao = edicao;
            _gravacao = new GravacaoAdiada(temporizador, Gravar, aoVencer);
        }

        public void Atualizar()
        {
            // O que ainda nao foi gravado e a mao do usuario no controle: nao pode ser desfeito por outra mudanca.
            if (!_gravacao.Pendente)
            {
                _view.Volume = _configuracaoService.Atual.Audio.VolumeMusica;
            }

            MostrarValor();
        }

        /// <summary>
        /// Sem volume gravado, o Chrome aberto depois do programa passa a valer: a barrinha em 100% faria a primeira seta
        /// jogar a musica para 95%.
        /// </summary>
        public void AdotarDoChrome()
        {
            if (!_gravacao.Pendente)
            {
                VolumeSemConfiguracao.AdotarDoChrome(_configuracaoService, _audioService);
            }
        }

        /// <summary>O usuario moveu a barrinha.</summary>
        public void VolumeMudou()
        {
            if (!_edicao.Ligado)
            {
                _edicao.Atualizar();
                return;
            }

            MostrarValor();
            _gravacao.Agendar();
            AplicarNoChrome(_view.Volume);
        }

        /// <summary>A musica passou a ser procurada em outra saida. Volume que ninguem escolheu nao e aplicado.</summary>
        public void AplicarNaSaidaNova()
        {
            if (_gravacao.Pendente || _configuracaoService.Atual.Audio.VolumeConhecido)
            {
                AplicarNoChrome(_view.Volume);
            }
        }

        /// <summary>Lanca excecao se nao conseguir gravar.</summary>
        public void GravarPendencia()
        {
            _gravacao.GravarAgora();
        }

        public void Dispose()
        {
            _gravacao.Dispose();
        }

        private void MostrarValor()
        {
            _view.MostrarValorDoVolume(Modelo.Preencher(Textos.VolumeEmPorcentagem, _view.Volume));
        }

        private void AplicarNoChrome(int volume)
        {
            bool aplicado = _audioService.DefinirVolumeDaMusica(
                _configuracaoService.Atual.Audio.DispositivoMusicaId, volume);
            _view.MostrarSituacaoDoVolume(aplicado ? string.Empty : Textos.VolumeSemMusica);
        }

        private void Gravar()
        {
            int volume = _view.Volume;
            if (_configuracaoService.ArquivoProtegido)
            {
                _configuracaoService.ManterVolumeEmMemoria(volume);
                AplicarNoChrome(volume);
                return;
            }

            try
            {
                _configuracaoService.Alterar(configuracao =>
                    configuracao.Audio.VolumeConhecido && configuracao.Audio.VolumeMusica == volume
                    ? configuracao
                    : configuracao.ComAudio(new ConfiguracaoDeAudio(
                        volume, configuracao.Audio.DispositivoMusicaId, configuracao.Audio.DispositivoBipId)));
            }
            catch (Exception)
            {
                // A barrinha vai voltar para o valor gravado; a musica precisa voltar junto. Desconhecido, a barrinha
                // mostra 100%, que ninguem escolheu.
                ConfiguracaoDeAudio gravado = _configuracaoService.Atual.Audio;
                if (gravado.VolumeConhecido)
                {
                    AplicarNoChrome(gravado.VolumeMusica);
                }

                throw;
            }

            // Um bip que comecou durante o ajuste ia devolver a musica ao volume antigo: avisado de novo, ele volta
            // para este.
            AplicarNoChrome(volume);
        }
    }
}
