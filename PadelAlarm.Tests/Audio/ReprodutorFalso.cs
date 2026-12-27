using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using PadelAlarm.Infrastructure.Audio;

namespace PadelAlarm.Tests.Audio
{
    internal sealed class ReprodutorFalso : IReprodutorDeSom
    {
        public List<string> Dispositivos { get; } = new List<string>();

        public Exception FalhaAoPreparar { get; set; }

        public int ReproducoesLiberadas { get; private set; }

        /// <summary>Roda no lugar do som.</summary>
        public Func<CancellationToken, Task> AoTocar { get; set; } = token => Task.CompletedTask;

        public IReproducaoDeSom Preparar(string arquivo, string dispositivoId)
        {
            if (FalhaAoPreparar != null)
            {
                throw FalhaAoPreparar;
            }

            Dispositivos.Add(dispositivoId);
            return new Reproducao(this);
        }

        private sealed class Reproducao : IReproducaoDeSom
        {
            private readonly ReprodutorFalso _reprodutor;

            public Reproducao(ReprodutorFalso reprodutor)
            {
                _reprodutor = reprodutor;
            }

            public Task TocarAsync(CancellationToken cancellationToken)
            {
                return _reprodutor.AoTocar(cancellationToken);
            }

            public void Dispose()
            {
                _reprodutor.ReproducoesLiberadas++;
            }
        }
    }
}
