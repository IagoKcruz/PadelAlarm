using PadelAlarm.Desktop.Telas;
using Xunit;

namespace PadelAlarm.Tests.Interface
{
    public class LinhaDoLogTests
    {
        [Fact]
        public void SeparaAsColunasDaLinhaGravada()
        {
            LinhaDoLog linha = LinhaDoLog.Interpretar("07:05:00  NAO TOCOU  pré-final de quadra: pausado");

            Assert.Equal("07:05:00", linha.Hora);
            Assert.Equal("NÃO TOCOU", linha.Situacao);
            Assert.Equal("pré-final de quadra: pausado", linha.Descricao);
            Assert.Equal("AVISO", LinhaDoLog.Interpretar("07:05:00  AVISO      migrado").Situacao);
            Assert.True(LinhaDoLog.Interpretar("07:15:00  TOCOU      final de quadra").Tocou);
        }

        [Fact]
        public void LinhaForaDoFormatoApareceInteira()
        {
            Assert.Equal("anotacao a mao", LinhaDoLog.Interpretar("anotacao a mao").Descricao);
        }
    }
}
