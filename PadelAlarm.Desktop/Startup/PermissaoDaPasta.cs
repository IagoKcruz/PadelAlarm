using System;
using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;

namespace PadelAlarm.Desktop.Startup
{
    /// <summary>
    /// No ProgramData cada usuario do Windows so altera o que ele mesmo criou; sem isto, a grade feita em um login nao
    /// poderia ser mudada em outro.
    /// </summary>
    internal static class PermissaoDaPasta
    {
        public static void LiberarParaTodos(string pasta)
        {
            try
            {
                DirectorySecurity seguranca = Directory.GetAccessControl(pasta);
                seguranca.AddAccessRule(new FileSystemAccessRule(
                    new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null),
                    FileSystemRights.Modify,
                    InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                    PropagationFlags.None,
                    AccessControlType.Allow));
                Directory.SetAccessControl(pasta, seguranca);
            }
            catch (SystemException)
            {
                // Quem criou a pasta continua podendo gravar; so outro login do Windows ficaria sem alterar.
            }
        }
    }
}
