using System;
using System.Collections.Generic;
using PadelAlarm.Infrastructure.Audio;

namespace PadelAlarm.Tests.Audio
{
    internal sealed class SessaoFalsa : ISessaoDeAudio
    {
        private float _volume;

        public SessaoFalsa(float volume)
        {
            _volume = volume;
        }

        public List<float> Historico { get; } = new List<float>();

        public int Abertas { get; set; }

        public bool Morta { get; set; }

        public float Volume
        {
            get
            {
                LancarSeMorta();
                return _volume;
            }

            set
            {
                LancarSeMorta();
                _volume = value;
                Historico.Add(value);
            }
        }

        public void Dispose()
        {
            Abertas--;
        }

        private void LancarSeMorta()
        {
            if (Morta)
            {
                throw new InvalidOperationException("sessao morta");
            }
        }
    }
}
