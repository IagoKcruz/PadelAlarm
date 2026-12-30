using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using PadelAlarm.Core.Application;

namespace PadelAlarm.Tests.Interface
{
    /// <summary>Aceita tudo, menos o que a Recusa disser, e coloca o nome na lista do audio falso.</summary>
    internal sealed class CadastroDeSonsFalso : ICadastroDeSons
    {
        private readonly AudioDaTelaFalso _audio;

        public CadastroDeSonsFalso(AudioDaTelaFalso audio)
        {
            _audio = audio;
        }

        public ResultadoDoCadastroDeSom Recusa { get; set; }

        public List<AcaoParaNomeExistente> Acoes { get; } = new List<AcaoParaNomeExistente>();

        /// <summary>Para a copia ficar em andamento, ou falhar.</summary>
        public Task CopiaEmAndamento { get; set; } = Task.CompletedTask;

        public async Task<ResultadoDoCadastroDeSom> AdicionarAsync(string arquivoDeOrigem, AcaoParaNomeExistente acao)
        {
            Acoes.Add(acao);
            await CopiaEmAndamento.ConfigureAwait(false);
            return Recusa ?? Adicionar(Path.GetFileName(arquivoDeOrigem), acao);
        }

        private ResultadoDoCadastroDeSom Adicionar(string nome, AcaoParaNomeExistente acao)
        {
            if (_audio.Sons.Contains(nome) && acao != AcaoParaNomeExistente.Substituir)
            {
                string livre = Path.GetFileNameWithoutExtension(nome) + " (2)" + Path.GetExtension(nome);
                if (acao == AcaoParaNomeExistente.Perguntar)
                {
                    return ResultadoDoCadastroDeSom.NomeJaExiste(nome, livre, "Já existe " + nome + ".");
                }

                nome = livre;
            }

            if (!_audio.Sons.Contains(nome))
            {
                _audio.Sons.Add(nome);
            }

            return ResultadoDoCadastroDeSom.Adicionado(nome);
        }
    }
}
