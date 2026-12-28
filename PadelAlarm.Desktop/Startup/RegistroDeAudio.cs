using Microsoft.Extensions.DependencyInjection;
using PadelAlarm.Core.Application;
using PadelAlarm.Infrastructure.Audio;

namespace PadelAlarm.Desktop.Startup
{
    internal static class RegistroDeAudio
    {
        public static void Registrar(IServiceCollection services)
        {
            services.AddSingleton<IAudioService, AudioService>();
            services.AddSingleton<ICadastroDeSons, CadastroDeSons>();
        }
    }
}
