using System;
using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    public sealed class GradeService : IGradeService
    {
        private readonly IConfiguracaoService _configuracaoService;
        private readonly IRelogio _relogio;

        public GradeService(IConfiguracaoService configuracaoService, IRelogio relogio)
        {
            _configuracaoService = configuracaoService;
            _relogio = relogio;
        }

        public Horario ObterConflito(TimeSpan inicio, TimeSpan fim, int? horarioIdIgnorado = null)
        {
            Horario candidato = new Horario(0, inicio, fim);
            return _configuracaoService.Atual.Grade.Horarios
                .FirstOrDefault(horario => horario.Id != horarioIdIgnorado && horario.Sobrepoe(candidato));
        }

        public Horario AdicionarHorario(TimeSpan inicio, TimeSpan fim)
        {
            Horario novo = null;
            AlterarGrade(grade =>
            {
                int id = grade.Horarios.Select(horario => horario.Id).DefaultIfEmpty(0).Max() + 1;
                novo = new Horario(id, inicio, fim);
                ValidarSobreposicao(grade, novo);
                return new GradeSemanal(grade.Horarios.Concat(new[] { novo }), grade.Celulas);
            });
            return novo;
        }

        public void AtualizarHorario(int horarioId, TimeSpan inicio, TimeSpan fim)
        {
            AlterarGrade(grade =>
            {
                Horario atualizado = grade.ObterHorario(horarioId).ComPeriodo(inicio, fim);
                ValidarSobreposicao(grade, atualizado);
                ValidarMinutosNaDuracao(atualizado);
                return SubstituirHorarios(grade, horario => horario.Id == horarioId ? atualizado : horario);
            });
        }

        public void RemoverHorario(int horarioId)
        {
            AlterarGrade(grade =>
            {
                grade.ObterHorario(horarioId);
                return new GradeSemanal(
                    grade.Horarios.Where(horario => horario.Id != horarioId),
                    grade.Celulas.Where(celula => celula.HorarioId != horarioId));
            });
        }

        public void ReplicarParaSemana()
        {
            AlterarGrade(grade =>
            {
                List<CelulaGrade> novas = grade.Horarios
                    .SelectMany(horario => Calendario.DiasDaSemana
                        .Where(dia => grade.ObterCelula(horario.Id, dia) == null)
                        .Select(dia => new CelulaGrade(horario.Id, dia)))
                    .ToList();
                return novas.Count == 0 ? grade : new GradeSemanal(grade.Horarios, grade.Celulas.Concat(novas));
            });
        }

        public void ConfigurarPreFinal(int horarioId, bool? preFinalLigado, int? minutosPreFinal, bool aplicarEmTodos)
        {
            AlterarGrade(grade =>
            {
                grade.ObterHorario(horarioId);
                GradeSemanal nova = SubstituirHorarios(grade, horario =>
                {
                    if (!aplicarEmTodos && horario.Id != horarioId)
                    {
                        return horario;
                    }

                    Horario configurado = horario.ComPreFinal(
                        preFinalLigado ?? horario.PreFinalLigado,
                        minutosPreFinal ?? horario.MinutosPreFinal);
                    ValidarMinutosNaDuracao(configurado);
                    return configurado;
                });

                if (!aplicarEmTodos || !preFinalLigado.HasValue)
                {
                    return nova;
                }

                // Sem a sobrescrita da celula, inclusive a travada, passa a valer o que foi aplicado no horario.
                return SubstituirCelulas(nova, celula => new CelulaGrade(
                    celula.HorarioId,
                    celula.Dia,
                    null,
                    celula.FinalLigado,
                    celula.CadeadoFechado,
                    celula.ExpiraEm));
            });
        }

        public void RestaurarPadraoDoHorario(int horarioId)
        {
            AlterarGrade(grade =>
            {
                Horario restaurado = grade.ObterHorario(horarioId).ComPreFinal(null, null);
                return SubstituirHorarios(grade, horario => horario.Id == horarioId ? restaurado : horario);
            });
        }

        public EstadoDaCelula ObterEstadoDaCelula(int horarioId, DiaDaSemana dia)
        {
            ConfiguracaoDoApp configuracao = _configuracaoService.Atual;
            Horario horario = configuracao.Grade.ObterHorario(horarioId);
            CelulaGrade celula = configuracao.Grade.ObterCelula(horarioId, dia);
            if (celula == null)
            {
                return null;
            }

            DateTime agora = _relogio.Agora;
            return new EstadoDaCelula(
                CascataDeConfiguracao.Resolver(configuracao.PadraoGlobal, horario, celula, agora),
                celula.CadeadoFechado,
                celula.PossuiAlteracao && !ExpiracaoDeCelula.EstaVencida(celula, agora));
        }

        public void DefinirBipDaCelula(int horarioId, DiaDaSemana dia, TipoBip tipo, bool ligado)
        {
            AlterarCelula(horarioId, dia, (configuracao, horario, celula) => tipo == TipoBip.PreFinal
                ? CriarCelulaAlterada(configuracao, horario, celula, ligado, celula.FinalLigado)
                : CriarCelulaAlterada(configuracao, horario, celula, celula.PreFinalLigado, ligado));
        }

        public void DefinirTodosOsBipsDaCelula(int horarioId, DiaDaSemana dia, bool ligado)
        {
            AlterarCelula(horarioId, dia, (configuracao, horario, celula) =>
                CriarCelulaAlterada(configuracao, horario, celula, ligado, ligado));
        }

        public void DefinirCadeado(int horarioId, DiaDaSemana dia, bool fechado)
        {
            AlterarCelula(horarioId, dia, (configuracao, horario, celula) =>
            {
                if (celula.CadeadoFechado == fechado)
                {
                    return celula;
                }

                return fechado
                    ? new CelulaGrade(horarioId, dia, celula.PreFinalLigado, celula.FinalLigado, true)
                    : new CelulaGrade(horarioId, dia);
            });
        }

        public int DesativarDia(DiaDaSemana dia)
        {
            return AlterarDia(dia, (horario, agora) => new CelulaGrade(
                horario.Id,
                dia,
                false,
                false,
                false,
                ExpiracaoDeCelula.Calcular(horario, dia, agora)));
        }

        public int ReativarDia(DiaDaSemana dia)
        {
            return AlterarDia(dia, (horario, agora) => new CelulaGrade(horario.Id, dia));
        }

        public int AplicarReset()
        {
            int vencidas = 0;
            AlterarGrade(grade =>
            {
                DateTime agora = _relogio.Agora;
                vencidas = grade.Celulas.Count(celula => ExpiracaoDeCelula.EstaVencida(celula, agora));
                return vencidas == 0 ? grade : SubstituirCelulas(grade, celula => LimparSeVencida(celula, agora));
            });
            return vencidas;
        }

        public IReadOnlyList<Bip> ObterBips(DateTime depoisDe, DateTime ate)
        {
            return AgendaDeBips.Calcular(_configuracaoService.Atual, depoisDe, ate);
        }

        private static void ValidarSobreposicao(GradeSemanal grade, Horario candidato)
        {
            Horario conflito = grade.Horarios
                .FirstOrDefault(horario => horario.Id != candidato.Id && horario.Sobrepoe(candidato));
            if (conflito != null)
            {
                throw new HorarioSobrepostoException(candidato, conflito);
            }
        }

        private static void ValidarMinutosNaDuracao(Horario horario)
        {
            if (horario.MinutosPreFinal >= horario.Duracao.TotalMinutes)
            {
                throw new ArgumentException(
                    "Os minutos do pre-final devem ser menores que a duracao do horario " + horario + ".");
            }
        }

        private static GradeSemanal SubstituirHorarios(GradeSemanal grade, Func<Horario, Horario> substituicao)
        {
            return new GradeSemanal(grade.Horarios.Select(substituicao), grade.Celulas);
        }

        private static GradeSemanal SubstituirCelulas(GradeSemanal grade, Func<CelulaGrade, CelulaGrade> substituicao)
        {
            return new GradeSemanal(grade.Horarios, grade.Celulas.Select(substituicao));
        }

        private static CelulaGrade LimparSeVencida(CelulaGrade celula, DateTime agora)
        {
            return ExpiracaoDeCelula.EstaVencida(celula, agora)
                ? new CelulaGrade(celula.HorarioId, celula.Dia)
                : celula;
        }

        private CelulaGrade CriarCelulaAlterada(
            ConfiguracaoDoApp configuracao,
            Horario horario,
            CelulaGrade celula,
            bool? preFinalLigado,
            bool? finalLigado)
        {
            if (celula.CadeadoFechado)
            {
                return new CelulaGrade(celula.HorarioId, celula.Dia, preFinalLigado, finalLigado, true);
            }

            // Remarcar o que ja e o valor herdado desfaz a alteracao, senao ela esconderia mudancas no horario.
            DateTime agora = _relogio.Agora;
            ConfiguracaoBip herdada = CascataDeConfiguracao.Resolver(configuracao.PadraoGlobal, horario, null, agora);
            return new CelulaGrade(
                celula.HorarioId,
                celula.Dia,
                preFinalLigado == herdada.PreFinalLigado ? null : preFinalLigado,
                finalLigado == herdada.FinalLigado ? null : finalLigado,
                false,
                ExpiracaoDeCelula.Calcular(horario, celula.Dia, agora));
        }

        private void AlterarCelula(
            int horarioId,
            DiaDaSemana dia,
            Func<ConfiguracaoDoApp, Horario, CelulaGrade, CelulaGrade> alteracao)
        {
            _configuracaoService.Alterar(configuracao =>
            {
                Horario horario = configuracao.Grade.ObterHorario(horarioId);
                CelulaGrade atual = configuracao.Grade.ObterCelula(horarioId, dia);
                if (atual == null)
                {
                    throw new InvalidOperationException("O horario " + horario + " ainda nao foi replicado para a semana.");
                }

                CelulaGrade nova = alteracao(configuracao, horario, LimparSeVencida(atual, _relogio.Agora));
                return ReferenceEquals(atual, nova)
                    ? configuracao
                    : configuracao.ComGrade(SubstituirCelulas(
                        configuracao.Grade,
                        celula => ReferenceEquals(celula, atual) ? nova : celula));
            });
        }

        private int AlterarDia(DiaDaSemana dia, Func<Horario, DateTime, CelulaGrade> criarCelula)
        {
            int travadas = 0;
            AlterarGrade(grade =>
            {
                DateTime agora = _relogio.Agora;
                travadas = grade.Celulas.Count(celula => celula.Dia == dia && celula.CadeadoFechado);
                return SubstituirCelulas(grade, celula => celula.Dia != dia || celula.CadeadoFechado
                    ? celula
                    : criarCelula(grade.ObterHorario(celula.HorarioId), agora));
            });
            return travadas;
        }

        private void AlterarGrade(Func<GradeSemanal, GradeSemanal> alteracao)
        {
            _configuracaoService.Alterar(configuracao =>
            {
                GradeSemanal nova = alteracao(configuracao.Grade);
                return ReferenceEquals(nova, configuracao.Grade) ? configuracao : configuracao.ComGrade(nova);
            });
        }
    }
}
