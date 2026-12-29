using Microsoft.Extensions.DependencyInjection;
using PadelAlarm.Core.Application;
using PadelAlarm.Desktop.Startup;
using PadelAlarm.Infrastructure.Audio;
using Xunit;

namespace PadelAlarm.Tests.Audio
{
    public class RegistroDeAudioTests
    {
        [Fact]
        public void AudioServiceEResolvidoComoInstanciaUnica()
        {
            ServiceCollection services = new ServiceCollection();
            ConfiguradorDeServicos.Registrar(services, new CaminhosDoApp(@"C:\PadelAlarm"));
            services.AddSingleton<IRegistroDeBips, RegistroDeBipsFalso>();

            using (ServiceProvider provider = services.BuildServiceProvider())
            {
                Assert.IsType<AudioService>(provider.GetRequiredService<IAudioService>());
                Assert.Same(provider.GetRequiredService<IAudioService>(), provider.GetRequiredService<IAudioService>());
                Assert.IsType<CadastroDeSons>(provider.GetRequiredService<ICadastroDeSons>());
            }
        }
    }
}
