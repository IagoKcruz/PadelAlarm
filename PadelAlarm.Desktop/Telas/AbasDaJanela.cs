using System;
using System.Collections.Generic;
using System.Windows.Forms;
using PadelAlarm.Core.Application;
using PadelAlarm.Desktop.Controles;
using PadelAlarm.Desktop.Desenho;

namespace PadelAlarm.Desktop.Telas
{
    /// <summary>
    /// Navegacao da janela: os botoes das abas, o conteudo de cada uma e qual esta escolhida. So a escolhida
    /// acompanha as mudancas; as outras se acertam antes de aparecer.
    /// </summary>
    internal sealed class AbasDaJanela
    {
        private readonly Action<int> _aoClicar;
        private readonly Action<string> _aoTerUmResultado;
        private readonly List<TelaBase> _telas = new List<TelaBase>();

        /// <summary>Abas escondidas durante uma mudanca: so se atualizam quando alguem as abre.</summary>
        private readonly HashSet<TelaBase> _atrasadas = new HashSet<TelaBase>();
        private readonly List<Botao> _navegacao = new List<Botao>();
        private int _indiceAtual;

        public AbasDaJanela(Action<int> aoClicar, Action<string> aoTerUmResultado)
        {
            _aoClicar = aoClicar;
            _aoTerUmResultado = aoTerUmResultado;
        }

        /// <summary>A faixa dos botoes, que o cabecalho posiciona.</summary>
        public FlowLayoutPanel Botoes { get; } = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(14, 0, 0, 0),
            AccessibleName = Textos.LeitorAbas
        };

        public Panel Conteudo { get; } = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 12, 16, 12) };

        public TelaBase Atual
        {
            get { return _telas[_indiceAtual]; }
        }

        /// <summary>A primeira aba adicionada e a que abre escolhida.</summary>
        public void Adicionar(string titulo, TelaBase tela)
        {
            int indice = _telas.Count;
            Botao botao = Aparencia.CriarBotao(titulo, EstiloDeBotao.Navegacao);
            botao.Selecionado = indice == 0;
            botao.Click += (remetente, argumentos) => _aoClicar(indice);
            tela.Visible = indice == 0;
            _navegacao.Add(botao);
            _telas.Add(tela);
            botao.AccessibleRole = AccessibleRole.PageTab;
            tela.AccessibleName = Modelo.Preencher(Textos.LeitorConteudoDaAba, titulo);
            tela.ResultadoAlterado += (remetente, argumentos) =>
            {
                if (_indiceAtual == indice)
                {
                    _aoTerUmResultado(tela.Resultado);
                }
            };
            Botoes.Controls.Add(botao);
            Conteudo.Controls.Add(tela);
        }

        public void Escolher(int indice)
        {
            _indiceAtual = indice;

            // Antes de aparecer, para ninguem ver o estado antigo.
            AtualizarSeAtrasada(_telas[indice]);
            for (int posicao = 0; posicao < _telas.Count; posicao++)
            {
                _telas[posicao].Visible = posicao == indice;
                _navegacao[posicao].Selecionado = posicao == indice;
            }
        }

        public void AtualizarOuAdiar(TelaBase tela)
        {
            // Pela aba escolhida, e nao por Visible, que e falso enquanto a janela esta na bandeja.
            if (Atual == tela)
            {
                tela.Atualizar();
            }
            else
            {
                _atrasadas.Add(tela);
            }
        }

        public void AtualizarSeAtrasada(TelaBase tela)
        {
            if (_atrasadas.Remove(tela))
            {
                tela.Atualizar();
            }
        }
    }
}
