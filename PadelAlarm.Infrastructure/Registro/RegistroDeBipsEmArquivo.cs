using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Infrastructure.Registro
{
    /// <summary>Um arquivo .txt por dia, para abrir com dois cliques no Bloco de Notas.</summary>
    public sealed class RegistroDeBipsEmArquivo : IRegistroDeBips
    {
        private const string FimDeLinha = "\r\n";

        // Com BOM: sem ele o Bloco de Notas do Windows 7 pode errar os acentos das mensagens de erro do Windows.
        private static readonly Encoding Codificacao = new UTF8Encoding(true);

        private readonly CaminhosDoApp _caminhos;
        private readonly IRelogio _relogio;
        private readonly object _trava = new object();

        public RegistroDeBipsEmArquivo(CaminhosDoApp caminhos, IRelogio relogio)
        {
            _caminhos = caminhos;
            _relogio = relogio;
        }

        public void RegistrarBipTocado(Bip bip, DateTime tocadoEm)
        {
            Gravar(tocadoEm, "TOCOU", DescricaoDeBip.Descrever(bip) + " (" + bip.Som + ")");
        }

        public void RegistrarBipDescartado(Bip bip, string motivo)
        {
            string previsto = bip.Momento.ToString("dd/MM HH:mm", CultureInfo.InvariantCulture);
            Gravar(
                _relogio.Agora,
                "NAO TOCOU",
                DescricaoDeBip.Descrever(bip) + ", previsto para " + previsto + ": " + motivo);
        }

        public void RegistrarFalha(string mensagem)
        {
            Gravar(_relogio.Agora, "FALHA", mensagem);
        }

        public IReadOnlyList<string> LerDia(DateTime data)
        {
            lock (_trava)
            {
                try
                {
                    string arquivo = ObterArquivo(data);
                    return File.Exists(arquivo) ? File.ReadAllLines(arquivo, Codificacao) : Array.Empty<string>();
                }
                catch (Exception)
                {
                    return Array.Empty<string>();
                }
            }
        }

        private void Gravar(DateTime momento, string situacao, string texto)
        {
            lock (_trava)
            {
                try
                {
                    string hora = momento.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
                    string linha = hora + "  " + situacao.PadRight(9) + "  " + JuntarLinhas(texto);
                    Directory.CreateDirectory(_caminhos.PastaLogs);
                    File.AppendAllText(ObterArquivo(momento), linha + FimDeLinha, Codificacao);
                }
                catch (Exception)
                {
                    // O contrato proibe lancar: disco cheio ou arquivo preso nao pode impedir o proximo bip.
                }
            }
        }

        private static string JuntarLinhas(string texto)
        {
            return (texto ?? string.Empty).Replace("\r", string.Empty).Replace('\n', ' ');
        }

        private string ObterArquivo(DateTime data)
        {
            string dia = data.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return Path.Combine(_caminhos.PastaLogs, "bips-" + dia + ".txt");
        }
    }
}
