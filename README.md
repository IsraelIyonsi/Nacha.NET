# Nacha.NET

NACHA ACH file parser and writer for .NET. Fixed-width 94-character files in, a typed tree of file, batches, entries and addenda out, and back again byte for byte. Zero external dependencies.

ACH is still how payroll, direct debits, B2B collections and bank-to-bank transfers move in the United States, and the file format has not changed in decades: 94-character records, a control record after every batch, an entry hash that has to add up, and padding to a multiple of ten records. Most code that touches these files is a one-off script that works until the first bank rejects a file for a bad control total. This library is strict about the arithmetic, loud about anything it cannot account for, and exact about money.

What it gives you:

- Parse and write the full standard hierarchy: file header (1), batch header (5), entry detail (6), addenda (7), batch control (8), file control (9) and the all-nines block filler
- Input as `string`, `ReadOnlySpan<byte>` or `Stream`; LF, CRLF, or the records-only form with no line endings; a UTF-8 byte order mark is ignored
- Typed addenda: `PaymentRelatedAddenda` (05), `ChangeAddenda` (98, notification of change), `ReturnAddenda` (99, with reason code and description); other addenda types are kept verbatim as `RawAddenda`
- Enums that keep the raw code: `ServiceClassCode`, `TransactionCode`, `AddendaTypeCode` (an unknown code is preserved as an undefined value, never dropped), plus `StandardEntryClass` with the raw three-letter code always on the batch header
- Amounts are exact integer cents (`long AmountCents`) with a `decimal Amount` convenience; nothing is ever rounded, and amounts that do not fit ten digits are rejected on write
- Validation as independent rules, each returning a typed finding with a stable code and a location: entry/addenda counts, entry hash (per batch and rolled up to the file), total debit and credit, batch count, block count and filler, ABA routing check digit, addenda indicator, trace number ODFI prefix, batch control against batch header, service class against entry direction, prenote and zero-dollar amounts, addenda sequence numbers
- A writer that recomputes every control field (counts, entry hash, totals, block count) and emits the filler, so `Write(Parse(f))` equals `f` for any well-formed file
- Lookup tables with descriptions for common return reason codes (R01 to R85) and change codes (C01 to C69)
- Culture-invariant and ordinal throughout, no reflection, AOT compatible

## Install

```
dotnet add package Nacha.Net
```

## Quickstart

```csharp
using System;
using System.IO;
using Nacha;

// Parse. Throws NachaParseException with a record number on any structural problem.
NachaFile file = NachaParser.Parse(File.ReadAllText("payroll.ach"));

Console.WriteLine($"{file.Header.ImmediateOriginName} -> {file.Header.ImmediateDestinationName}");

foreach (Batch batch in file.Batches)
{
    Console.WriteLine($"{batch.Header.CompanyName} {batch.Header.StandardEntryClassCode} #{batch.Header.BatchNumber}");

    foreach (EntryDetail entry in batch.Entries)
    {
        Console.WriteLine(
            $"  {entry.TransactionCode} {entry.ReceivingDfiRoutingNumber} {entry.DfiAccountNumber} " +
            $"{entry.Amount,12:N2} {entry.IndividualName} trace {entry.TraceNumber}");

        foreach (Addenda addenda in entry.Addenda)
        {
            if (addenda is ReturnAddenda r)
            {
                Console.WriteLine($"    returned {r.ReturnReasonCode}: {r.Description}");
            }
        }
    }
}
```

### Validate

```csharp
// Never throws for bad content: structural failures come back as a single finding.
bool parsed = NachaParser.TryParse(text, out NachaFile? parsedFile, out ValidationReport report);

foreach (ValidationFinding finding in report.Findings)
{
    Console.WriteLine($"{finding.Code} batch={finding.BatchIndex} entry={finding.EntryIndex}: {finding.Message}");
}

// Or validate a file you already hold, including one you built yourself.
ValidationReport again = NachaValidator.Validate(file);
Console.WriteLine(again.IsValid);
```

`Parse` checks structure only (record length, record order, numeric fields, controls present). Control totals are rules, so a file with a wrong entry hash still parses and the mismatch is a finding you can read.

### Write and round-trip

```csharp
var header = new BatchHeader
{
    ServiceClassCode = ServiceClassCode.CreditsOnly,
    CompanyName = "ACME PAYROLL CO",
    CompanyIdentification = "1234567890",
    StandardEntryClassCode = "PPD",
    CompanyEntryDescription = "PAYROLL",
    EffectiveEntryDate = "261016",
    OriginatingDfiIdentification = "12345678",
    BatchNumber = 1,
};

var entry = new EntryDetail
{
    TransactionCode = TransactionCode.CheckingCredit,
    ReceivingDfiIdentification = "09100001",
    CheckDigit = '9',
    DfiAccountNumber = "11112222",
    AmountCents = 150000,
    IndividualIdentificationNumber = "EMP001",
    IndividualName = "JANE Q PUBLIC",
    TraceNumber = "123456780000001",
};

var fileHeader = new FileHeader
{
    ImmediateDestination = "091000019",
    ImmediateOrigin = "1234567890",
    FileCreationDate = "261015",
    FileCreationTime = "0930",
    ImmediateDestinationName = "FIRST NATIONAL BANK",
    ImmediateOriginName = "ACME PAYROLL CO",
};

// Controls, entry hash, block count and filler are computed for you.
var built = new NachaFile(fileHeader, new[] { new Batch(header, new[] { entry }) });
string text = NachaWriter.Write(built);

// Byte-exact round trip.
string roundTripped = NachaWriter.Write(NachaParser.Parse(text));
Console.WriteLine(roundTripped == text); // True
```

Writer options choose LF (default), CRLF, or no separator, and whether the last record is terminated. `WriteBytes` returns ASCII bytes. Alphanumeric fields are left-justified and space padded (case is never changed); numeric fields are right-justified and zero padded. A value that is too wide, not printable ASCII, or an amount over ten digits throws `NachaWriteException` naming the field.

### Reference data

```csharp
if (ReturnReasonCodes.TryGetDescription("R01", out string? why))
{
    Console.WriteLine(why); // Insufficient Funds
}

ChangeCodes.TryGetDescription("C02", out string? change); // Incorrect Routing Number
bool ok = AbaRoutingNumber.IsValid("091000019");          // true
```

## IAT is not supported yet

International ACH transactions use a different entry layout and seven mandatory addenda. This version does not decode them. A batch whose standard entry class is `IAT` throws `NachaParseException` ("IAT batches are not supported in this version") with code `IatNotSupported`, or surfaces as a finding from `TryParse`. It is never parsed as a standard entry. IAT support is planned for 0.2.

## Notes

- Reserved fields (batch control columns 73-79, file control reserved, addenda 98 reserved) are not preserved on parse; the writer emits them blank. NACHA requires them blank, so well-formed files are unaffected, but non-blank reserved data in malformed input is not byte-preserved.
- Dates are kept as the raw `YYMMDD` text; `NachaDate` converts them, mapping two-digit years to 2000-2099.
- The return reason and change code tables follow the Nacha Operating Rules as commonly published through 2025; check them against the current edition before relying on a description.

## License

MIT. Copyright (c) 2026 Israel Iyonsi.
