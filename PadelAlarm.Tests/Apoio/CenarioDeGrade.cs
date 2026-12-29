using System;
using System.Globalization;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Tests.Apoio
{
    /// <summary>Segunda-feira 04/01/2027, 08:00, com a grade 06:00-07:15 e 07:15-08:30 ja replicada.</summary>
    public sealed class CenarioDeGrade
    {
        public static readonly DateTime Segunda = new DateTime(2027, 1, 4);

        public CenarioDeGrade()
        {
            Relogio = new RelogioFalso(Segunda.AddHours(8));
            Repository = new ConfiguracaoRepositoryFalso();
            Configuracao = new ConfiguracaoService(Repository);
            Grade = new GradeService(Configuracao, Relogio);
            Primeiro = Grade.AdicionarHorario(Hora("06:00"), Hora("07:15")).Id;
            Segundo = Grade.AdicionarHorario(Hora("07:15"), Hora("08:30")).Id;
            Grade.ReplicarParaSemana();
        }

        public RelogioFalso Relogio { get; }

        public ConfiguracaoRepositoryFalso Repository { get; }

        public ConfiguracaoService Configuracao { get; }

        public GradeService Grade { get; }

        public int Primeiro { get; }

        public int Segundo { get; }

        public static TimeSpan Hora(string texto)
        {
            return TimeSpan.Parse(texto, CultureInfo.InvariantCulture);
        }

        public ConfiguracaoBip Efetiva(int horarioId, DiaDaSemana dia)
        {
            return Grade.ObterEstadoDaCelula(horarioId, dia).Configuracao;
        }

        public void IrPara(DateTime momento)
        {
            Relogio.Agora = momento;
            Grade.AplicarReset();
        }
    }
}
