using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using PadelAlarm.Core.Application;
using PadelAlarm.Infrastructure.Audio;
using Xunit;

namespace PadelAlarm.Tests.Audio
{
    /// <summary>Audio real da maquina, so leitura. Nao acrescente aqui nada que toque som ou altere volume.</summary>
    public class CoreAudioDoWindowsTests
    {
        private readonly CoreAudioDoWindows _coreAudio = new CoreAudioDoWindows();

        [Fact]
        public void ListaOsDispositivosComUmPadraoNoMaximo()
        {
            IReadOnlyList<DispositivoDeSaida> dispositivos = _coreAudio.ListarDispositivos();

            Assert.All(dispositivos, dispositivo => Assert.False(string.IsNullOrEmpty(dispositivo.Id)));
            Assert.All(dispositivos, dispositivo => Assert.False(string.IsNullOrEmpty(dispositivo.Nome)));
            Assert.True(dispositivos.Count(dispositivo => dispositivo.Padrao) <= 1);
        }

        [Fact]
        public void IdDesconhecidoResolveParaOPadrao()
        {
            Assert.Equal(_coreAudio.ResolverDispositivo(null), _coreAudio.ResolverDispositivo("id-que-nao-existe"));
        }

        [Fact]
        public void ConsultasSimultaneasNaoInvalidamOsObjetosCom()
        {
            string padrao = _coreAudio.ResolverDispositivo(null);

            Parallel.For(0, 30, indice =>
            {
                Assert.Equal(padrao, _coreAudio.ResolverDispositivo(null));
                _coreAudio.ListarDispositivos();
            });
        }

        [Fact]
        public void EnumeraSessoesSemErro()
        {
            string padrao = _coreAudio.ResolverDispositivo(null);
            if (padrao != null)
            {
                Assert.Empty(_coreAudio.AbrirSessoes(padrao, "processo-que-nao-existe"));
            }
        }
    }
}
