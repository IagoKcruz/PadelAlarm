using System;
using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Medidor
{
    /// <summary>Segunda-feira 04/01/2027, 10:00, com 14 horarios de 1h15 (06:00 a 23:30) nos 7 dias.</summary>
    internal static class Cenario
    {
        public static readonly DateTime Agora = new DateTime(2027, 1, 4, 10, 0, 0);

        private static readonly DiaDaSemana[] Dias = (DiaDaSemana[])Enum.GetValues(typeof(DiaDaSemana));

        public static ConfiguracaoDoApp Simples()
        {
            List<Horario> horarios = CriarHorarios(14);
            return new ConfiguracaoDoApp().ComGrade(new GradeSemanal(horarios, CriarCelulas(horarios)));
        }

        /// <summary>Uma celula de cada tipo: travada, temporaria, dia desativado, horario proprio e minutos proprios.</summary>
        public static ConfiguracaoDoApp Variada()
        {
            List<Horario> horarios = CriarHorarios(14);
            horarios[5] = horarios[5].ComBips(null, null, 15);
            horarios[6] = horarios[6].ComBips(null, false, null);
            List<CelulaGrade> celulas = CriarCelulas(horarios);
            Trocar(celulas, new CelulaGrade(1, DiaDaSemana.Segunda, false, true, true));
            Trocar(celulas, new CelulaGrade(2, DiaDaSemana.Segunda, false, false, true));
            Trocar(celulas, new CelulaGrade(3, DiaDaSemana.Segunda, true, true, true));
            Trocar(celulas, new CelulaGrade(1, DiaDaSemana.Quarta, null, false, false, new DateTime(2027, 1, 7)));
            Trocar(celulas, new CelulaGrade(2, DiaDaSemana.Quarta, false, false, false, new DateTime(2027, 1, 7)));
            Trocar(celulas, new CelulaGrade(3, DiaDaSemana.Sexta, true, false, true));

            // Sabado inteiro desativado, com um cadeado no meio; domingo so de manha.
            foreach (Horario horario in horarios.Where(horario => horario.Id != 4))
            {
                Trocar(celulas, new CelulaGrade(horario.Id, DiaDaSemana.Sabado, false, false, false, new DateTime(2027, 1, 10)));
            }

            Trocar(celulas, new CelulaGrade(4, DiaDaSemana.Sabado, true, true, true));
            foreach (Horario horario in horarios.Where(horario => horario.Inicio < TimeSpan.FromHours(12)))
            {
                Trocar(celulas, new CelulaGrade(horario.Id, DiaDaSemana.Domingo, false, false, false, new DateTime(2027, 1, 11)));
            }

            ExcecaoDeHorario[] excecoes =
            {
                new ExcecaoDeHorario(4, DiaDaSemana.Quinta, new TimeSpan(9, 50, 0), new TimeSpan(10, 55, 0), 15),
                new ExcecaoDeHorario(2, DiaDaSemana.Terca, new TimeSpan(7, 20, 0), new TimeSpan(8, 30, 0)),
                new ExcecaoDeHorario(3, DiaDaSemana.Sexta, null, null, 5)
            };
            return new ConfiguracaoDoApp().ComGrade(new GradeSemanal(horarios, celulas, excecoes));
        }

        /// <summary>O ultimo horario ainda nao foi levado para os dias, o som final sumiu e um pre-final nao cabe.</summary>
        public static ConfiguracaoDoApp ComAvisos()
        {
            List<Horario> horarios = CriarHorarios(4);
            horarios[1] = horarios[1].ComBips(null, null, 90);
            GradeSemanal grade = new GradeSemanal(horarios, CriarCelulas(horarios.Take(3)));
            return new ConfiguracaoDoApp()
                .ComPadraoGlobal(new ConfiguracaoBip(somFinal: "sumiu.wav"))
                .ComGrade(grade);
        }

        private static List<Horario> CriarHorarios(int quantidade)
        {
            return Enumerable.Range(0, quantidade)
                .Select(indice => new Horario(
                    indice + 1,
                    TimeSpan.FromMinutes((6 * 60) + (75 * indice)),
                    TimeSpan.FromMinutes((6 * 60) + (75 * (indice + 1)))))
                .ToList();
        }

        private static List<CelulaGrade> CriarCelulas(IEnumerable<Horario> horarios)
        {
            return horarios.SelectMany(horario => Dias.Select(dia => new CelulaGrade(horario.Id, dia))).ToList();
        }

        private static void Trocar(List<CelulaGrade> celulas, CelulaGrade nova)
        {
            celulas[celulas.FindIndex(celula => celula.HorarioId == nova.HorarioId && celula.Dia == nova.Dia)] = nova;
        }
    }
}
