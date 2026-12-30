using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;
using PadelAlarm.Desktop.Mensagens;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Som de cada bip, teste e "Adicionar som".</summary>
    /// <remarks>
    /// Nenhum await usa ConfigureAwait(false): o que vem depois dele mexe na tela e precisa voltar para a thread dela.
    /// </remarks>
    internal sealed class SonsPresenter
    {
        private readonly ISonsView _view;
        private readonly IConfiguracaoService _configuracaoService;
        private readonly IAudioService _audioService;
        private readonly ICadastroDeSons _cadastroDeSons;
        private readonly ISeletorDeArquivo _seletor;
        private readonly AcoesDeEdicao _edicao;

        private IReadOnlyList<string> _sons = Array.Empty<string>();

        public SonsPresenter(
            ISonsView view,
            IConfiguracaoService configuracaoService,
            IAudioService audioService,
            ICadastroDeSons cadastroDeSons,
            ISeletorDeArquivo seletor,
            AcoesDeEdicao edicao)
        {
            _view = view;
            _configuracaoService = configuracaoService;
            _audioService = audioService;
            _cadastroDeSons = cadastroDeSons;
            _seletor = seletor;
            _edicao = edicao;
        }

        /// <summary>O teste usa o que esta gravado, entao o que ainda espera precisa ser gravado antes.</summary>
        public event EventHandler Testando;

        /// <summary>As listas da tela inteira precisam ser lidas de novo.</summary>
        public event EventHandler SomAdicionado;

        /// <summary>So le de novo; quem mostra e Atualizar.</summary>
        public void Recarregar()
        {
            _sons = _audioService.ListarSons();
        }

        public void Atualizar()
        {
            ConfiguracaoBip padrao = _configuracaoService.Atual.PadraoGlobal;
            _view.MostrarSons(CriarEscolha(padrao.SomPreFinal), CriarEscolha(padrao.SomFinal));
        }

        public void EscolherSom(TipoBip tipo, string som)
        {
            _edicao.TentarSeEditando(() => _configuracaoService.Alterar(configuracao =>
            {
                ConfiguracaoBip padrao = configuracao.PadraoGlobal;
                return configuracao.ComPadraoGlobal(new ConfiguracaoBip(
                    padrao.PreFinalLigado,
                    padrao.FinalLigado,
                    padrao.MinutosPreFinal,
                    tipo == TipoBip.PreFinal ? som : padrao.SomPreFinal,
                    tipo == TipoBip.Final ? som : padrao.SomFinal));
            }));
        }

        public async Task TestarAsync(TipoBip tipo)
        {
            if (!_edicao.Ligado)
            {
                return;
            }

            Testando?.Invoke(this, EventArgs.Empty);

            if (!_configuracaoService.Atual.Audio.VolumeConhecido)
            {
                // O Chrome pode ter sido aberto depois do programa, e o teste termina devolvendo o volume.
                VolumeSemConfiguracao.AdotarDoChrome(_configuracaoService, _audioService);
                _edicao.Atualizar();
            }

            ConfiguracaoDoApp configuracao = _configuracaoService.Atual;
            string som = tipo == TipoBip.PreFinal
                ? configuracao.PadraoGlobal.SomPreFinal
                : configuracao.PadraoGlobal.SomFinal;

            _view.MostrarBotoesDeTeste(Textos.TocandoSom, false);
            try
            {
                await _audioService.TestarSomAsync(som, configuracao.Audio, CancellationToken.None);
            }
            catch (OperationCanceledException)
            {
                // O programa foi desligado durante o teste.
            }
            catch (Exception falha)
            {
                InformarSeAberta(Textos.SomNaoTocou, falha);
            }
            finally
            {
                if (!_view.Descartada)
                {
                    _view.MostrarBotoesDeTeste(Textos.TestarSom, true);
                }
            }
        }

        public async Task AdicionarAsync()
        {
            string origem = _edicao.Ligado ? _seletor.EscolherSom() : null;

            // De novo: a janela pode ter ido para a bandeja com o seletor aberto.
            if (origem == null || !_edicao.Ligado)
            {
                return;
            }

            _view.MostrarSituacaoDoSom(string.Empty);
            _view.MostrarBotaoDeAdicionar(Textos.ConferindoArquivo, false);
            try
            {
                ResultadoDoCadastroDeSom resultado =
                    await _cadastroDeSons.AdicionarAsync(origem, AcaoParaNomeExistente.Perguntar);
                if (!_view.Descartada && resultado.Situacao == SituacaoDoCadastroDeSom.NomeJaExiste)
                {
                    resultado = await ResolverNomeExistenteAsync(origem, resultado);
                }

                if (!_view.Descartada && resultado != null)
                {
                    MostrarCadastro(resultado);
                }
            }
            catch (Exception falha)
            {
                InformarSeAberta(Textos.SomNaoAdicionado, falha);
            }
            finally
            {
                if (!_view.Descartada)
                {
                    _view.MostrarBotaoDeAdicionar(Textos.AdicionarSom, true);
                }
            }
        }

        /// <summary>Devolve null se o usuario desistir.</summary>
        private async Task<ResultadoDoCadastroDeSom> ResolverNomeExistenteAsync(
            string origem,
            ResultadoDoCadastroDeSom existente)
        {
            int? escolha = _edicao.Mensageiro.Escolher(
                existente.Mensagem, Modelo.Preencher(Textos.GuardarSomComo, existente.NomeSugerido), Textos.SubstituirSom);
            if (!escolha.HasValue || !_edicao.Ligado)
            {
                return null;
            }

            return await _cadastroDeSons.AdicionarAsync(
                origem, escolha == 0 ? AcaoParaNomeExistente.Renomear : AcaoParaNomeExistente.Substituir);
        }

        private void MostrarCadastro(ResultadoDoCadastroDeSom resultado)
        {
            if (resultado.Situacao != SituacaoDoCadastroDeSom.Adicionado)
            {
                _edicao.Mensageiro.Informar(resultado.Mensagem);
                return;
            }

            SomAdicionado?.Invoke(this, EventArgs.Empty);
            _view.MostrarSituacaoDoSom(Modelo.Preencher(Textos.SomAdicionado, resultado.Nome));
        }

        private void InformarSeAberta(string modelo, Exception falha)
        {
            if (!_view.Descartada)
            {
                _edicao.Mensageiro.Informar(Modelo.Preencher(modelo, DescricaoDeErro.Descrever(falha)));
            }
        }

        private EscolhaDeLista CriarEscolha(string som)
        {
            return EscolhaDeLista.Criar(
                _sons.Select(nome => new OpcaoDeLista(nome, nome)),
                som,
                string.IsNullOrEmpty(som) ? Textos.EscolhaUmSom : Modelo.Preencher(Textos.SomArquivoNaoEncontrado, som));
        }
    }
}
