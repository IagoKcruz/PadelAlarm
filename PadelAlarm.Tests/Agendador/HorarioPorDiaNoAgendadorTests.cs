using System;
using System.Linq;
using System.Threading.Tasks;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Tests.Apoio;
using Xunit;

namespace PadelAlarm.Tests.Agendador
{
    public sealed class HorarioPorDiaNoAgendadorTests : IDisposable
    {
        private readonly CenarioDoAgendador _cenario = new CenarioDoAgendador();

        public void Dispose()
        {
            _cenario.Dispose();
        }

        [Fact]
        public async Task BipTocaNoHorarioProprioDoDiaENaoNoDoMoldeInclusiveNaSemanaSeguinte()
        {
            _cenario.Base.Grade.AlterarHorarioNoDia(
                _cenario.Base.Primeiro, DiaDaSemana.Segunda, Hora("10:00"), Hora("11:30"));
            _cenario.Base.Grade.AplicarBip(
                _cenario.Base.Primeiro, DiaDaSemana.Segunda, new AlteracaoDeBip(minutosPreFinal: 5));
            _cenario.IniciarEm(CenarioDoAgendador.Em("06:00:00"));

            // Uma semana inteira, passando pelas viradas do dia, e a segunda seguinte.
            for (DateTime momento = CenarioDoAgendador.Em("06:00:00");
                momento <= CenarioDoAgendador.Em("12:00:00", 7);
                momento = momento.AddMinutes(1))
            {
                await _cenario.TickEm(momento);
            }

            foreach (int dia in new[] { 0, 7 })
            {
                Assert.Equal(
                    new[]
                    {
                        "08:20:00  TOCOU      pré-final de quadra do horário 07:15-08:30 (bip-simples.wav)",
                        "08:30:00  TOCOU      final de quadra do horário 07:15-08:30 (bip-duplo.wav)",
                        "11:25:00  TOCOU      pré-final de quadra do horário 10:00-11:30 (bip-simples.wav)",
                        "11:30:00  TOCOU      final de quadra do horário 10:00-11:30 (bip-duplo.wav)"
                    },
                    _cenario.Linhas(dia));
            }

            Assert.StartsWith("07:05:00  TOCOU", _cenario.Linhas(1).First());
        }

        [Fact]
        public async Task PassarParaAMadrugadaNaoReligaOBipDesativadoAntesDoFim()
        {
            _cenario.IniciarEm(CenarioDoAgendador.Em("20:00:00"));
            _cenario.Base.Grade.DefinirTodosOsBipsDaCelula(_cenario.Base.Primeiro, DiaDaSemana.Segunda, false);
            _cenario.Base.Grade.AlterarHorarioNoDia(
                _cenario.Base.Primeiro, DiaDaSemana.Segunda, Hora("23:30"), Hora("00:45"));

            await _cenario.TickEm(CenarioDoAgendador.Em("00:00:00", 1));
            await _cenario.TickEm(CenarioDoAgendador.Em("00:35:00", 1));
            await _cenario.TickEm(CenarioDoAgendador.Em("00:45:00", 1));
            Assert.Empty(_cenario.Audio.Tocados);

            await _cenario.TickEm(CenarioDoAgendador.Em("01:00:00", 1));
            Assert.True(_cenario.Base.Efetiva(_cenario.Base.Primeiro, DiaDaSemana.Segunda).FinalLigado);
        }

        [Fact]
        public async Task PassarOMoldeParaAMadrugadaNaoReligaOBipDesativadoAntesDoFim()
        {
            int noturno = _cenario.Base.Grade.AdicionarHorario(Hora("22:00"), Hora("23:15")).Id;
            _cenario.Base.Grade.ReplicarParaSemana();
            _cenario.IniciarEm(CenarioDoAgendador.Em("20:00:00"));
            _cenario.Base.Grade.DefinirTodosOsBipsDaCelula(noturno, DiaDaSemana.Segunda, false);
            _cenario.Base.Grade.AtualizarHorario(noturno, Hora("23:30"), Hora("00:45"));

            await _cenario.TickEm(CenarioDoAgendador.Em("00:00:00", 1));
            await _cenario.TickEm(CenarioDoAgendador.Em("00:35:00", 1));
            await _cenario.TickEm(CenarioDoAgendador.Em("00:45:00", 1));
            Assert.Empty(_cenario.Audio.Tocados);

            await _cenario.TickEm(CenarioDoAgendador.Em("00:50:00", 1));
            Assert.True(_cenario.Base.Efetiva(noturno, DiaDaSemana.Segunda).FinalLigado);
        }

        [Fact]
        public async Task MadrugadaSoDeDomingoTocaNaSegundaENaoNosOutrosDias()
        {
            _cenario.Base.Grade.AlterarHorarioNoDia(
                _cenario.Base.Primeiro, DiaDaSemana.Domingo, Hora("23:30"), Hora("00:45"));
            _cenario.IniciarEm(CenarioDoAgendador.Em("12:00:00", 5));

            for (DateTime momento = CenarioDoAgendador.Em("12:00:00", 5);
                momento <= CenarioDoAgendador.Em("01:00:00", 8);
                momento = momento.AddMinutes(1))
            {
                await _cenario.TickEm(momento);
            }

            Assert.Equal(
                new[] { "08:20:00", "08:30:00" }, _cenario.Linhas(6).Select(linha => linha.Substring(0, 8)));
            Assert.Equal(
                new[] { "00:35:00", "00:45:00", "07:05:00", "07:15:00", "08:20:00", "08:30:00" },
                _cenario.Linhas(7).Select(linha => linha.Substring(0, 8)));
            Assert.Empty(_cenario.Linhas(8));
        }

        [Fact]
        public async Task EsticarOHorarioDeHojeEmAndamentoTocaNoFimNovo()
        {
            _cenario.Base.Grade.AlterarHorarioNoDia(
                _cenario.Base.Segundo, DiaDaSemana.Segunda, Hora("10:00"), Hora("11:15"));
            _cenario.IniciarEm(CenarioDoAgendador.Em("07:00:00"));
            await _cenario.TickEm(CenarioDoAgendador.Em("07:05:00"));

            _cenario.Base.Grade.AlterarHorarioNoDia(
                _cenario.Base.Primeiro, DiaDaSemana.Segunda, Hora("06:00"), Hora("07:30"));
            for (int minuto = 6; minuto <= 40; minuto++)
            {
                await _cenario.TickEm(CenarioDoAgendador.Em("07:00:00").AddMinutes(minuto));
            }

            Assert.Equal(
                new[] { "07:05:00", "07:20:00", "07:30:00" },
                _cenario.Linhas().Select(linha => linha.Substring(0, 8)));
        }

        [Fact]
        public void SairDaMadrugadaNaoEmpurraAAlteracaoDeOntemParaASemanaSeguinte()
        {
            GradeService grade = _cenario.Base.Grade;
            grade.AlterarHorarioNoDia(_cenario.Base.Primeiro, DiaDaSemana.Segunda, Hora("23:30"), Hora("00:45"));
            grade.DefinirTodosOsBipsDaCelula(_cenario.Base.Primeiro, DiaDaSemana.Segunda, false);
            _cenario.Base.IrPara(CenarioDoAgendador.Em("00:10:00", 1));

            grade.VoltarAoMolde(_cenario.Base.Primeiro, DiaDaSemana.Segunda);

            Assert.True(_cenario.Base.Efetiva(_cenario.Base.Primeiro, DiaDaSemana.Segunda).FinalLigado);
        }

        private static TimeSpan Hora(string texto)
        {
            return CenarioDeGrade.Hora(texto);
        }
    }
}
