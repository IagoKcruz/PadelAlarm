using System.Collections.Generic;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Tests.Interface
{
    internal sealed class MensageiroFalso : IMensageiro
    {
        public List<string> Mensagens { get; } = new List<string>();

        public bool Resposta { get; set; } = true;

        public void Informar(string texto)
        {
            Mensagens.Add(texto);
        }

        public bool Confirmar(string pergunta, string textoDoBotao)
        {
            return Resposta;
        }
    }
}
