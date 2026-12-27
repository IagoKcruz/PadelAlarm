using System;
using System.Runtime.InteropServices;
using PadelAlarm.Infrastructure.Audio.Interop;

namespace PadelAlarm.Infrastructure.Audio
{
    internal sealed class SessaoDeAudio : ISessaoDeAudio
    {
        private readonly ISimpleAudioVolume _volume;
        private bool _liberada;

        /// <summary>Assume a posse do objeto COM.</summary>
        public SessaoDeAudio(object sessao)
        {
            _volume = (ISimpleAudioVolume)sessao;
        }

        public float Volume
        {
            get
            {
                Marshal.ThrowExceptionForHR(_volume.GetMasterVolume(out float volume));
                return volume;
            }

            set
            {
                Guid semContexto = Guid.Empty;
                Marshal.ThrowExceptionForHR(_volume.SetMasterVolume(value, ref semContexto));
            }
        }

        public void Dispose()
        {
            if (_liberada)
            {
                return;
            }

            _liberada = true;
            Marshal.ReleaseComObject(_volume);
        }
    }
}
