using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace PadelAlarm.Core.Application
{
    /// <summary>
    /// Unico lugar que conhece a disposicao dos arquivos. Eles ficam na pasta do executavel, seja ela qual for, ou na
    /// PastaAlternativa quando a do executavel nao aceita gravacao.
    /// </summary>
    public sealed class CaminhosDoApp
    {
        private static readonly Regex NomeDeBackup =
            new Regex(@"^config\.v[1-9][0-9]*\.bak\.json$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

        public CaminhosDoApp(string pastaBase, IReadOnlyList<string> avisos = null)
        {
            PastaBase = pastaBase;
            Avisos = avisos ?? Array.Empty<string>();
        }

        /// <summary>Normalmente C:\ProgramData\PadelAlarm.</summary>
        public static string PastaAlternativa
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "PadelAlarm");
            }
        }

        public string PastaBase { get; }

        /// <summary>O que dizer na tela sobre esta pasta; vazio se nao ha problema com ela.</summary>
        public IReadOnlyList<string> Avisos { get; }

        public string ArquivoDeConfiguracao
        {
            get { return Path.Combine(PastaBase, "config.json"); }
        }

        public string PastaSons
        {
            get { return Path.Combine(PastaBase, "sons"); }
        }

        /// <summary>Hash de todo som de fabrica ja liberado, gerado junto com o pacote.</summary>
        public string ListaDeSonsDeFabrica
        {
            get { return Path.Combine(PastaSons, "fabrica.txt"); }
        }

        public string PastaLogs
        {
            get { return Path.Combine(PastaBase, "logs"); }
        }

        public string MarcadorDeVerificacao
        {
            get { return Path.Combine(PastaLogs, "ultima-verificacao.txt"); }
        }

        public string ObterArquivoDeLog(DateTime data)
        {
            return Path.Combine(
                PastaLogs, "bips-" + data.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".txt");
        }

        /// <summary>O programa ja rodou com esta pasta: cada abertura grava uma linha no registro do dia.</summary>
        public bool TemRegistroDeBips()
        {
            return Directory.Exists(PastaLogs) && Directory.EnumerateFiles(PastaLogs, "bips-*.txt").Any();
        }

        /// <summary>Copia do config.json feita antes de migrar a partir desta versao do formato.</summary>
        public string ObterBackupDaVersao(int versao)
        {
            return Path.Combine(
                PastaBase, "config.v" + versao.ToString(CultureInfo.InvariantCulture) + ".bak.json");
        }

        /// <summary>
        /// Toda copia anterior do config.json, da mais nova para a mais velha: os backups de versao, os .bak de arquivo com
        /// defeito e as que o atualizar.cmd guarda.
        /// </summary>
        public IReadOnlyList<string> ListarCopiasDaConfiguracao()
        {
            if (!Directory.Exists(PastaBase))
            {
                return Array.Empty<string>();
            }

            return Directory.GetFiles(PastaBase, "config*.bak*")
                .Concat(Directory.GetFiles(PastaBase, "config.antes-de-atualizar-*.json"))
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .ToList();
        }

        public IReadOnlyList<string> ListarBackupsDeVersao()
        {
            return Directory.GetFiles(PastaBase, "config.v*.bak.json")
                .Where(arquivo => NomeDeBackup.IsMatch(Path.GetFileName(arquivo)))
                .ToList();
        }
    }
}
