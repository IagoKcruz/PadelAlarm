using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace PadelAlarm.UiTests
{
    /// <summary>
    /// Se o teste for morto no meio, o Windows encerra junto os apps que ele abriu. Sem isto sobraria um PadelAlarm
    /// rodando em uma area de trabalho que ninguem ve.
    /// </summary>
    internal static class GrupoDeProcessos
    {
        private const int LimiteEstendido = 9;
        private const int EncerrarAoFechar = 0x2000;

        private static readonly IntPtr Grupo = Criar();

        public static void Incluir(Process processo)
        {
            if (!AssignProcessToJobObject(Grupo, processo.Handle))
            {
                throw new Win32Exception();
            }
        }

        private static IntPtr Criar()
        {
            IntPtr grupo = CreateJobObject(IntPtr.Zero, null);
            Limites limites = new Limites { Opcoes = EncerrarAoFechar };
            if (!SetInformationJobObject(grupo, LimiteEstendido, ref limites, Marshal.SizeOf(limites)))
            {
                throw new Win32Exception();
            }

            return grupo;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr CreateJobObject(IntPtr seguranca, string nome);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetInformationJobObject(IntPtr grupo, int tipo, ref Limites limites, int tamanho);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AssignProcessToJobObject(IntPtr grupo, IntPtr processo);

        /// <summary>JOBOBJECT_EXTENDED_LIMIT_INFORMATION. So as opcoes importam; o resto vai zerado.</summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct Limites
        {
            public long TempoPorProcesso;
            public long TempoTotal;
            public int Opcoes;
            public UIntPtr MemoriaMinima;
            public UIntPtr MemoriaMaxima;
            public int ProcessosAtivos;
            public UIntPtr Afinidade;
            public int Prioridade;
            public int Agendamento;
            public long Leituras;
            public long Gravacoes;
            public long OutrasOperacoes;
            public long BytesLidos;
            public long BytesGravados;
            public long OutrosBytes;
            public UIntPtr LimiteDoProcesso;
            public UIntPtr LimiteDoGrupo;
            public UIntPtr PicoDoProcesso;
            public UIntPtr PicoDoGrupo;
        }
    }
}
