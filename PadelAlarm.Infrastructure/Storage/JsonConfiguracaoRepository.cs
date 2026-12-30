using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PadelAlarm.Core;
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
                return ComecarSemArquivo();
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
                AvisoDeLeitura = Mensagens.GradeInacessivel;
                _registro.RegistrarFalha(
                    Modelo.Preencher(Mensagens.FalhaAoLerConfiguracao, _caminho, excecao.Message));
                return CriarSemVolume();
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
                throw new ConfiguracaoProtegidaException(
                    Modelo.Preencher(Mensagens.AlteracaoNaoGravada, _protecao.Message), _protecao);
            }

            byte[] conteudo = _serializador.Serializar(configuracao);
            ArquivoAtomico.Gravar(_caminho, conteudo, () =>
            {
                if (_arquivoPendenteDePreservacao)
                {
                    PreservarArquivo();
                }
            });
        }

        /// <summary>
        /// Havendo copia, nao e a primeira instalacao: a grade sumiu. A copia pode ser velha, entao quem decide usa-la e o
        /// clube.
        /// </summary>
        private ConfiguracaoDoApp ComecarSemArquivo()
        {
            string copia = ObterCopiaMaisNova(qualquer => true);
            if (copia == null)
            {
                return Criar(new ConfiguracaoDoApp());
            }

            AvisoDeLeitura = Modelo.Preencher(Mensagens.GradeSumidaComCopia, copia);
            _registro.RegistrarFalha(AvisoDeLeitura);
            return Criar(CriarSemVolume());
        }

        private string ObterCopiaMaisNova(Func<string, bool> serve)
        {
            string copia = null;
            ArquivoAtomico.TentarSemLancar(
                () => copia = _caminhos.ListarCopiasDaConfiguracao().FirstOrDefault(serve));
            return copia;
        }

        /// <summary>So le. A copia que nao abre ou esta com defeito conta: pode ser justamente a que tem a grade.</summary>
        private bool PodeTerHorarios(string copia)
        {
            try
            {
                IReadOnlyList<IMigracao> saltos;
                return _serializador.Desserializar(ArquivoAtomico.Ler(copia), out saltos).Grade.Horarios.Count > 0;
            }
            catch (Exception)
            {
                // Captura ampla de proposito: nenhum arquivo antigo pode impedir o app de abrir.
                return true;
            }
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

            string copia = configuracao.Grade.Horarios.Count == 0 ? ObterCopiaMaisNova(PodeTerHorarios) : null;
            if (copia != null)
            {
                // O aviso precisa sobreviver a reabrir o app: o arquivo novo, vazio, ja e valido.
                AvisoDeLeitura = Modelo.Preencher(Mensagens.GradeVaziaComCopia, copia);
            }

            return configuracao;
        }

        private ConfiguracaoDoApp Proteger(ConfiguracaoProtegidaException protecao)
        {
            _protecao = protecao;
            AvisoDeLeitura = Modelo.Preencher(Mensagens.GradeNaoCarregada, protecao.Message);
            _registro.RegistrarFalha(protecao.InnerException == null
                ? protecao.Message
                : Modelo.Preencher(
                    Mensagens.GradeNaoCarregadaComDetalhe, protecao.Message, protecao.InnerException.Message));
            return CriarSemVolume();
        }

        private ConfiguracaoDoApp RecomecarLimpo(Exception motivo)
        {
            _arquivoPendenteDePreservacao = true;
            AvisoDeLeitura = Mensagens.GradeComDefeito;
            _registro.RegistrarFalha(
                Modelo.Preencher(Mensagens.FalhaConfiguracaoComDefeito, motivo.Message));
            try
            {
                PreservarArquivo();
                AvisoDeLeitura = Modelo.Preencher(
                    Mensagens.GradeComDefeitoGuardada, _caminho + ExtensaoDoInvalido);
            }
            catch (Exception excecao) when (ArquivoAtomico.EhFalhaDeAcesso(excecao))
            {
                _registro.RegistrarFalha(Modelo.Preencher(Mensagens.FalhaAoRenomearConfiguracao, excecao.Message));
                return CriarSemVolume();
            }

            return Criar(CriarSemVolume());
        }

        /// <summary>O clube tinha um volume escolhido e ele se perdeu: 100% nao pode ir para o Chrome nem para o disco.</summary>
        private static ConfiguracaoDoApp CriarSemVolume()
        {
            return new ConfiguracaoDoApp().ComAudio(ConfiguracaoDeAudio.CriarComVolumeDesconhecido());
        }

        private void PreservarArquivo()
        {
            if (File.Exists(_caminho))
            {
                string destino = _caminho + ExtensaoDoInvalido;
                LiberarNome(destino);
                ArquivoAtomico.Mover(_caminho, destino);
                _registro.RegistrarFalha(Modelo.Preencher(Mensagens.ConfiguracaoPreservada, destino));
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

        private ConfiguracaoDoApp Criar(ConfiguracaoDoApp padrao)
        {
            try
            {
                Salvar(padrao);
            }
            catch (Exception excecao) when (ArquivoAtomico.EhFalhaDeAcesso(excecao))
            {
                _registro.RegistrarFalha(Modelo.Preencher(Mensagens.FalhaAoCriarConfiguracao, _caminho, excecao.Message));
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
                _registro.RegistrarFalha(Modelo.Preencher(Mensagens.FalhaAoGravarMigracao, excecao.Message));
                return;
            }

            foreach (IMigracao salto in saltos)
            {
                _registro.RegistrarAviso(
                    Modelo.Preencher(Mensagens.ConfiguracaoMigrada, salto.De, salto.Para, backup));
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
                _registro.RegistrarFalha(Modelo.Preencher(Mensagens.FalhaAoApagarBackup, excecao.Message));
            }
        }
    }
}
