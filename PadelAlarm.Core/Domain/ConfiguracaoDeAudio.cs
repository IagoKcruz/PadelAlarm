using System;

namespace PadelAlarm.Core.Domain
{
    public sealed class ConfiguracaoDeAudio
    {
        public const int VolumeMaximo = 100;

        public ConfiguracaoDeAudio(
            int volumeMusica = VolumeMaximo,
            string dispositivoMusicaId = null,
            string dispositivoBipId = null)
        {
            if (volumeMusica < 0 || volumeMusica > VolumeMaximo)
            {
                throw new ArgumentOutOfRangeException(nameof(volumeMusica), "O volume deve estar entre 0 e 100.");
            }

            VolumeMusica = volumeMusica;
            DispositivoMusicaId = dispositivoMusicaId;
            DispositivoBipId = dispositivoBipId;
        }

        public static ConfiguracaoDeAudio CriarComVolumeDesconhecido()
        {
            return new ConfiguracaoDeAudio { VolumeConhecido = false };
        }

        /// <summary>
        /// Falso quando o config.json nao pode ser lido. VolumeMusica e entao so o que a barrinha mostra, e aplica-lo
        /// levaria a musica a 100%, com o amplificador no maximo.
        /// </summary>
        public bool VolumeConhecido { get; private set; } = true;

        /// <summary>Volume da sessao do Chrome, de 0 a 100.</summary>
        public int VolumeMusica { get; }

        /// <summary>Null significa o dispositivo padrao do Windows.</summary>
        public string DispositivoMusicaId { get; }

        /// <summary>Null significa o dispositivo padrao do Windows.</summary>
        public string DispositivoBipId { get; }
    }
}
