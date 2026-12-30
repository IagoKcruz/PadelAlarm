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

        public ConflitoDeHorario ObterConflito(TimeSpan inicio, TimeSpan fim, int? horarioIdIgnorado = null)
        {
            GradeSemanal grade = _configuracaoService.Atual.Grade;
            if (horarioIdIgnorado.HasValue)
            {
                Horario alterado = grade.ObterHorario(horarioIdIgnorado.Value).ComPeriodo(inicio, fim);
                return SobreposicaoDaGrade.Procurar(
                    TrocarHorario(grade, alterado), grade.Celulas, grade.Excecoes, alterado.Id);
            }

            Horario novo = new Horario(ObterProximoId(grade), inicio, fim);
            return SobreposicaoDaGrade.Procurar(
                IncluirHorario(grade, novo), grade.Celulas, grade.Excecoes, novo.Id);
        }

        public ConflitoDeHorario ObterConflitoNoDia(int horarioId, DiaDaSemana dia, TimeSpan inicio, TimeSpan fim)
        {
            GradeSemanal grade = _configuracaoService.Atual.Grade;
            return SobreposicaoDaGrade.Procurar(
                grade.Horarios,
                grade.Celulas,
                TrocarExcecao(grade, horarioId, dia, CriarExcecaoComPeriodo(grade, horarioId, dia, inicio, fim)),
                horarioId,
                dia);
        }

        public Horario AdicionarHorario(TimeSpan inicio, TimeSpan fim)
        {
            Horario novo = null;
            AlterarGrade(grade =>
            {
                novo = new Horario(ObterProximoId(grade), inicio, fim);
                List<Horario> horarios = IncluirHorario(grade, novo);
                RecusarConflito(SobreposicaoDaGrade.Procurar(horarios, grade.Celulas, grade.Excecoes, novo.Id));
                return new GradeSemanal(horarios, grade.Celulas, grade.Excecoes);
            });
            return novo;
        }

        public ResultadoDoLote AtualizarHorario(int horarioId, TimeSpan inicio, TimeSpan fim)
        {
            ResultadoDoLote resultado = null;
            AlterarGrade(grade =>
            {
                resultado = RegraDoCadeado.Contar(grade, celula => celula.HorarioId == horarioId);
                Horario atualizado = grade.ObterHorario(horarioId).ComPeriodo(inicio, fim);
                List<Horario> horarios = TrocarHorario(grade, atualizado);
                RecusarConflito(SobreposicaoDaGrade.Procurar(horarios, grade.Celulas, grade.Excecoes, horarioId));
                GradeSemanal nova = new GradeSemanal(horarios, grade.Celulas, grade.Excecoes);
                ValidarMinutosNaDuracao(nova, horarioId);
                return AcompanharPeriodos(grade, nova);
            });
            return resultado;
        }

        public void AlterarHorarioNoDia(int horarioId, DiaDaSemana dia, TimeSpan inicio, TimeSpan fim)
        {
            AlterarGrade(grade =>
            {
                ExigirCelula(grade, horarioId, dia);
                RegraDoCadeado.ExigirAberto(grade, horarioId, dia);
                return SubstituirExcecao(
                    grade, horarioId, dia, CriarExcecaoComPeriodo(grade, horarioId, dia, inicio, fim));
            });
        }

        public void VoltarAoMolde(int horarioId, DiaDaSemana dia)
        {
            AlterarGrade(grade =>
            {
                ExigirCelula(grade, horarioId, dia);
                RegraDoCadeado.ExigirAberto(grade, horarioId, dia);
                return grade.ObterExcecao(horarioId, dia) == null
                    ? grade
                    : SubstituirExcecao(grade, horarioId, dia, null);
            });
        }

        public void RemoverHorario(int horarioId)
        {
            AlterarGrade(grade =>
            {
                RegraDoCadeado.ExigirTodosAbertos(grade, horarioId);
                return new GradeSemanal(
                    grade.Horarios.Where(horario => horario.Id != horarioId),
                    grade.Celulas.Where(celula => celula.HorarioId != horarioId),
                    grade.Excecoes.Where(excecao => excecao.HorarioId != horarioId));
            });
        }

        public AlcanceDaReplicacao PreverReplicacao(IReadOnlyCollection<int> horarioIds)
        {
            AlcanceDaReplicacao alcance;
            ReplicacaoDoMolde.Aplicar(_configuracaoService.Atual.Grade, horarioIds, out alcance);
            return alcance;
        }

        public ResultadoDoLote ReplicarParaSemana(IReadOnlyCollection<int> horarioIds)
        {
            AlcanceDaReplicacao alcance = null;
            AlterarGrade(grade => ReplicacaoDoMolde.Aplicar(grade, horarioIds, out alcance));
            return alcance.Celulas;
        }

        public ResultadoDoLote ConfigurarPreFinal(
            int horarioId,
            bool? preFinalLigado,
            int? minutosPreFinal,
            bool aplicarEmTodos)
        {
            ResultadoDoLote resultado = null;
            AlterarGrade(grade =>
            {
                Horario horario = grade.ObterHorario(horarioId);
                if (aplicarEmTodos)
                {
                    return AplicarNosHorarios(
                        grade, new AlteracaoDeBip(null, preFinalLigado, minutosPreFinal), id => true, out resultado);
                }

                resultado = RegraDoCadeado.Contar(grade, celula => celula.HorarioId == horarioId);
                Horario configurado = horario.ComBips(
                    horario.FinalLigado,
                    preFinalLigado ?? horario.PreFinalLigado,
                    minutosPreFinal ?? horario.MinutosPreFinal);
                GradeSemanal nova = new GradeSemanal(
                    TrocarHorario(grade, configurado), grade.Celulas, grade.Excecoes);
                ValidarMinutosNaDuracao(nova, horarioId);
                return nova;
            });
            return resultado;
        }

        public ResultadoDoLote PreverEscopo(int horarioId, AlteracaoDeBip alteracao)
        {
            return ContarNosHorarios(_configuracaoService.Atual.Grade, CriarEscopo(horarioId, alteracao));
        }

        public ResultadoDoLote AplicarBip(int horarioId, DiaDaSemana dia, AlteracaoDeBip alteracao)
        {
            ResultadoDoLote resultado = null;
            Alterar(configuracao =>
            {
                GradeSemanal grade = configuracao.Grade;
                ExigirCelula(grade, horarioId, dia);
                bool comEscopo = alteracao.AplicarEmTodaAGrade || alteracao.AplicarEmTodosOsDias;
                if (!comEscopo)
                {
                    RegraDoCadeado.ExigirAberto(grade, horarioId, dia);
                }

                if (alteracao.EstaVazia)
                {
                    resultado = new ResultadoDoLote(0, 0);
                    return configuracao;
                }

                if (comEscopo)
                {
                    GradeSemanal nova = AplicarNosHorarios(
                        grade, alteracao, CriarEscopo(horarioId, alteracao), out resultado);
                    return ReferenceEquals(nova, grade) ? configuracao : configuracao.ComGrade(nova);
                }

                resultado = new ResultadoDoLote(1, 0);
                return AplicarNaCelula(configuracao, horarioId, dia, alteracao);
            });
            return resultado;
        }

        public ResultadoDoLote RestaurarPadraoDoHorario(int horarioId)
        {
            ResultadoDoLote resultado = null;
            AlterarGrade(grade =>
            {
                resultado = RegraDoCadeado.Contar(grade, celula => celula.HorarioId == horarioId);
                return new GradeSemanal(
                    TrocarHorario(grade, grade.ObterHorario(horarioId).ComBips(null, null, null)),
                    grade.Celulas,
                    grade.Excecoes);
            });
            return resultado;
        }

        public EstadoDaCelula ObterEstadoDaCelula(int horarioId, DiaDaSemana dia)
        {
            ConfiguracaoDoApp configuracao = _configuracaoService.Atual;
            Horario horario = configuracao.Grade.ObterHorarioDoDia(horarioId, dia);
            CelulaGrade celula = configuracao.Grade.ObterCelula(horarioId, dia);
            if (celula == null)
            {
                return null;
            }

            DateTime agora = _relogio.Agora;
            return new EstadoDaCelula(
                horario,
                CascataDeConfiguracao.Resolver(configuracao.PadraoGlobal, horario, celula, agora),
                celula.CadeadoFechado,
                celula.PossuiAlteracao && !ExpiracaoDeCelula.EstaVencida(celula, agora),
                DiferencaDoMolde.Obter(configuracao, horarioId, dia));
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
            CelulaGrade aberta = null;
            Alterar(
                configuracao =>
                {
                    GradeSemanal grade = configuracao.Grade;
                    ExigirCelula(grade, horarioId, dia);
                    CelulaGrade atual = grade.ObterCelula(horarioId, dia);
                    if (atual.CadeadoFechado == fechado)
                    {
                        return configuracao;
                    }

                    if (fechado)
                    {
                        return configuracao.ComGrade(TrocarCelula(
                            grade, atual, RegraDoCadeado.Fechar(configuracao.PadraoGlobal, grade, atual, _relogio.Agora)));
                    }

                    aberta = atual;
                    return configuracao.ComGrade(AbrirCadeado(grade, atual));
                },
                () => aberta);
        }

        public ResultadoDoLote DesativarDia(DiaDaSemana dia)
        {
            return DesativarCelulas(dia, horario => true);
        }

        public ResultadoDoLote ReativarDia(DiaDaSemana dia)
        {
            return ReativarCelulas(dia, horario => true);
        }

        public ResultadoDoLote DesativarPeriodo(DiaDaSemana dia, PeriodoDoDia periodo)
        {
            RecusarNoite(periodo);
            return DesativarCelulas(dia, horario => horario.PeriodoDoDia == periodo);
        }

        public ResultadoDoLote ReativarPeriodo(DiaDaSemana dia, PeriodoDoDia periodo)
        {
            RecusarNoite(periodo);
            return ReativarCelulas(dia, horario => horario.PeriodoDoDia == periodo);
        }

        public ResultadoDoLote AplicarReset()
        {
            ResultadoDoLote resultado = null;
            AlterarGrade(grade =>
            {
                DateTime agora = _relogio.Agora;
                return RegraDoCadeado.AlterarLivres(
                    grade,
                    celula => celula.CadeadoFechado || ExpiracaoDeCelula.EstaVencida(celula, agora),
                    celula => LimparSeVencida(celula, agora),
                    out resultado);
            });
            return resultado;
        }

        public IReadOnlyList<Bip> ObterBips(DateTime depoisDe, DateTime ate)
        {
            return AgendaDeBips.Calcular(_configuracaoService.Atual, depoisDe, ate);
        }

        private static void RecusarNoite(PeriodoDoDia periodo)
        {
            if (periodo != PeriodoDoDia.Manha && periodo != PeriodoDoDia.Tarde)
            {
                throw new ArgumentOutOfRangeException(nameof(periodo), Mensagens.PeriodoNaoDesativavel);
            }
        }

        private static int ObterProximoId(GradeSemanal grade)
        {
            return grade.Horarios.Select(horario => horario.Id).DefaultIfEmpty(0).Max() + 1;
        }

        private static List<Horario> IncluirHorario(GradeSemanal grade, Horario novo)
        {
            return grade.Horarios.Concat(new[] { novo }).ToList();
        }

        private static List<Horario> TrocarHorario(GradeSemanal grade, Horario alterado)
        {
            return grade.Horarios.Select(horario => horario.Id == alterado.Id ? alterado : horario).ToList();
        }

        /// <param name="nova">Null remove a excecao.</param>
        private static List<ExcecaoDeHorario> TrocarExcecao(
            GradeSemanal grade,
            int horarioId,
            DiaDaSemana dia,
            ExcecaoDeHorario nova)
        {
            List<ExcecaoDeHorario> excecoes = grade.Excecoes
                .Where(excecao => excecao.HorarioId != horarioId || excecao.Dia != dia)
                .ToList();
            if (nova != null)
            {
                excecoes.Add(nova);
            }

            return excecoes;
        }

        /// <summary>Devolve null quando o resultado e igual ao molde: nao sobra nada proprio para guardar.</summary>
        private static ExcecaoDeHorario CriarExcecaoComPeriodo(
            GradeSemanal grade,
            int horarioId,
            DiaDaSemana dia,
            TimeSpan inicio,
            TimeSpan fim)
        {
            Horario molde = grade.ObterHorario(horarioId);
            int? minutos = grade.ObterExcecao(horarioId, dia)?.MinutosPreFinal;
            if (inicio != molde.Inicio || fim != molde.Fim)
            {
                return new ExcecaoDeHorario(horarioId, dia, inicio, fim, minutos);
            }

            return minutos.HasValue ? new ExcecaoDeHorario(horarioId, dia, null, null, minutos) : null;
        }

        private GradeSemanal SubstituirExcecao(
            GradeSemanal grade,
            int horarioId,
            DiaDaSemana dia,
            ExcecaoDeHorario nova)
        {
            List<ExcecaoDeHorario> excecoes = TrocarExcecao(grade, horarioId, dia, nova);
            RecusarConflito(SobreposicaoDaGrade.Procurar(grade.Horarios, grade.Celulas, excecoes, horarioId, dia));
            GradeSemanal alterada = new GradeSemanal(grade.Horarios, grade.Celulas, excecoes);
            ValidarMinutosNaDuracao(alterada.ObterHorarioDoDia(horarioId, dia), dia);
            return AcompanharPeriodos(grade, alterada);
        }

        private static void RecusarConflito(ConflitoDeHorario conflito)
        {
            if (conflito != null)
            {
                throw new HorarioSobrepostoException(conflito);
            }
        }

        private static void ExigirCelula(GradeSemanal grade, int horarioId, DiaDaSemana dia)
        {
            Horario horario = grade.ObterHorario(horarioId);
            if (grade.ObterCelula(horarioId, dia) == null)
            {
                throw new InvalidOperationException(Modelo.Preencher(Mensagens.HorarioNaoReplicado, horario));
            }
        }

        /// <summary>
        /// Confere o molde e cada dia, porque um dia pode ter periodo mais curto ou minutos proprios. As travadas ficam de
        /// fora: a alteracao nao chega nelas.
        /// </summary>
        private static void ValidarMinutosNaDuracao(GradeSemanal grade, int horarioId)
        {
            ValidarMinutosNaDuracao(grade.ObterHorario(horarioId), null);
            IEnumerable<DiaDaSemana> diasProprios = grade.Excecoes
                .Where(excecao => excecao.HorarioId == horarioId)
                .Select(excecao => excecao.Dia);
            foreach (DiaDaSemana dia in diasProprios.Where(dia => !grade.ObterCelula(horarioId, dia).CadeadoFechado))
            {
                ValidarMinutosNaDuracao(grade.ObterHorarioDoDia(horarioId, dia), dia);
            }
        }

        private static void ValidarMinutosNaDuracao(Horario horario, DiaDaSemana? dia)
        {
            if (horario.MinutosPreFinal >= horario.Duracao.TotalMinutes)
            {
                throw new MinutosNaoCabemException(horario, dia);
            }
        }

        /// <summary>
        /// Grava no horario, que e permanente, e tira do caminho o que as celulas dele tinham de proprio nos mesmos
        /// campos. As travadas ficam como estao, e com todas elas travadas nem o horario muda. O periodo proprio de cada
        /// dia nao muda.
        /// </summary>
        private static GradeSemanal AplicarNosHorarios(
            GradeSemanal grade,
            AlteracaoDeBip alteracao,
            Func<int, bool> pertenceAoEscopo,
            out ResultadoDoLote resultado)
        {
            resultado = ContarNosHorarios(grade, pertenceAoEscopo);
            if (resultado.TudoTravado)
            {
                return grade;
            }

            IEnumerable<Horario> horarios = grade.Horarios.Select(horario => pertenceAoEscopo(horario.Id)
                ? horario.ComBips(
                    alteracao.FinalLigado ?? horario.FinalLigado,
                    alteracao.PreFinalLigado ?? horario.PreFinalLigado,
                    alteracao.MinutosPreFinal ?? horario.MinutosPreFinal)
                : horario);
            IEnumerable<CelulaGrade> celulas = RegraDoCadeado.AlterarLivres(
                grade,
                celula => pertenceAoEscopo(celula.HorarioId),
                celula => new CelulaGrade(
                    celula.HorarioId,
                    celula.Dia,
                    alteracao.PreFinalLigado.HasValue ? null : celula.PreFinalLigado,
                    alteracao.FinalLigado.HasValue ? null : celula.FinalLigado,
                    false,
                    celula.ExpiraEm),
                out _).Celulas;
            IEnumerable<ExcecaoDeHorario> excecoes = grade.Excecoes
                .Select(excecao => alteracao.MinutosPreFinal.HasValue
                    && pertenceAoEscopo(excecao.HorarioId)
                    && !grade.ObterCelula(excecao.HorarioId, excecao.Dia).CadeadoFechado
                    ? RemoverMinutos(excecao)
                    : excecao)
                .Where(excecao => excecao != null);

            GradeSemanal nova = new GradeSemanal(horarios, celulas, excecoes);
            foreach (Horario horario in nova.Horarios.Where(horario => pertenceAoEscopo(horario.Id)))
            {
                ValidarMinutosNaDuracao(nova, horario.Id);
            }

            return nova;
        }

        private static Func<int, bool> CriarEscopo(int horarioId, AlteracaoDeBip alteracao)
        {
            return id => alteracao.AplicarEmTodaAGrade || (alteracao.AplicarEmTodosOsDias && id == horarioId);
        }

        /// <summary>Dia ainda sem celula conta como alcancado: ele vai seguir o horario, que muda.</summary>
        private static ResultadoDoLote ContarNosHorarios(GradeSemanal grade, Func<int, bool> pertenceAoEscopo)
        {
            int travadas = RegraDoCadeado.Contar(grade, celula => pertenceAoEscopo(celula.HorarioId)).Travadas;
            int dias = grade.Horarios.Count(horario => pertenceAoEscopo(horario.Id)) * Calendario.DiasDaSemana.Count;
            return new ResultadoDoLote(dias - travadas, travadas);
        }

        private static GradeSemanal AbrirCadeado(GradeSemanal grade, CelulaGrade travada)
        {
            CelulaGrade aberta = new CelulaGrade(travada.HorarioId, travada.Dia);
            List<CelulaGrade> celulas = grade.Celulas
                .Select(celula => ReferenceEquals(celula, travada) ? aberta : celula)
                .ToList();

            // O periodo do dia volta a ser o do molde ou o proprio, e outro horario pode ter ocupado esse lugar.
            RecusarConflito(SobreposicaoDaGrade.Procurar(
                grade.Horarios, celulas, grade.Excecoes, travada.HorarioId, travada.Dia));
            return grade.ComCelulas(celulas);
        }

        private static GradeSemanal TrocarCelula(GradeSemanal grade, CelulaGrade atual, CelulaGrade nova)
        {
            return SubstituirCelulas(grade, celula => ReferenceEquals(celula, atual) ? nova : celula);
        }

        private static ExcecaoDeHorario RemoverMinutos(ExcecaoDeHorario excecao)
        {
            return excecao.PossuiPeriodo
                ? new ExcecaoDeHorario(excecao.HorarioId, excecao.Dia, excecao.Inicio, excecao.Fim)
                : null;
        }

        private static GradeSemanal SubstituirCelulas(GradeSemanal grade, Func<CelulaGrade, CelulaGrade> substituicao)
        {
            return grade.ComCelulas(grade.Celulas.Select(substituicao));
        }

        private static ExcecaoDeHorario CriarExcecaoComMinutos(
            ExcecaoDeHorario atual,
            int horarioId,
            DiaDaSemana dia,
            int? minutos)
        {
            return minutos.HasValue || (atual != null && atual.PossuiPeriodo)
                ? new ExcecaoDeHorario(horarioId, dia, atual?.Inicio, atual?.Fim, minutos)
                : null;
        }

        private static CelulaGrade LimparSeVencida(CelulaGrade celula, DateTime agora)
        {
            return ExpiracaoDeCelula.EstaVencida(celula, agora)
                ? new CelulaGrade(celula.HorarioId, celula.Dia)
                : celula;
        }

        private GradeSemanal AcompanharPeriodos(GradeSemanal anterior, GradeSemanal nova)
        {
            DateTime agora = _relogio.Agora;
            return SubstituirCelulas(nova, celula => ExpiracaoDeCelula.AcompanharPeriodo(
                celula,
                anterior.ObterHorarioDoDia(celula.HorarioId, celula.Dia),
                nova.ObterHorarioDoDia(celula.HorarioId, celula.Dia),
                agora));
        }

        private ConfiguracaoDoApp AplicarNaCelula(
            ConfiguracaoDoApp configuracao,
            int horarioId,
            DiaDaSemana dia,
            AlteracaoDeBip alteracao)
        {
            GradeSemanal grade = configuracao.Grade;
            DateTime agora = _relogio.Agora;
            Horario horario = grade.ObterHorarioDoDia(horarioId, dia);
            CelulaGrade atual = grade.ObterCelula(horarioId, dia);
            CelulaGrade vigente = LimparSeVencida(atual, agora);
            ConfiguracaoBip efetiva = CascataDeConfiguracao.Resolver(
                configuracao.PadraoGlobal, horario, vigente, agora);

            // O dialogo pode mandar todos os campos: o que nao mudou nao vira valor proprio da celula.
            bool mudaPreFinal = (alteracao.PreFinalLigado ?? efetiva.PreFinalLigado) != efetiva.PreFinalLigado;
            bool mudaFinal = (alteracao.FinalLigado ?? efetiva.FinalLigado) != efetiva.FinalLigado;
            bool mudaMinutos = (alteracao.MinutosPreFinal ?? efetiva.MinutosPreFinal) != efetiva.MinutosPreFinal;

            if (mudaPreFinal || mudaFinal)
            {
                CelulaGrade nova = CriarCelulaAlterada(
                    configuracao,
                    horario,
                    vigente,
                    mudaPreFinal ? alteracao.PreFinalLigado : vigente.PreFinalLigado,
                    mudaFinal ? alteracao.FinalLigado : vigente.FinalLigado);
                grade = TrocarCelula(grade, atual, nova);
            }

            if (mudaMinutos)
            {
                ConfiguracaoBip doMolde = CascataDeConfiguracao.Resolver(
                    configuracao.PadraoGlobal, grade.ObterHorario(horarioId), null, agora);
                grade = SubstituirExcecao(grade, horarioId, dia, CriarExcecaoComMinutos(
                    grade.ObterExcecao(horarioId, dia),
                    horarioId,
                    dia,
                    alteracao.MinutosPreFinal == doMolde.MinutosPreFinal ? null : alteracao.MinutosPreFinal));
            }

            return ReferenceEquals(grade, configuracao.Grade) ? configuracao : configuracao.ComGrade(grade);
        }

        private CelulaGrade CriarCelulaAlterada(
            ConfiguracaoDoApp configuracao,
            Horario horario,
            CelulaGrade celula,
            bool? preFinalLigado,
            bool? finalLigado)
        {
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
            Alterar(configuracao =>
            {
                ExigirCelula(configuracao.Grade, horarioId, dia);
                RegraDoCadeado.ExigirAberto(configuracao.Grade, horarioId, dia);
                Horario horario = configuracao.Grade.ObterHorarioDoDia(horarioId, dia);
                CelulaGrade atual = configuracao.Grade.ObterCelula(horarioId, dia);

                CelulaGrade nova = alteracao(configuracao, horario, LimparSeVencida(atual, _relogio.Agora));
                return ReferenceEquals(atual, nova)
                    ? configuracao
                    : configuracao.ComGrade(TrocarCelula(configuracao.Grade, atual, nova));
            });
        }

        private ResultadoDoLote DesativarCelulas(DiaDaSemana dia, Func<Horario, bool> pertence)
        {
            return AlterarDia(dia, pertence, (horario, agora) => new CelulaGrade(
                horario.Id,
                dia,
                false,
                false,
                false,
                ExpiracaoDeCelula.Calcular(horario, dia, agora)));
        }

        private ResultadoDoLote ReativarCelulas(DiaDaSemana dia, Func<Horario, bool> pertence)
        {
            return AlterarDia(dia, pertence, (horario, agora) => new CelulaGrade(horario.Id, dia));
        }

        private ResultadoDoLote AlterarDia(
            DiaDaSemana dia,
            Func<Horario, bool> pertence,
            Func<Horario, DateTime, CelulaGrade> criarCelula)
        {
            ResultadoDoLote resultado = null;
            AlterarGrade(grade =>
            {
                DateTime agora = _relogio.Agora;
                return RegraDoCadeado.AlterarLivres(
                    grade,
                    celula => celula.Dia == dia && pertence(grade.ObterHorarioDoDia(celula.HorarioId, dia)),
                    celula => criarCelula(grade.ObterHorarioDoDia(celula.HorarioId, dia), agora),
                    out resultado);
            });
            return resultado;
        }

        private void AlterarGrade(Func<GradeSemanal, GradeSemanal> alteracao)
        {
            Alterar(configuracao =>
            {
                GradeSemanal nova = alteracao(configuracao.Grade);
                return ReferenceEquals(nova, configuracao.Grade) ? configuracao : configuracao.ComGrade(nova);
            });
        }

        /// <summary>Unica saida desta classe para a gravacao: nada passa sem a conferencia dos cadeados.</summary>
        /// <param name="obterAberta">A celula cujo cadeado a propria alteracao abre.</param>
        private void Alterar(
            Func<ConfiguracaoDoApp, ConfiguracaoDoApp> alteracao,
            Func<CelulaGrade> obterAberta = null)
        {
            _configuracaoService.Alterar(anterior =>
            {
                ConfiguracaoDoApp nova = alteracao(anterior);
                RegraDoCadeado.Conferir(anterior.Grade, nova.Grade, obterAberta?.Invoke());
                return nova;
            });
        }
    }
}
