using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Infrastructure.Storage
{
    /// <summary>
    /// Le e grava o config.json. Nenhum arquivo que nao foi entendido e sobrescrito: o que tem defeito vira
    /// config.json.bak antes, e o que e de outra versao fica onde esta, sem nenhuma gravacao ate o programa fechar.
    /// </summary>
    public sealed class JsonConfiguracaoRepository : IConfiguracaoRepository
    {
        private const string ExtensaoDoInvalido = ".bak";
        private const int MaximoDeBackups = 3;

        private const string AvisoDeArquivoProtegido = "A grade não foi carregada e nenhum bip toca. {0}";
        private const string RecusaDeGravacao = "A alteração não foi gravada, para não apagar a grade guardada. {0}";
        private const string FalhaDeArquivoProtegido = "{0} Detalhe: {1}";
        private const string AvisoDeMigracao =
            "O formato do config.json passou da versão {0} para a {1}. O arquivo anterior está em {2}.";

        private readonly CaminhosDoApp _caminhos;
        private readonly string _caminho;
        private readonly IRegistroDeBips _registro;
        private readonly SerializadorDeConfiguracao _serializador;
        private bool _arquivoPendenteDePreservacao;
        private ConfiguracaoProtegidaException _protecao;

        public JsonConfiguracaoRepository(CaminhosDoApp caminhos, IRegistroDeBips registro)
            : this(caminhos, registro, MigradorDeConfiguracao.CriarPadrao())
        {
        }

        internal JsonConfiguracaoRepository(
            CaminhosDoApp caminhos,
            IRegistroDeBips registro,
            MigradorDeConfiguracao migrador)
        {
            _caminhos = caminhos;
            _caminho = caminhos.ArquivoDeConfiguracao;
            _registro = registro;
            _serializador = new SerializadorDeConfiguracao(migrador);
        }

        public string AvisoDeLeitura { get; private set; }

        public bool ArquivoProtegido
        {
            get { return _protecao != null; }
        }

        public ConfiguracaoDoApp Carregar()
        {
            AvisoDeLeitura = null;
            _arquivoPendenteDePreservacao = false;
            _protecao = null;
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
                AvisoDeLeitura = "A grade não foi carregada: outro programa está usando o config.json ou ele não pode ser "
                    + "lido. Desligue o PadelAlarm e abra de novo antes de mudar qualquer coisa.";
                _registro.RegistrarFalha(
                    "Não foi possível ler " + _caminho + " (" + excecao.Message
                    + "). O app está com a configuração padrão, sem a grade.");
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

            if (_protecao != null)
            {
                throw new ConfiguracaoProtegidaException(string.Format(CultureInfo.CurrentCulture, RecusaDeGravacao, _protecao.Message), _protecao);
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
            IReadOnlyList<IMigracao> saltos;
            try
            {
                configuracao = _serializador.Desserializar(conteudo, out saltos);
            }
            catch (ConfiguracaoProtegidaException protecao)
            {
                return Proteger(protecao);
            }
            catch (Exception excecao)
            {
                // Captura ampla de proposito: qualquer erro aqui vem do conteudo do arquivo e nao pode derrubar o app.
                return RecomecarLimpo(excecao);
            }

            if (saltos.Count > 0)
            {
                GravarMigrada(configuracao, conteudo, saltos);
            }

            if (configuracao.Grade.Horarios.Count == 0 && File.Exists(_caminho + ExtensaoDoInvalido))
            {
                // O aviso precisa sobreviver a reabrir o app: o arquivo novo, vazio, ja e valido.
                AvisoDeLeitura = "A grade está vazia, e existe uma cópia anterior em " + _caminho + ExtensaoDoInvalido
                    + ". Cadastre os horários de novo ou recupere essa cópia.";
            }

            return configuracao;
        }

        private ConfiguracaoDoApp Proteger(ConfiguracaoProtegidaException protecao)
        {
            _protecao = protecao;
            AvisoDeLeitura = string.Format(CultureInfo.CurrentCulture, AvisoDeArquivoProtegido, protecao.Message);
            _registro.RegistrarFalha(protecao.InnerException == null
                ? protecao.Message
                : string.Format(CultureInfo.CurrentCulture, FalhaDeArquivoProtegido, protecao.Message, protecao.InnerException.Message));
            return new ConfiguracaoDoApp().ComAudio(ConfiguracaoDeAudio.CriarComVolumeDesconhecido());
        }

        private ConfiguracaoDoApp RecomecarLimpo(Exception motivo)
        {
            _arquivoPendenteDePreservacao = true;
            AvisoDeLeitura = "A grade não foi carregada: o config.json está com defeito. Nenhum bip toca até os horários "
                + "serem cadastrados de novo.";
            _registro.RegistrarFalha(
                "O config.json está com defeito e a grade não foi carregada. O app começou com a configuração padrão. "
                + "Detalhe: " + motivo.Message);
            try
            {
                PreservarArquivo();
                AvisoDeLeitura += " O arquivo antigo foi guardado em " + _caminho + ExtensaoDoInvalido + ".";
            }
            catch (Exception excecao) when (ArquivoAtomico.EhFalhaDeAcesso(excecao))
            {
                _registro.RegistrarFalha("Não foi possível renomear o arquivo inválido: " + excecao.Message);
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
                _registro.RegistrarFalha("O arquivo de configuração anterior foi preservado em " + destino + ".");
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
                _registro.RegistrarFalha("Não foi possível criar " + _caminho + ": " + excecao.Message);
            }

            return padrao;
        }

        private void GravarMigrada(
            ConfiguracaoDoApp configuracao,
            byte[] original,
            IReadOnlyList<IMigracao> saltos)
        {
            string backup = _caminhos.ObterBackupDaVersao(saltos[0].De);
            try
            {
                // Se a copia falhar, a proxima gravacao ainda encontra o original marcado para virar .bak.
                _arquivoPendenteDePreservacao = true;
                CopiarVersaoAnterior(original, backup);
                _arquivoPendenteDePreservacao = false;
                Salvar(configuracao);
            }
            catch (Exception excecao) when (ArquivoAtomico.EhFalhaDeAcesso(excecao))
            {
                _registro.RegistrarFalha("Não foi possível gravar a configuração migrada: " + excecao.Message);
                return;
            }

            foreach (IMigracao salto in saltos)
            {
                _registro.RegistrarAviso(string.Format(CultureInfo.CurrentCulture, AvisoDeMigracao, salto.De, salto.Para, backup));
            }

            ApagarBackupsAntigos(backup);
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

        /// <summary>So os arquivos com o nome exato dos backups: o que o clube ou uma versao antiga guardou fica.</summary>
        private void ApagarBackupsAntigos(string recemUsado)
        {
            try
            {
                // O recem-usado conta a parte: se ja existia igual, a data dele pode ser a mais velha de todas.
                IEnumerable<string> antigos = _caminhos.ListarBackupsDeVersao()
                    .Where(backup => !string.Equals(backup, recemUsado, StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(File.GetLastWriteTimeUtc)
                    .Skip(MaximoDeBackups - 1);
                foreach (string antigo in antigos)
                {
                    File.Delete(antigo);
                }
            }
            catch (Exception excecao) when (ArquivoAtomico.EhFalhaDeAcesso(excecao))
            {
                _registro.RegistrarFalha("Não foi possível apagar um backup antigo: " + excecao.Message);
            }
        }
    }
}
