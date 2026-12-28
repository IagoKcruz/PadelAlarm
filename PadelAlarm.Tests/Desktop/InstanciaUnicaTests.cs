using System;
using System.Threading;
using PadelAlarm.Desktop.Startup;
using Xunit;

namespace PadelAlarm.Tests.Desktop
{
    public class InstanciaUnicaTests
    {
        private readonly string _pasta = @"C:\Teste\" + Guid.NewGuid();

        [Fact]
        public void SegundaCopiaPedeAJanelaDaPrimeiraEDesiste()
        {
            int pedidos = 0;
            using (InstanciaUnica primeira = Criar(_pasta))
            using (InstanciaUnica segunda = Criar(_pasta.ToLowerInvariant() + "\\"))
            {
                Assert.True(primeira.Assumir());
                primeira.Escutar(() =>
                {
                    Interlocked.Increment(ref pedidos);
                    return true;
                });

                Assert.False(segunda.Assumir());
                Assert.Equal(1, pedidos);
            }
        }

        [Fact]
        public void AssumeQuandoAPrimeiraEstaEncerrando()
        {
            InstanciaUnica primeira = Criar(_pasta);
            using (InstanciaUnica segunda = Criar(_pasta))
            {
                Assert.True(primeira.Assumir());
                primeira.Escutar(() => false);
                using (new Timer(estado => primeira.Dispose(), null, 100, Timeout.Infinite))
                {
                    Assert.True(segunda.Assumir());
                }
            }
        }

        [Fact]
        public void OutraPastaNaoEBloqueada()
        {
            using (InstanciaUnica primeira = Criar(_pasta))
            using (InstanciaUnica outra = Criar(_pasta + "2"))
            {
                Assert.True(primeira.Assumir());
                Assert.True(outra.Assumir());
            }
        }

        private static InstanciaUnica Criar(string pasta)
        {
            return new InstanciaUnica(pasta, TimeSpan.FromMilliseconds(100));
        }
    }
}
