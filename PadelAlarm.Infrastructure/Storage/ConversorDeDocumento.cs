using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PadelAlarm.Core;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Infrastructure.Storage.Documentos;

namespace PadelAlarm.Infrastructure.Storage
{
    /// <summary>Traduz entre o dominio e o formato do arquivo, para um poder mudar sem o outro.</summary>
    internal static class ConversorDeDocumento
    {
        // Hora de parede, sem fuso: com fuso, uma troca de fuso no PC deslocaria a virada do dia.
        private const string FormatoDeData = "yyyy-MM-dd HH:mm:ss";
        private const string FormatoDeHora = @"hh\:mm";
        private const string FormatoDeHoraComSegundos = @"hh\:mm\:ss";

        private static readonly string[] FormatosDeDataAceitos = { FormatoDeData, "yyyy-MM-dd HH:mm" };

        private static readonly string[] FormatosDeHoraAceitos =
        {
            FormatoDeHora,
            @"h\:mm",
            FormatoDeHoraComSegundos
        };

        public static ConfiguracaoDocumento ParaDocumento(ConfiguracaoDoApp configuracao)
        {
            ConfiguracaoBip padrao = configuracao.PadraoGlobal;
            ConfiguracaoDeAudio audio = configuracao.Audio;
            ILookup<int, CelulaGrade> celulas = configuracao.Grade.Celulas.ToLookup(celula => celula.HorarioId);

            return new ConfiguracaoDocumento
            {
                VersaoDoEsquema = ConfiguracaoDocumento.VersaoAtual,
                PadraoGlobal = new PadraoGlobalDocumento
                {
                    PreFinalLigado = padrao.PreFinalLigado,
                    FinalLigado = padrao.FinalLigado,
                    MinutosPreFinal = padrao.MinutosPreFinal,
                    SomPreFinal = padrao.SomPreFinal,
                    SomFinal = padrao.SomFinal
                },
                Audio = new AudioDocumento
                {
                    VolumeMusica = audio.VolumeConhecido ? audio.VolumeMusica : (int?)null,
                    DispositivoMusicaId = audio.DispositivoMusicaId,
                    DispositivoBipId = audio.DispositivoBipId
                },
                Horarios = configuracao.Grade.Horarios
                    .Select(horario => ParaDocumento(horario, celulas[horario.Id], configuracao.Grade))
                    .ToList()
            };
        }

        public static ConfiguracaoDoApp ParaDominio(ConfiguracaoDocumento documento)
        {
            PadraoGlobalDocumento padrao = documento.PadraoGlobal;
            AudioDocumento audio = documento.Audio;
            List<Horario> horarios = documento.Horarios.Select(ParaDominio).ToList();
            List<CelulaGrade> celulas = documento.Horarios
                .SelectMany(horario => horario.Dias.Select(dia => ParaDominio(horario.Id, dia.Key, dia.Value)))
                .ToList();
            List<ExcecaoDeHorario> excecoes = documento.Horarios
                .SelectMany(horario => horario.Dias
                    .Where(dia => dia.Value?.HorarioProprio != null)
                    .Select(dia => ParaDominio(horario.Id, dia.Key, dia.Value.HorarioProprio)))
                .ToList();

            return new ConfiguracaoDoApp(
                new ConfiguracaoBip(
                    padrao.PreFinalLigado,
                    padrao.FinalLigado,
                    padrao.MinutosPreFinal,
                    padrao.SomPreFinal,
                    padrao.SomFinal),
                new GradeSemanal(horarios, celulas, excecoes),
                audio.VolumeMusica.HasValue
                    ? new ConfiguracaoDeAudio(
                        audio.VolumeMusica.Value, audio.DispositivoMusicaId, audio.DispositivoBipId)
                    : ConfiguracaoDeAudio.CriarComVolumeDesconhecido(
                        audio.DispositivoMusicaId, audio.DispositivoBipId));
        }

        private static HorarioDocumento ParaDocumento(
            Horario horario,
            IEnumerable<CelulaGrade> celulas,
            GradeSemanal grade)
        {
            return new HorarioDocumento
            {
                Id = horario.Id,
                Inicio = FormatarHora(horario.Inicio),
                Fim = FormatarHora(horario.Fim),
                PreFinalLigado = horario.PreFinalLigado,
                FinalLigado = horario.FinalLigado,
                MinutosPreFinal = horario.MinutosPreFinal,
                Dias = celulas.ToDictionary(
                    celula => celula.Dia,
                    celula => ParaDocumento(celula, grade.ObterExcecao(celula.HorarioId, celula.Dia)))
            };
        }

