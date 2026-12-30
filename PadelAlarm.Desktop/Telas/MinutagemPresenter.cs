using System;
using System.Collections.Generic;
using System.Linq;
using PadelAlarm.Core.Application;
using PadelAlarm.Core.Domain;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>Bips ligados e minutos do pre-final no padrao global.</summary>
    internal sealed class MinutagemPresenter : IDisposable
    {
        private readonly IMinutagemView _view;
        private readonly IConfiguracaoService _configuracaoService;
        private readonly AcoesDeEdicao _edicao;
        private readonly GravacaoAdiada _gravacao;
        private bool _atualizando;

        public MinutagemPresenter(
            IMinutagemView view,
            IConfiguracaoService configuracaoService,
            AcoesDeEdicao edicao,
            ITemporizador temporizador,
            Action aoVencer)
        {
            _view = view;
            _configuracaoService = configuracaoService;
            _edicao = edicao;
            _gravacao = new GravacaoAdiada(temporizador, Gravar, aoVencer);
        }

        public void Atualizar()
        {
            ConfiguracaoBip padrao = _configuracaoService.Atual.PadraoGlobal;
            _atualizando = true;
            try
            {
                _view.MostrarBipsLigados(padrao.PreFinalLigado, padrao.FinalLigado);

                // O que ainda nao foi gravado e a mao do usuario no controle: nao pode ser desfeito por outra mudanca.
                if (!_gravacao.Pendente)
                {
                    _view.MostrarMinutos(padrao.MinutosPreFinal);
                }
            }
            finally
            {
                _atualizando = false;
            }

            DescreverHorariosProprios(_configuracaoService.Atual.Grade.Horarios);
        }

        public void LigarPreFinal(bool ligado)
        {
            AlterarPadrao(padrao => new ConfiguracaoBip(
                ligado, padrao.FinalLigado, padrao.MinutosPreFinal, padrao.SomPreFinal, padrao.SomFinal));
        }

        public void LigarFinal(bool ligado)
        {
            AlterarPadrao(padrao => new ConfiguracaoBip(
                padrao.PreFinalLigado, ligado, padrao.MinutosPreFinal, padrao.SomPreFinal, padrao.SomFinal));
        }

        /// <summary>O campo tambem avisa quando quem mudou o numero foi Atualizar.</summary>
        public void MinutosMudaram()
        {
            if (_atualizando)
            {
                return;
            }

            if (_edicao.Ligado)
            {
                _gravacao.Agendar();
            }
            else
            {
                _edicao.Atualizar();
            }
        }

        /// <summary>Lanca excecao se nao conseguir gravar.</summary>
        public void GravarPendencia()
        {
            _gravacao.GravarAgora();
        }

        public void Dispose()
        {
            _gravacao.Dispose();
        }

        private static string DescreverFora(int quantidade, int total)
        {
            string modelo = total == 1 ? Textos.HorarioForaDoPadrao : Textos.HorariosForaDoPadrao;
            return quantidade == 0 ? string.Empty : Modelo.Preencher(modelo, quantidade, total);
        }

        private void AlterarPadrao(Func<ConfiguracaoBip, ConfiguracaoBip> alteracao)
        {
            _edicao.TentarSeEditando(() => _configuracaoService.Alterar(
                configuracao => configuracao.ComPadraoGlobal(alteracao(configuracao.PadraoGlobal))));
        }

        /// <summary>Sem isto, mudar o padrao pareceria funcionar e o bip continuaria saindo como antes.</summary>
        private void DescreverHorariosProprios(IReadOnlyList<Horario> horarios)
        {
            _view.MostrarForaDoPadrao(
                DescreverFora(
                    horarios.Count(horario => horario.PreFinalLigado.HasValue || horario.MinutosPreFinal.HasValue),
                    horarios.Count),
                DescreverFora(horarios.Count(horario => horario.FinalLigado.HasValue), horarios.Count));
        }

        private void Gravar()
        {
            int minutos = _view.MinutosDigitados;
            _configuracaoService.Alterar(configuracao =>
            {
                ConfiguracaoBip padrao = configuracao.PadraoGlobal;
                return padrao.MinutosPreFinal == minutos
                    ? configuracao
                    : configuracao.ComPadraoGlobal(new ConfiguracaoBip(
                        padrao.PreFinalLigado, padrao.FinalLigado, minutos, padrao.SomPreFinal, padrao.SomFinal));
            });
        }
    }
}
