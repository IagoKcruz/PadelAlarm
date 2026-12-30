using System;
using System.Collections.Generic;
using PadelAlarm.Infrastructure.Atualizacao;

namespace PadelAlarm.Tests.Atualizacao
{
    internal sealed class ChaveDeInicioFalsa : IChaveDeInicio
    {
        public string Valor { get; set; }

        public Exception FalhaAoLer { get; set; }

        public Exception FalhaAoGravar { get; set; }

        public List<string> Gravados { get; } = new List<string>();

        public string Ler()
        {
            return FalhaAoLer == null ? Valor : throw FalhaAoLer;
        }

        public void Gravar(string valor)
        {
            if (FalhaAoGravar != null)
            {
                throw FalhaAoGravar;
            }

            Gravados.Add(valor);
        }
    }
}
