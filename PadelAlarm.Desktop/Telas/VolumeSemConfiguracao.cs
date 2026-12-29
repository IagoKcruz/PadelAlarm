using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Sem config.json legivel, vale o volume em que o Chrome ja esta.</summary>
    internal static class VolumeSemConfiguracao
    {
        // O app que caiu no meio de um bip deixa o Chrome mudo; adotar esse valor deixaria o clube sem musica.
        private const int QuaseMudo = 5;
        private const int VolumeSeguro = 30;

        /// <summary>
        /// So mexe no Chrome se ele estiver quase mudo. Com ele fechado, o volume continua desconhecido.
        /// </summary>
        public static void AdotarDoChrome(IConfiguracaoService configuracaoService, IAudioService audioService)
        {
            ConfiguracaoDeAudio audio = configuracaoService.Atual.Audio;
            int? volume = audio.VolumeConhecido ? null : audioService.ObterVolumeDaMusica(audio.DispositivoMusicaId);
            if (volume <= QuaseMudo)
            {
                volume = VolumeSeguro;
                audioService.DefinirVolumeDaMusica(audio.DispositivoMusicaId, VolumeSeguro);
            }

            if (volume.HasValue)
            {
                configuracaoService.ManterVolumeEmMemoria(volume.Value);
            }
        }
    }
}
