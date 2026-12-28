using System;
using System.Diagnostics;
using NAudio.CoreAudioApi;

namespace PadelAlarm.UiTests
{
    /// <summary>
    /// So leitura. O PadelAlarm aplica o "volumeMusica" do config.json no Chrome ja na abertura; por isso o config de
    /// teste precisa levar o volume que o Chrome ja tem.
    /// </summary>
    internal static class VolumeDoChrome
    {
        private const int Cheio = 100;

        /// <summary>Null quando o Chrome nao tem sessao de audio aberta.</summary>
        public static int? Ler()
        {
            int? maior = null;
            using (MMDeviceEnumerator enumerador = new MMDeviceEnumerator())
            {
                foreach (MMDevice dispositivo in enumerador.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
                {
                    SessionCollection sessoes = dispositivo.AudioSessionManager.Sessions;
                    for (int indice = 0; indice < sessoes.Count; indice++)
                    {
                        if (EhDoChrome((int)sessoes[indice].GetProcessID))
                        {
                            int volume = (int)Math.Round(sessoes[indice].SimpleAudioVolume.Volume * Cheio);
                            maior = Math.Max(maior ?? 0, volume);
                        }
                    }
                }
            }

            return maior;
        }

        public static int LerOuCheio()
        {
            return Ler() ?? Cheio;
        }

        private static bool EhDoChrome(int processoId)
        {
            try
            {
                using (Process processo = Process.GetProcessById(processoId))
                {
                    return string.Equals(processo.ProcessName, "chrome", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch (ArgumentException)
            {
                return false;
            }
        }
    }
}
