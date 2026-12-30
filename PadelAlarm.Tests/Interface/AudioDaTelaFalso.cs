using System;
using System.Collections.Generic;
using System.Linq;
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

        /// <summary>Para o teste de som ficar tocando ate alguem completar a tarefa.</summary>
        public Task TesteEmAndamento { get; set; } = Task.CompletedTask;

        /// <summary>Falso e o Chrome sem sessao de audio.</summary>
        public bool ChromeTocando { get; set; } = true;

        public Exception FalhaAoListar { get; set; }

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
            return FalhaAoListar == null ? Sons.ToList() : throw FalhaAoListar;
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
            return ChromeTocando;
        }

        public Task TocarBipAsync(string som, ConfiguracaoDeAudio configuracao, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task TestarSomAsync(string som, ConfiguracaoDeAudio configuracao, CancellationToken cancellationToken)
        {
            AudioDoUltimoTeste = configuracao;
            _chamadas.Add("testar " + som);
            return FalhaAoTestar == null ? TesteEmAndamento : Task.FromException(FalhaAoTestar);
        }

        public void Dispose()
        {
            _chamadas.Add("descartar audio");
        }
    }
}
