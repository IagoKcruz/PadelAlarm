using System;
using Microsoft.Extensions.DependencyInjection;
using PadelAlarm.Desktop.Startup;

namespace PadelAlarm.Desktop
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            // A bandeja da Onda 3 entra aqui e mantem o processo vivo; ate la o app abre e encerra.
            using (ServiceProvider provider = ConfiguradorDeServicos.Criar(AppDomain.CurrentDomain.BaseDirectory))
            {
            }
        }
    }
}
