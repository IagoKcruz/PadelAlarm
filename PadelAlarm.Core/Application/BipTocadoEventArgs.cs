using System;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    public sealed class BipTocadoEventArgs : EventArgs
    {
        public BipTocadoEventArgs(Bip bip, DateTime tocadoEm)
        {
            Bip = bip;
            TocadoEm = tocadoEm;
        }

        public Bip Bip { get; }

        public DateTime TocadoEm { get; }
    }
}
