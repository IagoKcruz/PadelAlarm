using System;
using Microsoft.Win32;
using PadelAlarm.Desktop.Startup;
using Xunit;

namespace PadelAlarm.Tests.Atualizacao
{
    /// <summary>Usa uma chave propria, criada e apagada aqui. A Run verdadeira nunca e aberta.</summary>
    public sealed class ChaveDeInicioDoWindowsTests : IDisposable
    {
        private readonly string _subchave = @"Software\PadelAlarm-testes-" + Guid.NewGuid().ToString("N");
        private readonly RegistryKey _chaveDeTeste;

        public ChaveDeInicioDoWindowsTests()
        {
            _chaveDeTeste = Registry.CurrentUser.CreateSubKey(_subchave);
        }

        public void Dispose()
        {
            _chaveDeTeste.Dispose();
            Registry.CurrentUser.DeleteSubKey(_subchave, false);
        }

        [Fact]
        public void SemOValorLeNulo()
        {
            Assert.Null(new ChaveDeInicioDoWindows(_subchave).Ler());
            Assert.Null(new ChaveDeInicioDoWindows(_subchave + "-inexistente").Ler());
        }

        [Fact]
        public void GravaTextoSimplesComONomeDoCmdELeDeVolta()
        {
            ChaveDeInicioDoWindows chave = new ChaveDeInicioDoWindows(_subchave);

            chave.Gravar("\"C:\\Quadra São João\\PadelAlarm.Desktop.exe\"");

            Assert.Equal("\"C:\\Quadra São João\\PadelAlarm.Desktop.exe\"", chave.Ler());
            Assert.Equal(new[] { "PadelAlarm" }, _chaveDeTeste.GetValueNames());
            Assert.Equal(RegistryValueKind.String, _chaveDeTeste.GetValueKind("PadelAlarm"));
        }

        [Theory]
        [InlineData(1, RegistryValueKind.DWord)]
        [InlineData("\"%TEMP%\\PadelAlarm.Desktop.exe\"", RegistryValueKind.ExpandString)]
        public void ValorDeOutroTipoELidoComoVazio(object valor, RegistryValueKind tipo)
        {
            _chaveDeTeste.SetValue("PadelAlarm", valor, tipo);

            Assert.Equal(string.Empty, new ChaveDeInicioDoWindows(_subchave).Ler());
        }

        [Fact]
        public void NaoCriaAChaveQueNaoExiste()
        {
            string inexistente = _subchave + "-inexistente";

            Assert.Throws<InvalidOperationException>(() => new ChaveDeInicioDoWindows(inexistente).Gravar("x"));

            using (RegistryKey chave = Registry.CurrentUser.OpenSubKey(inexistente))
            {
                Assert.Null(chave);
            }
        }
    }
}
