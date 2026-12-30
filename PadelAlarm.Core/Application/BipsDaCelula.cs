using System;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Core.Application
{
    /// <summary>Os bips de um horario em um dia so: alteracao temporaria, que acaba com o dia da celula.</summary>
    internal static class BipsDaCelula
    {
        public static ConfiguracaoDoApp Definir(
            ConfiguracaoDoApp configuracao,
            int horarioId,
            DiaDaSemana dia,
            TipoBip tipo,
            bool ligado,
            DateTime agora)
        {
            return Alterar(configuracao, horarioId, dia, agora, (horario, celula) => tipo == TipoBip.PreFinal
                ? CriarCelulaAlterada(configuracao, horario, celula, ligado, celula.FinalLigado, agora)
                : CriarCelulaAlterada(configuracao, horario, celula, celula.PreFinalLigado, ligado, agora));
        }

        public static ConfiguracaoDoApp DefinirTodos(
            ConfiguracaoDoApp configuracao,
            int horarioId,
            DiaDaSemana dia,
            bool ligado,
            DateTime agora)
        {
            return Alterar(configuracao, horarioId, dia, agora, (horario, celula) =>
                CriarCelulaAlterada(configuracao, horario, celula, ligado, ligado, agora));
        }

        /// <summary>
        /// O que o dialogo do bip mudou, sem escopo: os minutos ficam no dia e valem toda semana. Quem chama ja conferiu
        /// a celula e o cadeado.
        /// </summary>
        public static ConfiguracaoDoApp Aplicar(
            ConfiguracaoDoApp configuracao,
            int horarioId,
            DiaDaSemana dia,
            AlteracaoDeBip alteracao,
            DateTime agora)
        {
            GradeSemanal grade = configuracao.Grade;
            Horario horario = grade.ObterHorarioDoDia(horarioId, dia);
            CelulaGrade atual = grade.ObterCelula(horarioId, dia);
            CelulaGrade vigente = ExpiracaoDeCelula.LimparSeVencida(atual, agora);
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
                    mudaFinal ? alteracao.FinalLigado : vigente.FinalLigado,
                    agora);
                grade = grade.TrocarCelula(atual, nova);
            }

            if (mudaMinutos)
            {
                ConfiguracaoBip doMolde = CascataDeConfiguracao.Resolver(
                    configuracao.PadraoGlobal, grade.ObterHorario(horarioId), null, agora);
                grade = AjusteDoDia.AlterarMinutos(
                    grade,
                    horarioId,
                    dia,
                    alteracao.MinutosPreFinal == doMolde.MinutosPreFinal ? null : alteracao.MinutosPreFinal,
                    agora);
            }

            return ReferenceEquals(grade, configuracao.Grade) ? configuracao : configuracao.ComGrade(grade);
        }

        private static ConfiguracaoDoApp Alterar(
            ConfiguracaoDoApp configuracao,
            int horarioId,
            DiaDaSemana dia,
            DateTime agora,
            Func<Horario, CelulaGrade, CelulaGrade> alteracao)
        {
            GradeSemanal grade = configuracao.Grade;
            ValidacaoDaGrade.ExigirCelula(grade, horarioId, dia);
            RegraDoCadeado.ExigirAberto(grade, horarioId, dia);
            CelulaGrade atual = grade.ObterCelula(horarioId, dia);
            CelulaGrade nova = alteracao(
                grade.ObterHorarioDoDia(horarioId, dia), ExpiracaoDeCelula.LimparSeVencida(atual, agora));
            return configuracao.ComGrade(grade.TrocarCelula(atual, nova));
        }

        private static CelulaGrade CriarCelulaAlterada(
            ConfiguracaoDoApp configuracao,
            Horario horario,
            CelulaGrade celula,
            bool? preFinalLigado,
            bool? finalLigado,
            DateTime agora)
        {
            // Remarcar o que ja e o valor herdado desfaz a alteracao, senao ela esconderia mudancas no horario.
            ConfiguracaoBip herdada = CascataDeConfiguracao.Resolver(configuracao.PadraoGlobal, horario, null, agora);
            return new CelulaGrade(
                celula.HorarioId,
                celula.Dia,
                preFinalLigado == herdada.PreFinalLigado ? null : preFinalLigado,
                finalLigado == herdada.FinalLigado ? null : finalLigado,
                false,
                ExpiracaoDeCelula.Calcular(horario, celula.Dia, agora));
        }
    }
}
