using System.Collections.Generic;
using NAudio.CoreAudioApi;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Infrastructure.Audio
{
    /// <summary>
    /// Unico lugar que cria o MMDeviceEnumerator do NAudio. A trava existe porque todas as instancias compartilham
    /// o mesmo objeto COM: o Dispose de uma poderia invalidar a outra.
    /// </summary>
    internal static class DispositivosNAudio
    {
        private static readonly object Trava = new object();

        public static MMDevice Abrir(string dispositivoId)
        {
            lock (Trava)
            {
                using (MMDeviceEnumerator enumerador = new MMDeviceEnumerator())
                {
                    return enumerador.GetDevice(dispositivoId);
                }
            }
        }

        public static IReadOnlyList<DispositivoDeSaida> Listar(string padraoId)
        {
            List<DispositivoDeSaida> dispositivos = new List<DispositivoDeSaida>();
            lock (Trava)
            {
                using (MMDeviceEnumerator enumerador = new MMDeviceEnumerator())
                {
                    foreach (MMDevice dispositivo in enumerador.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
                    {
                        using (dispositivo)
                        {
                            string id = dispositivo.ID;
                            dispositivos.Add(new DispositivoDeSaida(id, dispositivo.FriendlyName, id == padraoId));
                        }
                    }
                }
            }

            return dispositivos;
        }
    }
}
