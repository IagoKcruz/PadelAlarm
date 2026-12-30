using System;
using System.Globalization;
using PadelAlarm.Desktop.Telas;

namespace PadelAlarm.Tests.Interface
{
    /// <summary>Guarda o que o presenter mandou mostrar. Os campos vao de 00:00 a 23:59, como os da janela.</summary>
    internal sealed class DialogoDeHorarioViewFalsa : IDialogoDeHorarioView
    {
        public TimeSpan Inicio { get; set; }

        public TimeSpan Fim { get; set; }

        public string Situacao { get; private set; }

        public bool PodeConfirmar { get; private set; }

        public bool Fechada { get; private set; }

        public string Periodo
        {
            get { return Formatar(Inicio) + "-" + Formatar(Fim); }
        }

        public void MostrarPeriodo(TimeSpan inicio, TimeSpan duracao)
        {
            Inicio = inicio;
            Fim = TimeSpan.FromMinutes((inicio + duracao).TotalMinutes % TimeSpan.FromDays(1).TotalMinutes);
        }

        public void MostrarSituacao(string situacao, bool podeConfirmar)
        {
            Situacao = situacao;
            PodeConfirmar = podeConfirmar;
        }

        public void Fechar()
        {
            Fechada = true;
        }

        private static string Formatar(TimeSpan hora)
        {
            return hora.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
        }
    }
}
