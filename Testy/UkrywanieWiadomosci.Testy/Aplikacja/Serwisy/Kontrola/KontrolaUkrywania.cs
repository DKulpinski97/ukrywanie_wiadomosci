using Moq;
using UkrywanieWiadomosci.Aplikacja.Model;
using UkrywanieWiadomosci.Aplikacja.Serwisy.Kontrola;
using UkrywanieWiadomosci.Aplikacja.Serwisy.ObslugaPlikow;
using UkrywanieWiadomosci.Aplikacja.Serwisy.Weryfikatory;
using UkrywanieWiadomosci.Exceptions;

namespace UkrywanieWiadomosci.Testy.Aplikacja.Serwisy.Kontrola
{
    public class KontrolaUkrywania
    {
        [Fact]
        public void KontrolaUkrywaniaStandard_PelnyProces_ZapisOdczytPoprawnejWiadomosci()
        {
            // Arrange
            string katalogTymczasowy = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

            Directory.CreateDirectory(katalogTymczasowy);

            string sciezkaPNG = Path.Combine(katalogTymczasowy, "Wejscie.png");

            string wiadomosc = "Ala ma kota";

            var raportowanie = new DaneRaportowaniaPostepu(Mock.Of<IProgress<string>>(), Mock.Of<IProgress<string>>());

            var dane = new DanePoczatkowe(sciezkaPNG, katalogTymczasowy,
                wiadomosc, "", RodzajAlgorytmu.Standard, CoRobic.Ukryj);

            var kontrolaProcesu = new KontrolaProcesuUkrywaniaSerwis();
            var obslugaPlikow = new ObslugaPlikowSerwisy();

            try
            {
                using var bitmapa = new Bitmap(64, 8);

                // Wypełnienie bitmapy deterministycznym wzorem
                for (int y = 0; y < bitmapa.Height; y++)
                {
                    for (int x = 0; x < bitmapa.Width; x++)
                    {
                        bitmapa.SetPixel(x, y,
                            Color.FromArgb(
                                255,
                                (x * 7) % 256,
                                (y * 13) % 256,
                                100));
                    }
                }

                // Ustawienie przezroczystości w pierwszych 16 pikselach
                for (int x = 0; x < 16; x++)
                {
                    Color kolor = bitmapa.GetPixel(x, 0);

                    bitmapa.SetPixel(
                        x,
                        0,
                        Color.FromArgb(
                            x < 8 ? 0 : 128,
                            kolor.R,
                            kolor.G,
                            kolor.B));
                }

                // Act - ukrywanie wiadomości
                kontrolaProcesu.KontrolaUkrywaniaStandard(bitmapa, dane, raportowanie);

                // Zapis do PNG
                obslugaPlikow.ZapisNowegoObrazka(bitmapa, katalogTymczasowy);

                string sciezkaZapisanegoPNG = Path.Combine(katalogTymczasowy, "NowyObraz.png");

                // Wczytanie zapisanej bitmapy
                using Bitmap wczytanaBitmapa =
                    obslugaPlikow.WczytajObrazekPNG(sciezkaZapisanegoPNG);

                // Odczyt wiadomości
                var wynik = kontrolaProcesu.KontrolaOdczytuStandard(wczytanaBitmapa, raportowanie);

                // Assert
                Assert.True(wynik.Success, wynik.Komunikat);
                Assert.Equal(wiadomosc, wynik.Komunikat);
            }
            finally
            {
                if (Directory.Exists(katalogTymczasowy))
                {
                    Directory.Delete(katalogTymczasowy, true);
                }
            }
        }
        [Theory]
        [InlineData(128, 16)]
        [InlineData(48, 4)]
        [InlineData(32, 6)]
        public void KontrolaUkrywaniaLosowa_PelnyProces_ZapisOdczytPoprawnejWiadomosci(int szerokosc, int wysokosc)
        {
            // Arrange
            string katalogTymczasowy = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

            Directory.CreateDirectory(katalogTymczasowy);

            string sciezkaPNG = Path.Combine(katalogTymczasowy, "Wejscie.png");

            string wiadomosc = "12345678901234567890";

            Assert.Equal(20, System.Text.Encoding.UTF8.GetByteCount(wiadomosc));

            var raportowanie = new DaneRaportowaniaPostepu(Mock.Of<IProgress<string>>(),Mock.Of<IProgress<string>>());

            var dane = new DanePoczatkowe(sciezkaPNG, katalogTymczasowy, wiadomosc,
                "12345", RodzajAlgorytmu.Losowy, CoRobic.Ukryj);

            var kontrolaProcesu = new KontrolaProcesuUkrywaniaSerwis();
            var obslugaPlikow = new ObslugaPlikowSerwisy();

            try
            {
                using var bitmapa = new Bitmap(szerokosc, wysokosc);

                // Wypełnienie bitmapy deterministycznym wzorem
                for (int y = 0; y < bitmapa.Height; y++)
                {
                    for (int x = 0; x < bitmapa.Width; x++)
                    {
                        bitmapa.SetPixel(x, y,
                            Color.FromArgb(
                                255,
                                (x * 7) % 256,
                                (y * 13) % 256,
                                100));
                    }
                }

                // Act - ukrywanie wiadomości
                kontrolaProcesu.KontrolaUkrywaniaLosowa(bitmapa, dane, raportowanie);

                // Zapis do PNG
                obslugaPlikow.ZapisNowegoObrazka(bitmapa, katalogTymczasowy);

                string sciezkaZapisanegoPNG = Path.Combine(katalogTymczasowy, "NowyObraz.png");

                // Wczytanie zapisanej bitmapy
                using Bitmap wczytanaBitmapa = obslugaPlikow.WczytajObrazekPNG(sciezkaZapisanegoPNG);

                // Odczyt wiadomości
                var wynik = kontrolaProcesu.KontrolaOdczytuLosowo(wczytanaBitmapa, dane, raportowanie);

                // Assert
                Assert.True(wynik.Success, wynik.Komunikat);
                Assert.Equal(wiadomosc, wynik.Komunikat);
            }
            finally
            {
                if (Directory.Exists(katalogTymczasowy))
                {
                    Directory.Delete(katalogTymczasowy, true);
                }
            }
        }

