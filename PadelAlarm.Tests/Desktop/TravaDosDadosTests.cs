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
            using (TravaDosDados primeira = new TravaDosDados(_pasta))
            using (TravaDosDados segunda = new TravaDosDados(_pasta.ToLowerInvariant() + "\\"))
            {
                Assert.True(primeira.Assumida);
                Assert.False(segunda.Assumida);
            }

            using (TravaDosDados depois = new TravaDosDados(_pasta))
            {
                Assert.True(depois.Assumida);
            }
        }

        [Fact]
        public void ValeEntreSessoesDoWindowsEOutroUsuarioConsegueVer()
        {
            Assert.StartsWith(@"Global\", TravaDosDados.CriarNome(_pasta), StringComparison.Ordinal);
            using (new TravaDosDados(_pasta))
            using (Mutex aberta = Mutex.OpenExisting(TravaDosDados.CriarNome(_pasta), MutexRights.ReadPermissions))
            {
                AuthorizationRuleCollection regras =
                    aberta.GetAccessControl().GetAccessRules(true, true, typeof(SecurityIdentifier));

                Assert.Equal(Usuarios, Assert.IsType<MutexAccessRule>(Assert.Single(regras)).IdentityReference);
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
            using (TravaDosDados segunda = new TravaDosDados(_pasta))
            {
                Assert.False(segunda.Assumida);
            }
        }
    }
}
