using System.Collections.Generic;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Grade;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>O que o presenter enxerga da aba Grade. Ela so mostra e avisa; quem decide e o presenter.</summary>
    internal interface ITelaDeGradeView
    {
        /// <summary>A grade inteira de uma vez: a matriz compara com a anterior e repinta so o que mudou.</summary>
        /// <param name="emAndamento">Null no intervalo entre horarios.</param>
        void MostrarGrade(IReadOnlyList<LinhaDaMatriz> linhas, DiaDaSemana hoje, HorarioNaData emAndamento);

        /// <summary>Rola ate a linha do horario ficar no meio.</summary>
        void MostrarNoMeio(int horarioId);

        void MostrarModo(bool editavel);

        /// <summary>No ponto em que o ultimo clique foi dado.</summary>
        void MostrarMenu(MenuDaCelula menu);

        void FecharMenu();

        void MostrarResultado(string texto);

        /// <summary>Abre o dialogo de inicio e fim de um dia. Devolve verdadeiro se ele gravou.</summary>
        bool MostrarDialogoDeHorario(Horario horario, DiaDaSemana dia);

        /// <summary>Abre o dialogo do bip. Devolve onde ele gravou, ou null se nao gravou.</summary>
        string MostrarDialogoDoBip(int horarioId, DiaDaSemana dia);
    }
}
