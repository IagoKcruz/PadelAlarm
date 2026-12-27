using System;
using System.Collections.Generic;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Tests.Interface
{
    internal sealed class AgendadorFalso : IAgendador
    {
        private readonly List<string> _chamadas;

        public AgendadorFalso(List<string> chamadas)
        {
            _chamadas = chamadas;
        }

        public event EventHandler<BipTocadoEventArgs> BipTocado;

        public bool Pausado { get; private set; }

        public void Iniciar()
        {
            _chamadas.Add("iniciar agendador");
        }

        public void Parar()
        {
        }

        public void Pausar()
        {
            Pausado = true;
        }

        public void Retomar()
        {
            Pausado = false;
        }

        public void Tocar(Bip bip)
        {
            BipTocado?.Invoke(this, new BipTocadoEventArgs(bip, bip.Momento));
        }

        public void Dispose()
        {
            _chamadas.Add("descartar agendador");
        }
    }
}
