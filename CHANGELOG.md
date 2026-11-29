# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## 0.2.0

### Added

- .NET 10 support: the package now multi-targets `net8.0` and `net10.0`. Existing .NET 8 consumers are unaffected.

## 0.1.0

### Added

- NACHA parser for the standard 94-character format: file header, batch header, entry detail, addenda, batch control, file control, and all-nines block filler
- Input from `string`, `ReadOnlySpan<byte>` and `Stream`; LF, CRLF and records-only layouts; UTF-8 byte order mark ignored
- Strict `NachaParser.Parse` that throws `NachaParseException` with a code, record number and field name, and a report-style `NachaParser.TryParse` that never throws for bad content
- Immutable object model: `NachaFile`, `Batch`, `EntryDetail`, and typed addenda `PaymentRelatedAddenda` (05), `ChangeAddenda` (98), `ReturnAddenda` (99), plus `RawAddenda` for other types
- Enums that preserve the raw code: `ServiceClassCode`, `TransactionCode`, `StandardEntryClass`, `AddendaTypeCode`
- Exact money: `long AmountCents` with a `decimal Amount` convenience, `NachaAmount` conversions that never round
- Validation rules with typed, located findings: entry/addenda counts, entry hash (batch and file roll-up), total debit and credit, batch count, block count, block padding, ABA routing check digit, addenda indicator, trace ODFI prefix, batch control against header, service class against entry direction, prenote and zero-dollar amounts, amount range, transaction code, addenda sequence
- `NachaWriter.Write` and `WriteBytes` that recompute every control field, apply field justification, emit block filler, and round-trip well-formed files byte for byte
- `ReturnReasonCodes` (R01 to R85) and `ChangeCodes` (C01 to C69) lookup tables, `AbaRoutingNumber`, `NachaDate`
- `NachaAmount.FromDecimal` now range-checks before multiplying so it throws only `ArgumentOutOfRangeException` (never `OverflowException`); return and change code descriptions aligned to published Nacha wording (R12, R17, R51, R52, C14, C64)
- Culture-invariant, ordinal, AOT-compatible, zero dependencies

### Not supported

- IAT batches throw `NachaParseException` ("IAT batches are not supported in this version"); planned for 0.2
