using System;
using PadelAlarm.Core.Application;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Junta os blocos da configuracao geral. Aqui fica so o que envolve mais de um deles.</summary>
    internal sealed class TelaDeConfiguracaoGlobalPresenter : IDisposable
    {
        private const int EsperaParaGravarMinutos = 1500;
        private const int EsperaParaGravarVolume = 600;

        private readonly ITelaDeConfiguracaoGlobalView _view;
        private readonly AcoesDeEdicao _edicao;

        /// <param name="criarTemporizador">Recebe a espera em milissegundos.</param>
        public TelaDeConfiguracaoGlobalPresenter(
            ITelaDeConfiguracaoGlobalView view,
            IConfiguracaoService configuracaoService,
            IAudioService audioService,
            ICadastroDeSons cadastroDeSons,
            ISeletorDeArquivo seletor,
            IMensageiro mensageiro,
            ModoEdicao modoEdicao,
            Func<int, ITemporizador> criarTemporizador)
        {
            _view = view;
            _edicao = new AcoesDeEdicao(mensageiro, modoEdicao, Atualizar);
            Minutagem = new MinutagemPresenter(
                view, configuracaoService, _edicao, criarTemporizador(EsperaParaGravarMinutos), TentarGravarPendencias);
            Volume = new VolumePresenter(
                view,
                configuracaoService,
                audioService,
                _edicao,
                criarTemporizador(EsperaParaGravarVolume),
                TentarGravarPendencias);
            Dispositivos = new DispositivosPresenter(
                view, configuracaoService, audioService, _edicao, Volume.AplicarNaSaidaNova);
            Sons = new SonsPresenter(view, configuracaoService, audioService, cadastroDeSons, seletor, _edicao);
            Sons.Testando += (remetente, argumentos) => TentarGravarPendencias();
            Sons.SomAdicionado += (remetente, argumentos) => RecarregarListas();

            modoEdicao.Desligando += (remetente, argumentos) => TentarGravarPendencias();
            modoEdicao.Alterado += (remetente, argumentos) => MostrarModo();
        }

        public MinutagemPresenter Minutagem { get; }

        public SonsPresenter Sons { get; }

        public DispositivosPresenter Dispositivos { get; }

        public VolumePresenter Volume { get; }

        public void Atualizar()
        {
            Minutagem.Atualizar();
            Sons.Atualizar();
            Dispositivos.Atualizar();
            Volume.Atualizar();
        }

        /// <summary>Dispositivos e sons mudam com o app aberto: adaptador USB plugado, arquivo novo na pasta.</summary>
        public void RecarregarListas()
        {
            _edicao.Tentar(() =>
            {
                Dispositivos.Recarregar();
                Sons.Recarregar();
            });
            _edicao.Tentar(Volume.AdotarDoChrome);
            Atualizar();
        }

        /// <summary>Botao "Procurar sons e saidas de novo".</summary>
        public void ProcurarDeNovo()
        {
            _edicao.SeEditando(RecarregarListas);
        }

        /// <summary>Lanca excecao se nao conseguir gravar.</summary>
        public void GravarPendencias()
        {
            try
            {
                Minutagem.GravarPendencia();
            }
            finally
            {
                // Uma falha nos minutos nao pode levar junto o volume.
                Volume.GravarPendencia();
            }
        }

        public void TentarGravarPendencias()
        {
            _edicao.Tentar(GravarPendencias);
        }

        public void Dispose()
        {
            Minutagem.Dispose();
            Volume.Dispose();
        }

        private void MostrarModo()
        {
            _view.MostrarTrava();
            if (!_edicao.Ligado)
            {
                // Uma lista que estava aberta pode estar mostrando uma opcao que nao foi gravada.
                Atualizar();
            }
        }
    }
}