        [Theory]
        [InlineData(20, true)]
        [InlineData(21, false)]
        public void WeryfikacjaDanychPoczatkowych_Losowy_Pojemnosc(int liczbaBajtow,bool oczekiwanyWynik)
        {
            // Arrange
            using var bitmap = new Bitmap(48, 4);

            var dane = new DanePoczatkowe(
                SciezkaDoPNG: "bitmapa_48x4.png",
                SciezkaDoZapisu: Path.Combine(
                    Path.GetTempPath(),
                    Guid.NewGuid().ToString()),
                Wiadomosc: new string('a', liczbaBajtow),
                Seed: "cos",
                Algorytm: RodzajAlgorytmu.Losowy,
                Proces: CoRobic.Ukryj);

            WeryfikacjaDanychSerwisy weryfikacjaDanych =new WeryfikacjaDanychSerwisy();

            // Act
            var wynik = weryfikacjaDanych.WeryfikacjaDanychPoczatkowych(bitmap, dane);

            // Assert
            Assert.Equal(oczekiwanyWynik, wynik.Success);

            if (!oczekiwanyWynik)
            {
                Assert.Equal(
                    "Obrazek jest za mały by ukryć wiadomość",
                    wynik.Komunikat);
            }
        }
        [Fact]
        public void WczytajObrazekPNG_GdyPlikNieIstnieje_RzucaBladOperacjiException()
        {
            // Arrange
            var serwis = new ObslugaPlikowSerwisy();
            string sciezka = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".png");

            // Act
            var wyjatek = Assert.Throws<BladOperacjiException>(
                () => serwis.WczytajObrazekPNG(sciezka));

            // Assert
            Assert.Equal("Nie można odczytać pliku.", wyjatek.Message);
            Assert.NotNull(wyjatek.InnerException);
        }
        [Fact]
        public void KontrolaUkrywaniaStandard_Ukrywanie_RaportujePostep()
        {
            // Arrange
            var kontrolaProcesu = new KontrolaProcesuUkrywaniaSerwis();
            using var bitmap = new Bitmap(64, 2);

            var dane = new DanePoczatkowe(
                SciezkaDoPNG: string.Empty,
                SciezkaDoZapisu: string.Empty,
                Wiadomosc: "A",
                Seed: string.Empty,
                Algorytm: RodzajAlgorytmu.Standard,
                Proces: CoRobic.Ukryj);

            var statusMock = new Mock<IProgress<string>>();
            var ktoryBitMock = new Mock<IProgress<string>>();

            var raporty = new DaneRaportowaniaPostepu(
                Status: statusMock.Object,
                KtoryBit: ktoryBitMock.Object);

            // 32 bity nagłówka + 1 bajt UTF-8 * 8 bitów
            const int max = 32 + 8;
             int krok = Math.Max(1, max / 100);

            // Act
            kontrolaProcesu.KontrolaUkrywaniaStandard(bitmap, dane, raporty);

            // Assert
            statusMock.Verify(
                x => x.Report("Ukrywam wiadomość"),
                Times.Once);

            ktoryBitMock.Verify(
                x => x.Report($"{max}/{max}"),
                Times.Once);

            ktoryBitMock.Verify(
                x => x.Report(It.IsAny<string>()),
                Times.Exactly((int)Math.Ceiling((double)max / krok)));
        }
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void SprawdzanieCzySciezkaNieJestPusta_NieprawidlowaSciezka_ZwracaPorazke(string? sciezka)
        {
            // Arrange
            var serwis = new WeryfikacjaDanychSerwisy();

            var dane = new DanePoczatkowe(
                SciezkaDoPNG: sciezka,
                SciezkaDoZapisu: "wynik.png",
                Wiadomosc: "Test",
                Seed: "123",
                Algorytm: RodzajAlgorytmu.Standard,
                Proces: CoRobic.Ukryj);

            // Act
            var wynik = serwis.SprawdzanieCzySciezkaNieJestPusta(dane);

            // Assert
            Assert.False(wynik.Success);
            Assert.Equal("Nie wybrano pliku PNG.", wynik.Komunikat);
        }
    }
}
