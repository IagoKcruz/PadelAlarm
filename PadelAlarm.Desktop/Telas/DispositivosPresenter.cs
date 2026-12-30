using System;
using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Por onde sai a musica e por onde saem os bips.</summary>
    internal sealed class DispositivosPresenter
    {
        private readonly IDispositivosView _view;
        private readonly IConfiguracaoService _configuracaoService;
        private readonly IAudioService _audioService;
        private readonly AcoesDeEdicao _edicao;
        private readonly Action _aoMudarSaidaDaMusica;

        private IReadOnlyList<DispositivoDeSaida> _dispositivos = Array.Empty<DispositivoDeSaida>();

        public DispositivosPresenter(
            IDispositivosView view,
            IConfiguracaoService configuracaoService,
            IAudioService audioService,
            AcoesDeEdicao edicao,
            Action aoMudarSaidaDaMusica)
        {
            _view = view;
            _configuracaoService = configuracaoService;
            _audioService = audioService;
            _edicao = edicao;
            _aoMudarSaidaDaMusica = aoMudarSaidaDaMusica;
        }

        /// <summary>So le de novo; quem mostra e Atualizar.</summary>
        public void Recarregar()
        {
            _dispositivos = _audioService.ListarDispositivos();
        }

        public void Atualizar()
        {
            ConfiguracaoDeAudio audio = _configuracaoService.Atual.Audio;
            _view.MostrarSaidas(CriarEscolha(audio.DispositivoMusicaId), CriarEscolha(audio.DispositivoBipId));

            bool mesmaSaida = EscolhaDeLista.EhMesmoValor(
                ObterSaidaEmUso(audio.DispositivoMusicaId), ObterSaidaEmUso(audio.DispositivoBipId));
            _view.MostrarEfeitoDasSaidas(mesmaSaida ? Textos.SaidasIguais : Textos.SaidasDiferentes, !mesmaSaida);
        }

        public void EscolherSaidaDaMusica(string dispositivoId)
        {
            if (AlterarAudio(audio => audio.ComDispositivos(dispositivoId, audio.DispositivoBipId)))
            {
                _aoMudarSaidaDaMusica();
            }
        }

        public void EscolherSaidaDoBip(string dispositivoId)
        {
            AlterarAudio(audio => audio.ComDispositivos(audio.DispositivoMusicaId, dispositivoId));
        }

        private bool AlterarAudio(Func<ConfiguracaoDeAudio, ConfiguracaoDeAudio> alteracao)
        {
            return _edicao.TentarSeEditando(() => _configuracaoService.Alterar(
                configuracao => configuracao.ComAudio(alteracao(configuracao.Audio))));
        }

        private EscolhaDeLista CriarEscolha(string dispositivoId)
        {
            DispositivoDeSaida padrao = _dispositivos.FirstOrDefault(dispositivo => dispositivo.Padrao);
            OpcaoDeLista opcaoPadrao = new OpcaoDeLista(null, padrao == null
                ? Textos.SaidaPadrao
                : Modelo.Preencher(Textos.SaidaPadraoComNome, padrao.Nome));
            return EscolhaDeLista.Criar(
                new[] { opcaoPadrao }.Concat(
                    _dispositivos.Select(dispositivo => new OpcaoDeLista(dispositivo.Id, dispositivo.Nome))),
                dispositivoId,
                Textos.SaidaDesconectada);
        }

        /// <summary>So para o texto da tela; quem decide de verdade e o IAudioService, na hora do bip.</summary>
        private string ObterSaidaEmUso(string dispositivoId)
        {
            return _dispositivos.Any(dispositivo => EscolhaDeLista.EhMesmoValor(dispositivo.Id, dispositivoId))
                ? dispositivoId
                : _dispositivos.FirstOrDefault(dispositivo => dispositivo.Padrao)?.Id;
        }
    }
}
