using System;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
using PadelAlarm.Desktop.Startup;
using Xunit;

namespace PadelAlarm.Tests.Desktop
{
    public class TravaDosDadosTests
    {
        private static readonly SecurityIdentifier Usuarios =
            new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null);

        private readonly string _pasta = @"C:\Teste\" + Guid.NewGuid();

        [Fact]
        public void SoUmaCopiaPorVez()
        {
            using (TravaDosDados primeira = Criar(_pasta))
            using (TravaDosDados segunda = Criar(_pasta.ToLowerInvariant() + "\\"))
            {
                Assert.True(primeira.Assumir());
                Assert.False(segunda.Assumir());
            }
        }

        [Fact]
        public void CopiaRecusadaAindaAbertaNaoBloqueiaAProxima()
        {
            using (TravaDosDados primeira = Criar(_pasta))
            using (TravaDosDados recusada = Criar(_pasta))
            using (TravaDosDados proxima = Criar(_pasta))
            {
                Assert.True(primeira.Assumir());
                Assert.False(recusada.Assumir());
                primeira.Dispose();

                Assert.True(proxima.Assumir());
            }
        }

        [Fact]
        public void AssumeQuandoAOutraEstaEncerrando()
        {
            TravaDosDados primeira = Criar(_pasta);
            using (TravaDosDados segunda = new TravaDosDados(_pasta, TimeSpan.FromMilliseconds(100)))
            {
                Assert.True(primeira.Assumir());
                using (new Timer(estado => primeira.Dispose(), null, 300, Timeout.Infinite))
                {
                    Assert.True(segunda.Assumir());
                }
            }
        }

        [Fact]
        public void ValeEntreSessoesDoWindowsEOutroUsuarioConsegueVer()
        {
            Assert.StartsWith(@"Global\", TravaDosDados.CriarNome(_pasta), StringComparison.Ordinal);
            using (TravaDosDados trava = Criar(_pasta))
            {
                Assert.True(trava.Assumir());
                using (Mutex aberta = Mutex.OpenExisting(TravaDosDados.CriarNome(_pasta), MutexRights.ReadPermissions))
                {
                    AuthorizationRuleCollection regras =
                        aberta.GetAccessControl().GetAccessRules(true, true, typeof(SecurityIdentifier));

                    Assert.Equal(Usuarios, Assert.IsType<MutexAccessRule>(Assert.Single(regras)).IdentityReference);
                }
            }
        }

        [Fact]
        public void AcessoNegadoContaComoOutraCopiaAberta()
        {
            MutexSecurity soDoSistema = new MutexSecurity();
            soDoSistema.AddAccessRule(new MutexAccessRule(
                new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
                MutexRights.FullControl,
                AccessControlType.Allow));

            using (new Mutex(false, TravaDosDados.CriarNome(_pasta), out _, soDoSistema))
            using (TravaDosDados segunda = Criar(_pasta))
            {
                Assert.False(segunda.Assumir());
            }
        }

        private static TravaDosDados Criar(string pasta)
        {
            return new TravaDosDados(pasta, TimeSpan.FromMilliseconds(5));
        }
    }
}
