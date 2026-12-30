using System;
using System.IO;

namespace PadelAlarm.Infrastructure.Atualizacao
{
    internal sealed class DiscosDoWindows : IDiscos
    {
        public bool EhFixoEPronto(string arquivo)
        {
            string raiz = Path.GetPathRoot(arquivo);

            // DriveInfo so aceita letra de unidade, e uma pasta \\servidor nunca e disco deste PC.
            if (raiz.StartsWith(@"\\", StringComparison.Ordinal))
            {
                return false;
            }

            DriveInfo unidade = new DriveInfo(raiz);
            return unidade.DriveType == DriveType.Fixed && unidade.IsReady;
        }
    }
}
