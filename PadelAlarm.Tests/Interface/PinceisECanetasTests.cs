using System;
using System.Drawing;
using PadelAlarm.Desktop.Desenho;
using Xunit;

namespace PadelAlarm.Tests.Interface
{
    public class PinceisECanetasTests
    {
        [Fact]
        public void DevolveOMesmoEnquantoCorEEspessuraForemIguais()
        {
            using (PinceisECanetas tintas = new PinceisECanetas())
            {
                Pen fina = tintas.ObterCaneta(Color.Red);
                Pen grossa = tintas.ObterCaneta(Color.Red, 3);

                Assert.Same(tintas.ObterPincel(Color.Red), tintas.ObterPincel(Color.Red));
                Assert.NotSame(tintas.ObterPincel(Color.Red), tintas.ObterPincel(Color.Blue));
                Assert.Same(fina, tintas.ObterCaneta(Color.Red));
                Assert.Same(grossa, tintas.ObterCaneta(Color.Red, 3));
                Assert.Equal(new[] { 1F, 3F }, new[] { fina.Width, grossa.Width });
                Assert.Equal(Color.Blue, tintas.ObterPincel(Color.Blue).Color);
            }
        }

        [Fact]
        public void LimparDescartaOsAntigosEContinuaServindo()
        {
            using (PinceisECanetas tintas = new PinceisECanetas())
            {
                Pen antiga = tintas.ObterCaneta(Color.Red);
                tintas.Limpar();

                Assert.Throws<ArgumentException>(() => antiga.Width);
                Assert.Equal(1F, tintas.ObterCaneta(Color.Red).Width);
            }
        }
    }
}
