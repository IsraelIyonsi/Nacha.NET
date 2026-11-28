using System.Globalization;
using Nacha.Tests.Support;

namespace Nacha.Tests.Culture;

public class CultureTests
{
    public static IEnumerable<object[]> Cultures()
    {
        foreach (var name in new[] { "", "tr-TR", "de-DE", "fr-FR", "ar-SA", "th-TH", "fa-IR" })
        {
            yield return new object[] { name };
        }
    }

    private static T WithCulture<T>(string name, Func<T> action)
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUi = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo culture;
            try
            {
                culture = CultureInfo.GetCultureInfo(name);
            }
            catch (CultureNotFoundException)
            {
                culture = CultureInfo.InvariantCulture;
            }

            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
            return action();
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUi;
        }
    }

    [Theory]
    [MemberData(nameof(Cultures))]
    public void ParseAndWrite_AreCultureInvariant(string culture)
    {
        foreach (var fixture in Fixtures.AllFiles)
        {
            var text = Fixtures.Read(fixture);

            var written = WithCulture(culture, () => NachaWriter.Write(NachaParser.Parse(text)));

            Assert.Equal(text, written);
        }
    }

    [Theory]
    [MemberData(nameof(Cultures))]
    public void TurkishDottedAndDotlessI_AreNotCaseFolded(string culture)
    {
        var entry = Make.Entry("09100001", 100) with { IndividualName = "istanbul IZMIR ii II" };
        var file = Make.SingleBatchFile(new[] { entry });

        var parsed = WithCulture(culture, () => NachaParser.Parse(NachaWriter.Write(file)));

        Assert.Equal("istanbul IZMIR ii II", parsed.Batches[0].Entries[0].IndividualName);
    }

    [Theory]
    [MemberData(nameof(Cultures))]
    public void AmountAndDates_AreInvariant(string culture)
    {
        var result = WithCulture(culture, () =>
        {
            var file = NachaParser.Parse(Fixtures.Read("ppd-credits.ach"));
            var ok = NachaDate.TryParse(file.Header.FileCreationDate, out var date);
            return (file.Batches[0].Entries[1].Amount, ok, NachaDate.ToYymmdd(date), date, file.Control.TotalCredit, NachaAmount.ToDecimal(1));
        });

        Assert.Equal(2750.50m, result.Amount);
        Assert.True(result.ok);
        Assert.Equal("261015", result.Item3);
        Assert.Equal(new DateOnly(2026, 10, 15), result.date);
        Assert.Equal(4350.49m, result.TotalCredit);
        Assert.Equal(0.01m, result.Item6);
    }

    [Theory]
    [MemberData(nameof(Cultures))]
    public void ReferenceLookups_AreOrdinal(string culture)
    {
        var results = WithCulture(culture, () => new[]
        {
            ReturnReasonCodes.TryGetDescription("r01", out _),
            ReturnReasonCodes.TryGetDescription("R01", out _),
            ChangeCodes.TryGetDescription("c01", out _),
            StandardEntryClasses.FromCode("iat") == StandardEntryClass.Other,
            StandardEntryClasses.FromCode("IAT") == StandardEntryClass.Iat,
        });

        Assert.All(results, Assert.True);
    }

    [Theory]
    [MemberData(nameof(Cultures))]
    public void ErrorMessages_AreCultureInvariant(string culture)
    {
        var text = Ach.Tamper(Fixtures.Read("ppd-credits.ach"), 2, 29, "00001A0000");

        var message = WithCulture(culture, () => Assert.Throws<NachaParseException>(() => NachaParser.Parse(text)).Message);

        Assert.Equal("Field must be digits only, found '00001A0000' (record 3, field Amount)", message);
    }

    [Fact]
    public void NumbersInWrittenRecords_AreAsciiDigits_UnderArabicCulture()
    {
        var file = Make.SingleBatchFile(new[] { Make.Entry("09100001", 123456) });

        var text = WithCulture("ar-SA", () => NachaWriter.Write(file));

        Assert.All(text, c => Assert.True(c < 0x80));
        Assert.Contains("0000123456", text, StringComparison.Ordinal);
    }
}
