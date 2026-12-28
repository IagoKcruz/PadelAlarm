using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Grade;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Conta, antes de salvar, o que o dialogo do bip vai aplicar e onde.</summary>
    internal static class DescricaoDaAlteracaoDeBip
    {
        public static string DescreverMudancas(AlteracaoDeBip alteracao)
        {
            List<string> mudancas = new List<string>();
            if (alteracao.FinalLigado.HasValue)
            {
                mudancas.Add("bip final " + DescreverLigado(alteracao.FinalLigado.Value));
            }

            if (alteracao.PreFinalLigado.HasValue)
            {
                mudancas.Add("bip pré-final " + DescreverLigado(alteracao.PreFinalLigado.Value));
            }

            if (alteracao.MinutosPreFinal.HasValue)
            {
                mudancas.Add("pré-final " + alteracao.MinutosPreFinal
                    + (alteracao.MinutosPreFinal == 1 ? " minuto" : " minutos") + " antes do fim");
            }

            if (mudancas.Count == 0)
            {
                return "Nada foi mudado ainda.";
            }

            string lista = mudancas.Count == 1
                ? mudancas[0]
                : string.Join(", ", mudancas.Take(mudancas.Count - 1)) + " e " + mudancas.Last();
            return "Vai aplicar: " + lista + "." + (mudancas.Count == 3
                ? string.Empty
                : " O resto fica como está em cada célula.");
        }

        public static string DescreverOnde(AlteracaoDeBip alteracao, Horario molde, EstadoDaCelula celula, DiaDaSemana dia)
        {
            if (alteracao.AplicarEmTodaAGrade)
            {
                return "Onde: em TODOS os horários, de segunda a domingo, inclusive nas células com cadeado fechado.";
            }

            if (alteracao.AplicarEmTodosOsDias)
            {
                return "Onde: no horário " + molde + ", de segunda a domingo, inclusive nas células com cadeado fechado.";
            }

            return "Onde: só " + NomesDeDias.ObterComPreposicao(dia) + ", " + celula.Horario + "."
                + DescreverDuracao(alteracao, celula);
        }

        private static string DescreverLigado(bool ligado)
        {
            return ligado ? "ligado" : "desligado";
        }

        private static string DescreverDuracao(AlteracaoDeBip alteracao, EstadoDaCelula celula)
        {
            string duracao = string.Empty;
            if (alteracao.FinalLigado.HasValue || alteracao.PreFinalLigado.HasValue)
            {
                duracao += celula.CadeadoFechado
                    ? " Os bips ficam assim até você abrir o cadeado."
                    : " Os bips voltam ao normal quando o dia acabar (cadeado aberto).";
            }

            if (alteracao.MinutosPreFinal.HasValue)
            {
                duracao += " Os minutos valem toda semana, até \"Voltar ao molde\".";
            }

            return duracao;
        }
    }
}
