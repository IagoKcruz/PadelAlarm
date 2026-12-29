using System;
using System.Collections.Generic;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Tests.Interface
{
    internal sealed class RegistroEmMemoria : IRegistroDeBips
    {
        public List<string> Linhas { get; } = new List<string>();

        public List<string> Falhas { get; } = new List<string>();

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
        }

        public IReadOnlyList<string> LerDia(DateTime data)
        {
            return Linhas;
        }
    }
}
