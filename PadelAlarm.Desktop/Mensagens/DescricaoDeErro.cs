using System;
using System.IO;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Grade;

namespace PadelAlarm.Desktop.Mensagens
{
    /// <summary>Traduz as excecoes dos services para o texto que o usuario le.</summary>
    internal static class DescricaoDeErro
    {
        public static string Descrever(Exception falha)
        {
            HorarioSobrepostoException sobreposicao = falha as HorarioSobrepostoException;
            if (sobreposicao != null)
            {
                return DescreverConflito(sobreposicao.Detalhe);
            }

            MinutosNaoCabemException minutos = falha as MinutosNaoCabemException;
            if (minutos != null)
            {
                return "Os minutos do pré-final devem ser menores que a duração do horário " + minutos.Horario
                    + DescreverDia(minutos.Dia) + ".";
            }

            FileNotFoundException ausente = falha as FileNotFoundException;
            if (ausente != null)
            {
                return "O arquivo \"" + Path.GetFileName(ausente.FileName) + "\" não está na pasta de sons ("
                    + Path.GetDirectoryName(ausente.FileName) + "). Copie o arquivo para lá ou escolha outro som.";
            }

            if (falha is IOException || falha is UnauthorizedAccessException)
            {
                return "Não foi possível acessar o arquivo. Se ele estiver aberto em outro programa, feche e tente de novo."
                    + Environment.NewLine + Environment.NewLine + falha.Message;
            }

            return falha is ArgumentException ? ObterPrimeiraLinha(falha.Message) : falha.Message;
        }

        public static string DescreverConflito(ConflitoDeHorario conflito)
        {
            return "O horário " + conflito.Horario + DescreverDia(conflito.Dia)
                + " bate com o horário " + conflito.Conflito + DescreverDia(conflito.DiaDoConflito)
                + ", que já está cadastrado. Os horários não podem se sobrepor.";
        }

        private static string DescreverDia(DiaDaSemana? dia)
        {
            return dia.HasValue ? " de " + NomesDeDias.Obter(dia.Value).ToLowerInvariant() : string.Empty;
        }

        private static string ObterPrimeiraLinha(string mensagem)
        {
            // O .NET Framework acrescenta "Nome do parametro: ..." em outra linha.
            return mensagem.Split('\r', '\n')[0];
        }
    }
}
