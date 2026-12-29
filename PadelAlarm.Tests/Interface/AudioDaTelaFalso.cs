using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Tests.Interface
{
    internal sealed class AudioDaTelaFalso : IAudioService
    {
        private readonly List<string> _chamadas;

        public AudioDaTelaFalso(List<string> chamadas)
        {
            _chamadas = chamadas;
        }

        public List<string> Sons { get; } = new List<string> { "bip-simples.wav", "bip-duplo.wav" };

        public Exception FalhaAoTestar { get; set; }

        public IReadOnlyList<DispositivoDeSaida> ListarDispositivos()
        {
            return new[]
            {
                new DispositivoDeSaida("monitor", "Alto-falantes (Bematech)", true),
                new DispositivoDeSaida("usb", "Adaptador USB", false)
            };
        }

        public IReadOnlyList<string> ListarSons()
        {
            return Sons;
        }

        public ConfiguracaoDeAudio AudioDoUltimoTeste { get; private set; }

        /// <summary>Null e o Chrome fechado.</summary>
        public int? VolumeDoChrome { get; set; }

        public int? ObterVolumeDaMusica(string dispositivoMusicaId)
        {
            return VolumeDoChrome;
        }

        public bool DefinirVolumeDaMusica(string dispositivoMusicaId, int volume)
        {
            _chamadas.Add("volume " + volume);
            return true;
        }

        public Task TocarBipAsync(string som, ConfiguracaoDeAudio configuracao, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task TestarSomAsync(string som, ConfiguracaoDeAudio configuracao, CancellationToken cancellationToken)
        {
            AudioDoUltimoTeste = configuracao;
            _chamadas.Add("testar " + som);
            return FalhaAoTestar == null ? Task.CompletedTask : Task.FromException(FalhaAoTestar);
        }

        public void Dispose()
        {
            _chamadas.Add("descartar audio");
        }
    }
}
