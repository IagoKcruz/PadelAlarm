using System;
using System.IO;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Infrastructure.Storage
{
    /// <summary>
    /// Le e grava o config.json. Nenhum arquivo que nao foi entendido e sobrescrito: ele vira config.json.bak antes.
    /// </summary>
    public sealed class JsonConfiguracaoRepository : IConfiguracaoRepository
    {
        private const string ExtensaoDoInvalido = ".bak";

        private readonly string _caminho;
        private readonly IRegistroDeBips _registro;
        private readonly SerializadorDeConfiguracao _serializador;
        private bool _arquivoPendenteDePreservacao;

        public JsonConfiguracaoRepository(CaminhosDoApp caminhos, IRegistroDeBips registro)
            : this(caminhos, registro, MigradorDeConfiguracao.CriarPadrao())
        {
        }

        internal JsonConfiguracaoRepository(
            CaminhosDoApp caminhos,
            IRegistroDeBips registro,
            MigradorDeConfiguracao migrador)
        {
            _caminho = caminhos.ArquivoDeConfiguracao;
            _registro = registro;
            _serializador = new SerializadorDeConfiguracao(migrador);
        }

        public ConfiguracaoDoApp Carregar()
        {
            _arquivoPendenteDePreservacao = false;
            if (!File.Exists(_caminho))
            {
                return CriarComPadroes();
            }

            byte[] conteudo;
            try
            {
                conteudo = ArquivoAtomico.Ler(_caminho);
            }
            catch (Exception excecao) when (ArquivoAtomico.EhFalhaDeAcesso(excecao))
            {
                // O conteudo pode estar bom: fica no lugar para a proxima abertura e so e movido se houver gravacao.
                _arquivoPendenteDePreservacao = true;
                _registro.RegistrarFalha(
                    "Nao foi possivel ler " + _caminho + " (" + excecao.Message
                    + "). O app esta com a configuracao padrao, sem a grade.");
                return new ConfiguracaoDoApp();
            }

            return Interpretar(conteudo);
        }

        public void Salvar(ConfiguracaoDoApp configuracao)
        {
            if (configuracao == null)
            {
                throw new ArgumentNullException(nameof(configuracao));
            }

            byte[] conteudo = _serializador.Serializar(configuracao);
            if (_arquivoPendenteDePreservacao)
            {
                PreservarArquivo();
            }

            ArquivoAtomico.Gravar(_caminho, conteudo);
        }

        private ConfiguracaoDoApp Interpretar(byte[] conteudo)
        {
            ConfiguracaoDoApp configuracao;
            int? versaoMigrada;
            try
            {
                configuracao = _serializador.Desserializar(conteudo, out versaoMigrada);
            }
            catch (Exception excecao)
            {
                // Captura ampla de proposito: qualquer erro aqui vem do conteudo do arquivo e nao pode derrubar o app.
                return RecomecarLimpo(excecao);
            }

            if (versaoMigrada.HasValue)
            {
                GravarMigrada(configuracao, conteudo, versaoMigrada.Value);
            }

            return configuracao;
        }

        private ConfiguracaoDoApp RecomecarLimpo(Exception motivo)
        {
            _arquivoPendenteDePreservacao = true;
            _registro.RegistrarFalha(
                _caminho + " invalido: " + motivo.Message + " O app comecou com a configuracao padrao, sem a grade.");
            try
            {
                PreservarArquivo();
            }
            catch (Exception excecao) when (ArquivoAtomico.EhFalhaDeAcesso(excecao))
            {
                _registro.RegistrarFalha("Nao foi possivel renomear o arquivo invalido: " + excecao.Message);
                return new ConfiguracaoDoApp();
            }

            return CriarComPadroes();
        }

        private void PreservarArquivo()
        {
            if (File.Exists(_caminho))
            {
                string destino = _caminho + ExtensaoDoInvalido;
                LiberarNome(destino);
                ArquivoAtomico.Mover(_caminho, destino);
                _registro.RegistrarFalha("O arquivo de configuracao anterior foi preservado em " + destino + ".");
            }

            _arquivoPendenteDePreservacao = false;
        }

        /// <summary>O .bak mais antigo pode ser justamente o que tem a grade completa, entao ele nunca e apagado.</summary>
        private static void LiberarNome(string caminho)
        {
            if (!File.Exists(caminho))
            {
                return;
            }

            int numero = 1;
            while (File.Exists(caminho + "." + numero))
            {
                numero++;
            }

            ArquivoAtomico.Mover(caminho, caminho + "." + numero);
        }

        private ConfiguracaoDoApp CriarComPadroes()
        {
            ConfiguracaoDoApp padrao = new ConfiguracaoDoApp();
            try
            {
                Salvar(padrao);
            }
            catch (Exception excecao) when (ArquivoAtomico.EhFalhaDeAcesso(excecao))
            {
                _registro.RegistrarFalha("Nao foi possivel criar " + _caminho + ": " + excecao.Message);
            }

            return padrao;
        }

        private void GravarMigrada(ConfiguracaoDoApp configuracao, byte[] original, int versaoOriginal)
        {
            try
            {
                // Se a copia falhar, a proxima gravacao ainda encontra o original marcado para virar .bak.
                _arquivoPendenteDePreservacao = true;
                CopiarVersaoAnterior(original, _caminho + ".v" + versaoOriginal);
                _arquivoPendenteDePreservacao = false;
                Salvar(configuracao);
            }
            catch (Exception excecao) when (ArquivoAtomico.EhFalhaDeAcesso(excecao))
            {
                _registro.RegistrarFalha("Nao foi possivel gravar a configuracao migrada: " + excecao.Message);
            }
        }

        /// <summary>Permite voltar para o app anterior se a versao nova der problema no clube.</summary>
        private static void CopiarVersaoAnterior(byte[] original, string destino)
        {
            if (File.Exists(destino) && ArquivoAtomico.Ler(destino).SequenceEqual(original))
            {
                return;
            }

            LiberarNome(destino);
            ArquivoAtomico.Gravar(destino, original);
        }
    }
}
