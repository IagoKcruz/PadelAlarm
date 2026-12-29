using System;
using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;

namespace PadelAlarm.Tests.Persistencia
{
    /// <summary>Nega a criacao de arquivos na pasta por permissao de verdade, como em Program Files.</summary>
    internal static class PermissaoDeTeste
    {
        public static void NegarGravacao(string pasta)
        {
            Mudar(pasta, (seguranca, regra) => seguranca.AddAccessRule(regra));
        }

        public static void PermitirGravacao(string pasta)
        {
            Mudar(pasta, (seguranca, regra) => seguranca.RemoveAccessRule(regra));
        }

        private static void Mudar(string pasta, Action<DirectorySecurity, FileSystemAccessRule> mudanca)
        {
            DirectorySecurity seguranca = Directory.GetAccessControl(pasta);
            mudanca(seguranca, new FileSystemAccessRule(
                WindowsIdentity.GetCurrent().User,
                FileSystemRights.CreateFiles | FileSystemRights.CreateDirectories,
                AccessControlType.Deny));
            Directory.SetAccessControl(pasta, seguranca);
        }
    }
}
