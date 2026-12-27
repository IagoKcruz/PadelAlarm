using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using PadelAlarm.Core.Application;
using PadelAlarm.Infrastructure.Audio.Interop;

namespace PadelAlarm.Infrastructure.Audio
{
    /// <summary>
    /// As sessoes usam COM direto, e nao o AudioSessionManager do NAudio 2.2.1: o finalizador dele pode lancar
    /// excecao se o dispositivo sumir, o que encerra o processo, e o Dispose nao solta os objetos COM na hora.
    /// </summary>
    internal sealed class CoreAudioDoWindows : ICoreAudio
    {
        private const int FluxoDeSaida = 0;
        private const int PapelConsole = 0;
        private const int DispositivoAtivo = 1;
        private const int SessaoExpirada = 2;
        private const int TodosOsContextos = 23;
        private const int NaoEncontrado = unchecked((int)0x80070490);

        public IReadOnlyList<DispositivoDeSaida> ListarDispositivos()
        {
            return DispositivosNAudio.Listar(ResolverDispositivo(null));
        }

        public string ResolverDispositivo(string dispositivoId)
        {
            IMMDeviceEnumerator enumerador = FabricaDeEnumerador.Criar();
            IMMDevice dispositivo = null;
            try
            {
                if (!string.IsNullOrEmpty(dispositivoId)
                    && enumerador.GetDevice(dispositivoId, out dispositivo) >= 0
                    && dispositivo.GetState(out int estado) >= 0
                    && estado == DispositivoAtivo)
                {
                    return ObterId(dispositivo);
                }

                Liberar(dispositivo);
                dispositivo = null;

                int resultado = enumerador.GetDefaultAudioEndpoint(FluxoDeSaida, PapelConsole, out dispositivo);
                if (resultado == NaoEncontrado)
                {
                    return null;
                }

                Marshal.ThrowExceptionForHR(resultado);
                return ObterId(dispositivo);
            }
            finally
            {
                Liberar(dispositivo);
                Liberar(enumerador);
            }
        }

        public IReadOnlyList<ISessaoDeAudio> AbrirSessoes(string dispositivoId, string nomeDoProcesso)
        {
            List<ISessaoDeAudio> encontradas = new List<ISessaoDeAudio>();
            try
            {
                UsarGerenciadorDeSessoes(
                    dispositivoId,
                    gerenciador => ColetarSessoes(gerenciador, nomeDoProcesso, encontradas));
                return encontradas;
            }
            catch
            {
                foreach (ISessaoDeAudio sessao in encontradas)
                {
                    sessao.Dispose();
                }

                throw;
            }
        }

        public void MaximizarSessaoDoApp(string dispositivoId)
        {
            UsarGerenciadorDeSessoes(dispositivoId, gerenciador =>
            {
                // Guid vazio e a sessao padrao do processo, a mesma em que o WasapiOut abre o som.
                Guid sessaoPadrao = Guid.Empty;
                Guid semContexto = Guid.Empty;
                Marshal.ThrowExceptionForHR(
                    gerenciador.GetSimpleAudioVolume(ref sessaoPadrao, 0, out ISimpleAudioVolume volume));
                try
                {
                    Marshal.ThrowExceptionForHR(volume.SetMasterVolume(1f, ref semContexto));
                    Marshal.ThrowExceptionForHR(volume.SetMute(false, ref semContexto));
                }
                finally
                {
                    Liberar(volume);
                }
            });
        }

        private static void ColetarSessoes(
            IAudioSessionManager2 gerenciador,
            string nomeDoProcesso,
            List<ISessaoDeAudio> encontradas)
        {
            Marshal.ThrowExceptionForHR(gerenciador.GetSessionEnumerator(out IAudioSessionEnumerator sessoes));
            try
            {
                Marshal.ThrowExceptionForHR(sessoes.GetCount(out int quantidade));
                for (int indice = 0; indice < quantidade; indice++)
                {
                    if (sessoes.GetSession(indice, out object sessao) < 0)
                    {
                        continue;
                    }

                    if (PertenceAoProcesso(sessao, nomeDoProcesso))
                    {
                        encontradas.Add(new SessaoDeAudio(sessao));
                    }
                    else
                    {
                        Liberar(sessao);
                    }
                }
            }
            finally
            {
                Liberar(sessoes);
            }
        }

        private static bool PertenceAoProcesso(object sessao, string nomeDoProcesso)
        {
            IAudioSessionControl2 controle = sessao as IAudioSessionControl2;
            if (controle == null
                || !(sessao is ISimpleAudioVolume)
                || controle.GetState(out int estado) < 0
                || estado == SessaoExpirada
                || controle.GetProcessId(out uint processoId) < 0)
            {
                return false;
            }

            try
            {
                using (Process processo = Process.GetProcessById((int)processoId))
                {
                    return string.Equals(processo.ProcessName, nomeDoProcesso, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch (Exception excecao) when (excecao is ArgumentException || excecao is InvalidOperationException)
            {
                // O processo pode encerrar entre a enumeracao e a consulta.
                return false;
            }
        }

        private static void UsarGerenciadorDeSessoes(string dispositivoId, Action<IAudioSessionManager2> acao)
        {
            IMMDeviceEnumerator enumerador = FabricaDeEnumerador.Criar();
            IMMDevice dispositivo = null;
            object gerenciador = null;
            try
            {
                Marshal.ThrowExceptionForHR(enumerador.GetDevice(dispositivoId, out dispositivo));
                Guid interfaceId = typeof(IAudioSessionManager2).GUID;
                Marshal.ThrowExceptionForHR(
                    dispositivo.Activate(ref interfaceId, TodosOsContextos, IntPtr.Zero, out gerenciador));
                acao((IAudioSessionManager2)gerenciador);
            }
            finally
            {
                Liberar(gerenciador);
                Liberar(dispositivo);
                Liberar(enumerador);
            }
        }

        private static string ObterId(IMMDevice dispositivo)
        {
            Marshal.ThrowExceptionForHR(dispositivo.GetId(out string id));
            return id;
        }

        private static void Liberar(object objetoCom)
        {
            if (objetoCom != null)
            {
                Marshal.ReleaseComObject(objetoCom);
            }
        }
    }
}
