using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>
    /// Com o config.json protegido nao se sabe o volume da musica, e o padrao e 100%: com o amplificador no maximo, ele
    /// estouraria o som no clube. Vale entao o volume em que o Chrome ja esta. So chamar com ArquivoProtegido.
    /// </summary>
    internal static class VolumeSemConfiguracao
    {
        public static void AdotarDoChrome(IConfiguracaoService configuracaoService, IAudioService audioService)
        {
            ConfiguracaoDeAudio audio = configuracaoService.Atual.Audio;

            // Abaixo do maximo ele ja foi adotado ou escolhido na barrinha.
            if (audio.VolumeMusica == ConfiguracaoDeAudio.VolumeMaximo)
            {
                int? volume = audioService.ObterVolumeDaMusica(audio.DispositivoMusicaId);
                configuracaoService.ManterVolumeEmMemoria(volume ?? audio.VolumeMusica);
            }
        }
    }
}
