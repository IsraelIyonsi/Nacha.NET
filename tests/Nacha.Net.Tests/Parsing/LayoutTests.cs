using Nacha.Internal;
using Nacha.Tests.Support;

namespace Nacha.Tests.Parsing;

public class LayoutTests
{
    private static readonly Dictionary<string, Field[]> Map = new()
    {
        ["FileHeader"] = RecordLayout.FileHeader.All,
        ["BatchHeader"] = RecordLayout.BatchHeader.All,
        ["EntryDetail"] = RecordLayout.EntryDetail.All,
        ["PaymentRelated"] = RecordLayout.PaymentRelated.All,
        ["Change"] = RecordLayout.Change.All,
        ["Return"] = RecordLayout.Return.All,
        ["BatchControl"] = RecordLayout.BatchControl.All,
        ["FileControl"] = RecordLayout.FileControl.All,
    };

    public static IEnumerable<object[]> Layouts() => Map.Keys.Select(k => new object[] { k });

    [Theory]
    [MemberData(nameof(Layouts))]
    public void Fields_TileTheRecordWithNoGapsOrOverlaps(string name)
    {
        var position = 0;
        foreach (var field in Map[name].OrderBy(f => f.Start))
        {
            Assert.True(field.Start == position, $"{name}: {field.Name} starts at {field.Start}, expected {position}");
            Assert.True(field.Length > 0);
            position = field.End;
        }

        Assert.Equal(94, position);
    }

    [Fact]
    public void Constants_MatchTheSpec()
    {
        Assert.Equal(94, RecordLayout.RecordLength);
        Assert.Equal(10, RecordLayout.BlockingFactor);
        Assert.Equal(9_999_999_999L, RecordLayout.EntryDetail.Amount.MaxValue);
        Assert.Equal(999_999_999_999L, RecordLayout.BatchControl.TotalDebit.MaxValue);
        Assert.Equal(999_999_999_999L, RecordLayout.FileControl.TotalCredit.MaxValue);
        Assert.Equal(9_999_999_999L, RecordLayout.BatchControl.EntryHash.MaxValue);
        Assert.Equal(10_000_000_000L, ControlMath.EntryHashModulus);
        Assert.Equal(999_999L, RecordLayout.BatchControl.EntryAddendaCount.MaxValue);
        Assert.Equal(99_999_999L, RecordLayout.FileControl.EntryAddendaCount.MaxValue);
    }

    [Fact]
    public void IndependentBuilders_ProduceExact94CharRecords()
    {
        var records = new[]
        {
            Ach.FileHeader(),
            Ach.BatchHeader(),
            Ach.Entry(22, "09100001", "1", 1, "I", "N", 0, "123456780000001"),
            Ach.Addenda05("x", 1, 1),
            Ach.Addenda98("123456780000001", "09100001", "C01", "d", "091000010000001"),
            Ach.Addenda99("R01", "123456780000001", "09100001", "i", "091000010000001"),
            Ach.BatchControl(220, 1, 1, 0, 1, "1", "12345678", 1),
            Ach.FileControl(1, 1, 1, 1, 0, 1),
            Ach.Filler(),
        };

        Assert.All(records, r => Assert.Equal(94, r.Length));
    }

    [Fact]
    public void Fixtures_AreAll94CharRecords_AndMultiplesOfTen()
    {
        foreach (var fixture in Fixtures.AllFiles)
        {
            var lines = Ach.Lines(Fixtures.Read(fixture));

            Assert.All(lines, l => Assert.Equal(94, l.Length));
            Assert.Equal(0, lines.Length % 10);
            Assert.All(lines, l => Assert.All(l, c => Assert.InRange(c, ' ', '~')));
        }
    }

    [Fact]
    public void GoldenRecords_AreExactLiterals()
    {
        var lines = Ach.Lines(Fixtures.Read("ppd-credits.ach"));

        Assert.Equal("101 091000019" + "1234567890" + "2610150930A094101" + "FIRST NATIONAL BANK    " + "ACME PAYROLL CO        " + "REF00001", lines[0]);
        Assert.Equal("5220ACME PAYROLL CO                     1234567890PPDPAYROLL         261016   1123456780000001", lines[1]);
        Assert.Equal("62209100001911112222         0000150000EMP001         JANE Q PUBLIC           0123456780000001", lines[2]);
        Assert.Equal("822000000400123401560000000000000000004350491234567890                         123456780000001", lines[6]);
        Assert.Equal("9000001000001000000040012340156000000000000000000435049                                       ", lines[7]);
        Assert.Equal(new string('9', 94), lines[8]);
    }
}
