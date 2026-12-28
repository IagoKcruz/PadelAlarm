using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using PadelAlarm.Core.Application;
using PadelAlarm.Infrastructure.Audio;
using Xunit;

namespace PadelAlarm.Tests.Audio
{
    /// <summary>Um "pendrive" com os arquivos escolhidos e a pasta de sons do app, ambos temporarios.</summary>
    internal sealed class CenarioDeCadastro : IDisposable
    {
        private readonly CadastroDeSons _cadastro;

        public CenarioDeCadastro()
        {
            Pasta = new PastaTemporaria();
            Origem = Path.Combine(Pasta.Base, "pendrive");
            Directory.CreateDirectory(Origem);
            _cadastro = new CadastroDeSons(new CaminhosDoApp(Pasta.Base));
        }

        public PastaTemporaria Pasta { get; }

        public string Origem { get; }

        public void Dispose()
        {
            Pasta.Dispose();
        }

        public Task<ResultadoDoCadastroDeSom> Adicionar(
            string arquivo,
            AcaoParaNomeExistente acao = AcaoParaNomeExistente.Perguntar)
        {
            return _cadastro.AdicionarAsync(arquivo, acao);
        }

        public async Task VerificarAceito(string arquivo)
        {
            ResultadoDoCadastroDeSom resultado = await Adicionar(arquivo);

            Assert.True(resultado.Situacao == SituacaoDoCadastroDeSom.Adicionado, resultado.Mensagem);
            Assert.Equal(File.ReadAllBytes(arquivo), LerSom(resultado.Nome));
            Assert.Contains(resultado.Nome, ListarSons());
            VerificarSemSobras();
        }

        public async Task<ResultadoDoCadastroDeSom> VerificarRecusa(string arquivo, MotivoDaRecusaDeSom motivo)
        {
            string[] antes = ListarSons();

            ResultadoDoCadastroDeSom resultado = await Adicionar(arquivo);

            Assert.Equal(SituacaoDoCadastroDeSom.Recusado, resultado.Situacao);
            Assert.Equal(motivo, resultado.Motivo);
            Assert.False(string.IsNullOrWhiteSpace(resultado.Mensagem));
            Assert.Null(resultado.Nome);
            Assert.Equal(antes, ListarSons());
            VerificarSemSobras();
            return resultado;
        }

        public void VerificarSemSobras()
        {
            Assert.Empty(Directory.GetDirectories(Pasta.Sons));
        }

        public string[] ListarSons()
        {
            using (AudioService audio = CriarAudio(new ReprodutorFalso()))
            {
                return audio.ListarSons().ToArray();
            }
        }

        public AudioService CriarAudio(ReprodutorFalso reprodutor)
        {
            return new AudioService(
                new CaminhosDoApp(Pasta.Base),
                new RegistroDeBipsFalso(),
                new CoreAudioFalso(),
                reprodutor,
                new CronometroFalso());
        }

        public byte[] LerSom(string nome)
        {
            return File.ReadAllBytes(Path.Combine(Pasta.Sons, nome));
        }

        public string Gravar(string nome, byte[] conteudo)
        {
            string arquivo = Path.Combine(Origem, nome);
            File.WriteAllBytes(arquivo, conteudo);
            return arquivo;
        }
    }
}
