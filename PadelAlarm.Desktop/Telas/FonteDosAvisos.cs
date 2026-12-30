using System;
using System.Collections.Generic;
using PadelAlarm.Core.Application;
using PadelAlarm.Desktop.Grade;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Junta o que hoje impede ou ameaca um bip, para o cartao amarelo mostrar.</summary>
    internal sealed class FonteDosAvisos
    {
        private readonly IConfiguracaoService _configuracaoService;
        private readonly IAudioService _audioService;
        private readonly IRelogio _relogio;
        private readonly CaminhosDoApp _caminhos;

        public FonteDosAvisos(
            IConfiguracaoService configuracaoService,
            IAudioService audioService,
            IRelogio relogio,
            CaminhosDoApp caminhos)
        {
            _configuracaoService = configuracaoService;
            _audioService = audioService;
            _relogio = relogio;
            _caminhos = caminhos;
        }

        public IReadOnlyList<string> Obter()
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
    }
}
