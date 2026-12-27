using System;
using System.IO;
using PadelAlarm.Core.Domain;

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
                return DescreverConflito(sobreposicao.Horario, sobreposicao.Conflito);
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

        public static string DescreverConflito(Horario horario, Horario conflito)
        {
            return "O horário " + horario + " bate com o horário " + conflito
                + ", que já está cadastrado. Os horários não podem se sobrepor.";
        }

        private static string ObterPrimeiraLinha(string mensagem)
        {
            // O .NET Framework acrescenta "Nome do parametro: ..." em outra linha.
            return mensagem.Split('\r', '\n')[0];
        }
    }
}
