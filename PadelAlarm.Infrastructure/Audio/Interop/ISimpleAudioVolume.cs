using System;
using System.Runtime.InteropServices;

namespace PadelAlarm.Infrastructure.Audio.Interop
{
    /// <summary>"MasterVolume" aqui e o nome que o Windows da ao volume da sessao, nao ao do dispositivo.</summary>
    [ComImport]
    [Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface ISimpleAudioVolume
    {
        [PreserveSig]
        int SetMasterVolume(float level, ref Guid eventContext);

        [PreserveSig]
        int GetMasterVolume(out float level);

        [PreserveSig]
        int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid eventContext);
    }
}
