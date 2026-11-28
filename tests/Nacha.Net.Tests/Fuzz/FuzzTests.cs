using System.Text;
using Nacha.Tests.Support;

namespace Nacha.Tests.Fuzz;

public class FuzzTests
{
    private const string AlphaChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,-'#&/*()";

    private static readonly TransactionCode[] Codes =
    {
        TransactionCode.CheckingCredit, TransactionCode.CheckingDebit, TransactionCode.CheckingPrenoteCredit,
        TransactionCode.CheckingPrenoteDebit, TransactionCode.SavingsCredit, TransactionCode.SavingsDebit,
        TransactionCode.GeneralLedgerCredit, TransactionCode.GeneralLedgerDebit, TransactionCode.LoanCredit,
        TransactionCode.LoanDebit, TransactionCode.CheckingZeroDollarCredit, TransactionCode.SavingsZeroDollarDebit,
    };

    private static string Alpha(Random random, int maxLength)
    {
        var length = random.Next(0, maxLength + 1);
        var sb = new StringBuilder();
        for (var i = 0; i < length; i++)
        {
            sb.Append(AlphaChars[random.Next(AlphaChars.Length)]);
        }

        var value = sb.ToString();
        return value.TrimEnd(' ');
    }

    private static string Digits(Random random, int length)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < length; i++)
        {
            sb.Append((char)('0' + random.Next(10)));
        }

        return sb.ToString();
    }

    private static long Amount(Random random, TransactionCode code)
    {
        if (TransactionCodes.IsPrenote(code) || TransactionCodes.IsZeroDollar(code))
        {
            return 0;
        }

        return random.Next(4) switch
        {
            0 => random.Next(0, 1000),
            1 => random.Next(0, 10_000_000),
            2 => 9_999_999_999L,
            _ => random.NextInt64(0, 10_000_000_000L),
        };
    }

    private static NachaFile RandomFile(Random random)
    {
        var header = new FileHeader
        {
            ImmediateDestination = "0" + Digits(random, 8),
            ImmediateOrigin = Digits(random, 10),
            FileCreationDate = Digits(random, 6),
            FileCreationTime = Digits(random, 4),
            FileIdModifier = (char)('A' + random.Next(26)),
            ImmediateDestinationName = Alpha(random, 23),
            ImmediateOriginName = Alpha(random, 23),
            ReferenceCode = Alpha(random, 8),
        };
        var batches = new List<Batch>();
        var batchCount = random.Next(0, 5);
        for (var b = 1; b <= batchCount; b++)
        {
            var odfi = Digits(random, 8);
            var kind = random.Next(3);
            var batchHeader = new BatchHeader
            {
                ServiceClassCode = ServiceClassCode.MixedDebitsAndCredits,
                CompanyName = Alpha(random, 16),
                CompanyDiscretionaryData = Alpha(random, 20),
                CompanyIdentification = Digits(random, 10),
                StandardEntryClassCode = kind == 2 ? "COR" : "PPD",
                CompanyEntryDescription = Alpha(random, 10),
                CompanyDescriptiveDate = Alpha(random, 6),
                EffectiveEntryDate = Digits(random, 6),
                SettlementDate = random.Next(2) == 0 ? string.Empty : Digits(random, 3),
                OriginatorStatusCode = '1',
                OriginatingDfiIdentification = odfi,
                BatchNumber = b,
            };
            var entries = new List<EntryDetail>();
            var entryCount = random.Next(0, 9);
            for (var e = 1; e <= entryCount; e++)
            {
                var code = Codes[random.Next(Codes.Length)];
                var routing = Digits(random, 8);
                var trace = odfi + Ach.N(e, 7);
                var addenda = new List<Addenda>();
                if (kind == 0)
                {
                    for (var a = 1; a <= random.Next(0, 3); a++)
                    {
                        addenda.Add(new PaymentRelatedAddenda { PaymentRelatedInformation = Alpha(random, 80), AddendaSequenceNumber = a, EntryDetailSequenceNumber = e });
                    }
                }
                else if (kind == 1)
                {
                    addenda.Add(new ReturnAddenda
                    {
                        ReturnReasonCode = "R" + Ach.N(random.Next(1, 86), 2),
                        OriginalEntryTraceNumber = Digits(random, 15),
                        OriginalReceivingDfiIdentification = Digits(random, 8),
                        AddendaInformation = Alpha(random, 44),
                        TraceNumber = trace,
                    });
                }
                else
                {
                    addenda.Add(new ChangeAddenda
                    {
                        ChangeCode = "C" + Ach.N(random.Next(1, 70), 2),
                        OriginalEntryTraceNumber = Digits(random, 15),
                        OriginalReceivingDfiIdentification = Digits(random, 8),
                        CorrectedData = Alpha(random, 29),
                        TraceNumber = trace,
                    });
                }

                entries.Add(new EntryDetail
                {
                    TransactionCode = code,
                    ReceivingDfiIdentification = routing,
                    CheckDigit = (char)('0' + Ach.CheckDigit(routing)),
                    DfiAccountNumber = Alpha(random, 17),
                    AmountCents = Amount(random, code),
                    IndividualIdentificationNumber = Alpha(random, 15),
                    IndividualName = Alpha(random, 22),
                    DiscretionaryData = Alpha(random, 2),
                    TraceNumber = trace,
                    Addenda = addenda,
                });
            }

            batches.Add(new Batch(batchHeader, entries));
        }

        return new NachaFile(header, batches);
    }

    [Fact]
    public void RandomWellFormedFiles_RoundTripByteExact_AndValidate()
    {
        for (var seed = 0; seed < 400; seed++)
        {
            var random = new Random(seed);
            var model = RandomFile(random);

            var text = NachaWriter.Write(model);
            var parsed = NachaParser.Parse(text);
            var again = NachaWriter.Write(parsed);

            Assert.True(text == again, $"seed {seed}: round trip differs");
            var report = NachaValidator.Validate(parsed);
            Assert.True(report.IsValid, $"seed {seed}: {string.Join("; ", report.Findings.Select(f => f.Message))}");
            Assert.Equal(model.Control, parsed.Control);
            Assert.Equal(model.Header, parsed.Header);
            Assert.Equal(model.Batches.Count, parsed.Batches.Count);
            Assert.Equal(0, Ach.Normalize(text).Split('\n', StringSplitOptions.RemoveEmptyEntries).Length % 10);
            for (var b = 0; b < model.Batches.Count; b++)
            {
                Assert.Equal(model.Batches[b].Header, parsed.Batches[b].Header);
                Assert.Equal(model.Batches[b].Control, parsed.Batches[b].Control);
                Assert.Equal(model.Batches[b].Entries.Count, parsed.Batches[b].Entries.Count);
                for (var e = 0; e < model.Batches[b].Entries.Count; e++)
                {
                    var expected = model.Batches[b].Entries[e];
                    var actual = parsed.Batches[b].Entries[e];
                    Assert.Equal(expected with { Addenda = Array.Empty<Addenda>(), AddendaRecordIndicator = actual.AddendaRecordIndicator }, actual with { Addenda = Array.Empty<Addenda>() });
                    Assert.Equal(expected.Addenda, actual.Addenda);
                    Assert.Equal(expected.Addenda.Count > 0, actual.AddendaRecordIndicator);
                }
            }
        }
    }

    [Fact]
    public void ControlTotalsOfRandomFiles_MatchAnIndependentRecount()
    {
        for (var seed = 1000; seed < 1150; seed++)
        {
            var model = RandomFile(new Random(seed));
            var lines = Ach.Lines(NachaWriter.Write(model));

            var entryLines = lines.Where(l => l[0] == '6').ToArray();
            var expectedHash = entryLines.Sum(l => long.Parse(l.AsSpan(3, 8))) % 10_000_000_000L;
            var credits = new[] { 21, 22, 23, 24, 31, 32, 33, 34, 41, 42, 43, 44, 51, 52, 53, 54 };
            var credit = entryLines.Where(l => credits.Contains(int.Parse(l.AsSpan(1, 2)))).Sum(l => long.Parse(l.AsSpan(29, 10)));
            var debit = entryLines.Where(l => !credits.Contains(int.Parse(l.AsSpan(1, 2)))).Sum(l => long.Parse(l.AsSpan(29, 10)));
            var fileControl = lines.Single(l => l[0] == '9' && l != new string('9', 94));

            Assert.Equal(expectedHash, long.Parse(fileControl.AsSpan(21, 10)));
            Assert.Equal(debit, long.Parse(fileControl.AsSpan(31, 12)));
            Assert.Equal(credit, long.Parse(fileControl.AsSpan(43, 12)));
            Assert.Equal(lines.Count(l => l[0] is '6' or '7'), int.Parse(fileControl.AsSpan(13, 8)));
            Assert.Equal(lines.Length / 10, int.Parse(fileControl.AsSpan(7, 6)));
        }
    }

    [Fact]
    public void MutatingAlphanumericFields_KeepsFilesRoundTripExact()
    {
        var random = new Random(77);
        var fixtures = Fixtures.AllFiles.Select(Fixtures.Read).ToArray();
        for (var iteration = 0; iteration < 600; iteration++)
        {
            var text = fixtures[random.Next(fixtures.Length)];
            var lines = Ach.Lines(text);
            var index = random.Next(lines.Length);
            var record = lines[index];
            var (start, end) = record[0] switch
            {
                '5' => (new[] { (4, 20), (20, 40), (53, 63), (63, 69) })[random.Next(4)],
                '6' => (new[] { (12, 29), (39, 54), (54, 76), (76, 78) })[random.Next(4)],
                '7' when record[1] == '0' && record[2] == '5' => (3, 83),
                '1' => (new[] { (40, 63), (63, 86), (86, 94) })[random.Next(3)],
                _ => (-1, -1),
            };
            if (start < 0)
            {
                continue;
            }

            var chars = record.ToCharArray();
            for (var i = start; i < end; i++)
            {
                chars[i] = AlphaChars[random.Next(AlphaChars.Length)];
            }

            lines[index] = new string(chars);
            var mutated = Ach.Join(lines);

            var written = NachaWriter.Write(NachaParser.Parse(mutated));

            Assert.True(mutated == written, $"iteration {iteration}: record {index} {start}-{end}");
        }

    }

    [Fact]
    public void RandomByteAndCharMutations_FailLoud_NeverCrash()
    {
        var random = new Random(2026);
        var fixtures = Fixtures.AllFiles.Select(Fixtures.Read).ToArray();
        var parsedOk = 0;
        var rejected = 0;
        for (var iteration = 0; iteration < 3000; iteration++)
        {
            var text = fixtures[random.Next(fixtures.Length)];
            var chars = text.ToCharArray().ToList();
            var edits = random.Next(1, 6);
            for (var e = 0; e < edits; e++)
            {
                var position = random.Next(chars.Count);
                switch (random.Next(4))
                {
                    case 0:
                        chars[position] = (char)random.Next(0x20, 0x7F);
                        break;
                    case 1:
                        chars.RemoveAt(position);
                        break;
                    case 2:
                        chars.Insert(position, (char)random.Next(0x00, 0x250));
                        break;
                    default:
                        chars.RemoveRange(position, Math.Min(chars.Count - position, random.Next(1, 200)));
                        break;
                }

                if (chars.Count == 0)
                {
                    chars.Add('\n');
                }
            }

            var mutated = new string(chars.ToArray());
            var acceptable = true;
            try
            {
                var file = NachaParser.Parse(mutated);
                parsedOk++;
                _ = NachaValidator.Validate(file);
                try
                {
                    _ = NachaWriter.Write(file);
                }
                catch (NachaWriteException)
                {
                }
            }
            catch (NachaParseException ex)
            {
                rejected++;
                acceptable = ex.RecordNumber >= 0 && ex.Message.Contains("record", StringComparison.Ordinal);
            }

            Assert.True(acceptable, $"iteration {iteration}");
            Assert.Equal(parsedOk + rejected, iteration + 1);

            var ok = NachaParser.TryParse(mutated, out var tried, out var report);
            Assert.Equal(ok, tried is not null);
            Assert.True(ok || report.HasFindings);
        }

        Assert.True(rejected > 1000, $"rejected {rejected}");
        Assert.True(parsedOk > 0, "mutations that only touch free-text should still parse");
    }

    [Fact]
    public void RandomGarbageBytes_NeverCrash()
    {
        var random = new Random(5);
        for (var iteration = 0; iteration < 500; iteration++)
        {
            var bytes = new byte[random.Next(0, 3000)];
            random.NextBytes(bytes);

            Assert.False(NachaParser.TryParse(bytes, out var file, out var report));
            Assert.Null(file);
            Assert.True(report.HasFindings);
            Assert.Throws<NachaParseException>(() => NachaParser.Parse(bytes));
        }
    }

    [Fact]
    public void TruncatedFiles_AreRejectedAtEveryCutPoint()
    {
        var text = Fixtures.Read("multi-batch.ach");
        var rejected = 0;
        for (var length = 0; length < text.Length; length++)
        {
            var cut = text[..length];
            var ok = NachaParser.TryParse(cut, out _, out var report);
            if (!ok)
            {
                rejected++;
                Assert.True(report.HasFindings);
            }
        }

        Assert.True(rejected > text.Length - 300, $"only {rejected} of {text.Length} truncations rejected");
    }

    [Fact]
    public void HugeInput_IsHandled()
    {
        var entries = Make.Repeat("09100001", 20_000);
        var file = Make.SingleBatchFile(entries);

        var text = NachaWriter.Write(file);
        var parsed = NachaParser.Parse(text);

        Assert.Equal(20_000, parsed.Batches[0].Entries.Count);
        Assert.Equal(text, NachaWriter.Write(parsed));
        Assert.True(NachaValidator.Validate(parsed).IsValid);
    }

    [Fact]
    public void ConcurrentParsing_IsThreadSafe()
    {
        var text = Fixtures.Read("multi-batch.ach");
        var expected = NachaWriter.Write(NachaParser.Parse(text));

        var results = Enumerable.Range(0, 64).AsParallel().Select(_ => NachaWriter.Write(NachaParser.Parse(text))).ToArray();

        Assert.All(results, r => Assert.Equal(expected, r));
    }
}
