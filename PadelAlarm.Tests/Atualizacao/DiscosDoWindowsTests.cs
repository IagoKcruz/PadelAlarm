using System;
using System.IO;
using PadelAlarm.Infrastructure.Atualizacao;
using Xunit;

namespace PadelAlarm.Tests.Atualizacao
{
    public sealed class DiscosDoWindowsTests
    {
        private readonly DiscosDoWindows _discos = new DiscosDoWindows();

        [Fact]
        public void DiscoDoWindowsEFixoMesmoParaArquivoQueNaoExiste()
        {
            string raiz = Path.GetPathRoot(Environment.SystemDirectory);

            Assert.True(_discos.EhFixoEPronto(raiz + @"nao existe\PadelAlarm.Desktop.exe"));
        }

        [Fact]
        public void PastaDeRedeNaoEDiscoFixo()
        {
            Assert.False(_discos.EhFixoEPronto(@"\\servidor\pasta\PadelAlarm.Desktop.exe"));
        }
    }
}
