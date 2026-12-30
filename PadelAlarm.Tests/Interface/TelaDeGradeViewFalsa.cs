using System.Collections.Generic;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Grade;
using PadelAlarm.Desktop.Telas;

namespace PadelAlarm.Tests.Interface
{
    internal sealed class TelaDeGradeViewFalsa : ITelaDeGradeView
    {
        public int GradesMostradas { get; private set; }

        public IReadOnlyList<LinhaDaMatriz> Linhas { get; private set; }

        public DiaDaSemana Hoje { get; private set; }

        public HorarioNaData EmAndamento { get; private set; }

        public List<int> NoMeio { get; } = new List<int>();

        public bool? Editavel { get; private set; }

        public MenuDaCelula Menu { get; private set; }

        public int MenusFechados { get; private set; }

        public List<string> Resultados { get; } = new List<string>();

        public string Resultado
        {
            get { return Resultados.Count == 0 ? null : Resultados[Resultados.Count - 1]; }
        }

        public List<string> Dialogos { get; } = new List<string>();

        public bool DialogoDeHorarioGrava { get; set; }

        /// <summary>O que o dialogo de inicio e fim faria nos services antes de fechar.</summary>
        public System.Action AoAbrirODialogoDeHorario { get; set; }

        /// <summary>Null: o dialogo do bip fecha sem gravar.</summary>
        public string OndeODialogoDoBipGrava { get; set; }

        public void MostrarGrade(IReadOnlyList<LinhaDaMatriz> linhas, DiaDaSemana hoje, HorarioNaData emAndamento)
        {
            GradesMostradas++;
            Linhas = linhas;
            Hoje = hoje;
            EmAndamento = emAndamento;
        }

        public void MostrarNoMeio(int horarioId)
        {
            NoMeio.Add(horarioId);
        }

        public void MostrarModo(bool editavel)
        {
            Editavel = editavel;
        }

        public void MostrarMenu(MenuDaCelula menu)
        {
            Menu = menu;
        }

        public void FecharMenu()
        {
            MenusFechados++;
        }

        public void MostrarResultado(string texto)
        {
            Resultados.Add(texto);
        }

        public bool MostrarDialogoDeHorario(Horario horario, DiaDaSemana dia)
        {
            Dialogos.Add("horario " + horario + " " + dia);
            AoAbrirODialogoDeHorario?.Invoke();
            return DialogoDeHorarioGrava;
        }

        public string MostrarDialogoDoBip(int horarioId, DiaDaSemana dia)
        {
            Dialogos.Add("bip " + horarioId + " " + dia);
            return OndeODialogoDoBipGrava;
        }
    }
}