        private static CelulaDocumento ParaDocumento(CelulaGrade celula, ExcecaoDeHorario excecao)
        {
            return new CelulaDocumento
            {
                CadeadoFechado = celula.CadeadoFechado,
                PreFinalLigado = celula.PreFinalLigado,
                FinalLigado = celula.FinalLigado,
                ExpiraEm = celula.ExpiraEm?.ToString(FormatoDeData, CultureInfo.InvariantCulture),
                GuardadoPeloCadeado = celula.Guardado == null ? null : ParaDocumento(celula.Guardado),
                HorarioProprio = excecao == null ? null : ParaDocumento(excecao)
            };
        }

        private static HorarioGuardadoDocumento ParaDocumento(HorarioGuardado guardado)
        {
            return new HorarioGuardadoDocumento
            {
                Inicio = FormatarHora(guardado.Inicio),
                Fim = FormatarHora(guardado.Fim),
                MinutosPreFinal = guardado.MinutosPreFinal
            };
        }

        private static HorarioProprioDocumento ParaDocumento(ExcecaoDeHorario excecao)
        {
            return new HorarioProprioDocumento
            {
                Inicio = excecao.Inicio.HasValue ? FormatarHora(excecao.Inicio.Value) : null,
                Fim = excecao.Fim.HasValue ? FormatarHora(excecao.Fim.Value) : null,
                MinutosPreFinal = excecao.MinutosPreFinal
            };
        }

        private static Horario ParaDominio(HorarioDocumento horario)
        {
            return new Horario(
                horario.Id,
                LerHora(horario.Inicio),
                LerHora(horario.Fim),
                horario.PreFinalLigado,
                horario.MinutosPreFinal,
                horario.FinalLigado);
        }

        private static CelulaGrade ParaDominio(int horarioId, DiaDaSemana dia, CelulaDocumento celula)
        {
            if (celula == null)
            {
                return new CelulaGrade(horarioId, dia);
            }

            return new CelulaGrade(
                horarioId,
                dia,
                celula.PreFinalLigado,
                celula.FinalLigado,
                celula.CadeadoFechado,
                LerData(celula.ExpiraEm),
                celula.GuardadoPeloCadeado == null ? null : ParaDominio(celula.GuardadoPeloCadeado));
        }

        private static HorarioGuardado ParaDominio(HorarioGuardadoDocumento guardado)
        {
            return new HorarioGuardado(LerHora(guardado.Inicio), LerHora(guardado.Fim), guardado.MinutosPreFinal);
        }

        private static ExcecaoDeHorario ParaDominio(int horarioId, DiaDaSemana dia, HorarioProprioDocumento proprio)
        {
            return new ExcecaoDeHorario(
                horarioId,
                dia,
                proprio.Inicio == null ? (TimeSpan?)null : LerHora(proprio.Inicio),
                proprio.Fim == null ? (TimeSpan?)null : LerHora(proprio.Fim),
                proprio.MinutosPreFinal);
        }

        private static string FormatarHora(TimeSpan hora)
        {
            string formato = hora.Seconds == 0 ? FormatoDeHora : FormatoDeHoraComSegundos;
            return hora.ToString(formato, CultureInfo.InvariantCulture);
        }

        private static TimeSpan LerHora(string texto)
        {
            TimeSpan hora;
            if (!TimeSpan.TryParseExact(texto, FormatosDeHoraAceitos, CultureInfo.InvariantCulture, out hora))
            {
                throw new FormatException(Modelo.Preencher(Mensagens.HoraInvalidaNoArquivo, texto));
            }

            return hora;
        }

        private static DateTime? LerData(string texto)
        {
            if (texto == null)
            {
                return null;
            }

            DateTime data;
            if (!DateTime.TryParseExact(
                texto,
                FormatosDeDataAceitos,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out data))
            {
                throw new FormatException(Modelo.Preencher(Mensagens.DataInvalidaNoArquivo, texto));
            }

            return data;
        }
    }
}
