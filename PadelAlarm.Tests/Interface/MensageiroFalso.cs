using System.Collections.Generic;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Tests.Interface
{
    internal sealed class MensageiroFalso : IMensageiro
    {
        public List<string> Mensagens { get; } = new List<string>();

        public List<string> Perguntas { get; } = new List<string>();

        public List<string> Opcoes { get; } = new List<string>();

        public bool Resposta { get; set; } = true;

        public int? Escolha { get; set; }

        public void Informar(string texto)
        {
            Mensagens.Add(texto);
        }

        public bool Confirmar(string pergunta, string textoDoBotao)
        {
            Perguntas.Add(pergunta);
            return Resposta;
        }

        public int? Escolher(string pergunta, params string[] opcoes)
        {
            Mensagens.Add(pergunta);
            Opcoes.AddRange(opcoes);
            return Escolha;
        }
    }
}
