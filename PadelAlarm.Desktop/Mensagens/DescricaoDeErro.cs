using System;
using System.Collections.Generic;
using System.IO;
using PadelAlarm.Core.Application;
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

            CelulaTravadaException travada = falha as CelulaTravadaException;
            if (travada != null)
            {
                return DescreverTravada(travada.Horario, travada.Dias);
            }

            MinutosNaoCabemException minutos = falha as MinutosNaoCabemException;
            if (minutos != null)
            {
                return Modelo.Preencher(
                    Textos.ErroMinutosNaoCabem, DescreverHorario(minutos.Horario, minutos.Dia));
            }

            FileNotFoundException ausente = falha as FileNotFoundException;
            if (ausente != null)
            {
                return Modelo.Preencher(
                    Textos.ErroArquivoForaDaPasta,
                    Path.GetFileName(ausente.FileName),
                    Path.GetDirectoryName(ausente.FileName));
            }

            if (falha is IOException || falha is UnauthorizedAccessException)
            {
                return Textos.ErroArquivoInacessivel + Environment.NewLine + Environment.NewLine + falha.Message;
            }

            return falha is ArgumentException ? ObterPrimeiraLinha(falha.Message) : falha.Message;
        }

        public static string DescreverConflito(ConflitoDeHorario conflito)
        {
            return Modelo.Preencher(
                Textos.ErroHorarioSobreposto,
                DescreverHorario(conflito.Horario, conflito.Dia),
                DescreverHorario(conflito.Conflito, conflito.DiaDoConflito));
        }

        public static string DescreverTravada(Horario horario, IReadOnlyList<DiaDaSemana> dias)
        {
            return Modelo.Preencher(Textos.ErroCelulaTravada, horario, NomesDeDias.ListarComPreposicao(dias));
        }

        private static string DescreverHorario(Horario horario, DiaDaSemana? dia)
        {
            return dia.HasValue
                ? Modelo.Preencher(Textos.HorarioDeUmDia, horario, NomesDeDias.Obter(dia.Value).ToLowerInvariant())
                : horario.ToString();
        }

        private static string ObterPrimeiraLinha(string mensagem)
        {
            // O .NET Framework acrescenta "Nome do parametro: ..." em outra linha.
            return mensagem.Split('\r', '\n')[0];
        }
    }
}
