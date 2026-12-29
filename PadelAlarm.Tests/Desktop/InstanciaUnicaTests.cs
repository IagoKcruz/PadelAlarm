using System;
using System.Security.AccessControl;
using System.Security.Principal;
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

        /// <summary>Simula os objetos de uma copia aberta como administrador: existem, mas negam acesso a esta.</summary>
        [Theory]
        [InlineData("-pedido")]
        [InlineData("")]
        public void CopiaDeAdministradorFazASegundaDesistirSemErro(string sufixo)
        {
            string nome = @"Local\" + InstanciaUnica.CriarNome(_pasta) + sufixo;
            SecurityIdentifier sistema = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
            EventWaitHandleSecurity doEvento = new EventWaitHandleSecurity();
            doEvento.AddAccessRule(new EventWaitHandleAccessRule(
                sistema, EventWaitHandleRights.FullControl, AccessControlType.Allow));
            MutexSecurity daTrava = new MutexSecurity();
            daTrava.AddAccessRule(new MutexAccessRule(sistema, MutexRights.FullControl, AccessControlType.Allow));

            using (sufixo.Length > 0
                ? (WaitHandle)new EventWaitHandle(false, EventResetMode.AutoReset, nome, out _, doEvento)
                : new Mutex(false, nome, out _, daTrava))
            using (InstanciaUnica segunda = Criar(_pasta))
            {
                Assert.False(segunda.Assumir());
            }
        }

        private static InstanciaUnica Criar(string pasta)
        {
            return new InstanciaUnica(pasta, TimeSpan.FromMilliseconds(100));
        }
    }
}
