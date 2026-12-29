using System;
using System.Collections.Generic;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Tests.Persistencia
{
    internal sealed class RegistroDeBipsFalso : IRegistroDeBips
    {
        public List<string> Falhas { get; } = new List<string>();

        public List<string> Avisos { get; } = new List<string>();

        public void RegistrarBipTocado(Bip bip, DateTime tocadoEm)
        {
        }

        public void RegistrarBipDescartado(Bip bip, string motivo)
        {
        }

        public void RegistrarFalha(string mensagem)
        {
            Falhas.Add(mensagem);
        }

        public void RegistrarAviso(string mensagem)
        {
            Avisos.Add(mensagem);
        }

        public IReadOnlyList<string> LerDia(DateTime data)
        {
            return Falhas;
        }
    }
}
