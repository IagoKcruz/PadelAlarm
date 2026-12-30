using System;
using System.IO;
using PadelAlarm.Core;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Infrastructure.Atualizacao
{
    /// <summary>
    /// Se a pasta do programa mudou de lugar, o Windows passaria a nao abrir nada. So corrige quando o programa apontado
    /// com certeza nao existe mais: senao, qualquer copia aberta por engano tomaria o lugar da certa.
    /// </summary>
    public sealed class CorretorDoInicioAutomatico
    {
        /// <summary>O mesmo nome que o "Iniciar com o Windows.cmd" grava.</summary>
        public const string NomeDoExecutavel = "PadelAlarm.Desktop.exe";

        private readonly IChaveDeInicio _chave;
        private readonly IRegistroDeBips _registro;
        private readonly IDiscos _discos;
        private readonly string _executavelAtual;

        public CorretorDoInicioAutomatico(IChaveDeInicio chave, IRegistroDeBips registro, string pastaDoExecutavel)
            : this(chave, registro, pastaDoExecutavel, new DiscosDoWindows())
        {
        }

        internal CorretorDoInicioAutomatico(
            IChaveDeInicio chave,
            IRegistroDeBips registro,
            string pastaDoExecutavel,
            IDiscos discos)
        {
            _discos = discos;
            _chave = chave;
            _registro = registro;
            _executavelAtual = Path.Combine(pastaDoExecutavel, NomeDoExecutavel);
        }

        /// <summary>Nunca lanca. So pode ser chamado pela copia que assumiu a instancia unica.</summary>
        public void Conferir()
        {
            try
            {
                string valor = _chave.Ler();
                if (valor != null)
                {
                    ConferirValor(valor);
                }
            }
            catch (Exception falha)
            {
                _registro.RegistrarFalha(Modelo.Preencher(Mensagens.InicioAutomaticoNaoConferido, falha.Message));
            }
        }

        private void ConferirValor(string valor)
        {
            string apontado = ExtrairExecutavel(valor);
            if (apontado == null)
            {
                _registro.RegistrarAviso(Modelo.Preencher(Mensagens.InicioAutomaticoNaoReconhecido, valor));
                return;
            }

            if (string.Equals(apontado, _executavelAtual, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (Existe(apontado))
            {
                _registro.RegistrarAviso(Modelo.Preencher(Mensagens.InicioAutomaticoDeOutraCopia, apontado));
                return;
            }

            if (!_discos.EhFixoEPronto(apontado))
            {
                _registro.RegistrarAviso(Modelo.Preencher(Mensagens.InicioAutomaticoForaDoAr, apontado));
                return;
            }

            _chave.Gravar("\"" + _executavelAtual + "\"");
            _registro.RegistrarAviso(
                Modelo.Preencher(Mensagens.InicioAutomaticoCorrigido, apontado, _executavelAtual));
        }

        /// <summary>Nulo se o valor nao tem exatamente o formato gravado pelo .cmd: caminho completo entre aspas.</summary>
        private static string ExtrairExecutavel(string valor)
        {
            if (valor.Length < 2 || valor[0] != '"' || valor.IndexOf('"', 1) != valor.Length - 1)
            {
                return null;
            }

            string caminho = valor.Substring(1, valor.Length - 2);
            bool completo = caminho.IndexOf(@":\", StringComparison.Ordinal) == 1
                || caminho.StartsWith(@"\\", StringComparison.Ordinal);
            return completo && caminho.EndsWith(@"\" + NomeDoExecutavel, StringComparison.OrdinalIgnoreCase)
                ? caminho
                : null;
        }

        /// <summary>
        /// File.Exists devolve falso tambem para pasta sem permissao e rede fora do ar. Nesses casos aqui a excecao sobe,
        /// e nada e corrigido.
        /// </summary>
        private static bool Existe(string arquivo)
        {
            try
            {
                _ = File.GetAttributes(arquivo);
                return true;
            }
            catch (FileNotFoundException)
            {
                return false;
            }
            catch (DirectoryNotFoundException)
            {
                return false;
            }
        }
    }
}
