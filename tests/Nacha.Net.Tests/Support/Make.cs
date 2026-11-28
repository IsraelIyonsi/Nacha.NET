namespace Nacha.Tests.Support;

internal static class Make
{
    public const string Odfi = "12345678";

    public static EntryDetail Entry(string routing8, long cents = 100, TransactionCode code = TransactionCode.CheckingCredit, int sequence = 1, string odfi = Odfi, params Addenda[] addenda) =>
        new()
        {
            TransactionCode = code,
            ReceivingDfiIdentification = routing8,
            CheckDigit = (char)('0' + Ach.CheckDigit(routing8)),
            DfiAccountNumber = "ACCT" + sequence,
            AmountCents = cents,
            IndividualIdentificationNumber = "ID" + sequence,
            IndividualName = "NAME " + sequence,
            TraceNumber = odfi + Ach.N(sequence, 7),
            Addenda = addenda,
        };

    public static BatchHeader Header(int number = 1, ServiceClassCode service = ServiceClassCode.MixedDebitsAndCredits, string odfi = Odfi, string sec = "PPD") =>
        new()
        {
            ServiceClassCode = service,
            CompanyName = "ACME",
            CompanyIdentification = "1234567890",
            StandardEntryClassCode = sec,
            CompanyEntryDescription = "PAYROLL",
            EffectiveEntryDate = "261016",
            OriginatingDfiIdentification = odfi,
            BatchNumber = number,
        };

    public static FileHeader FileHeader() =>
        new()
        {
            ImmediateDestination = "091000019",
            ImmediateOrigin = "1234567890",
            FileCreationDate = "261015",
            FileCreationTime = "0930",
            ImmediateDestinationName = "BANK",
            ImmediateOriginName = "ACME",
        };

    public static Batch Batch(IEnumerable<EntryDetail> entries, int number = 1, ServiceClassCode service = ServiceClassCode.MixedDebitsAndCredits) =>
        new(Header(number, service), entries);

    public static NachaFile File(params Batch[] batches) => new(FileHeader(), batches);

    public static NachaFile SingleBatchFile(IEnumerable<EntryDetail> entries) => File(Batch(entries));

    public static IEnumerable<EntryDetail> Repeat(string routing8, int count, long cents = 100, TransactionCode code = TransactionCode.CheckingCredit) =>
        Enumerable.Range(1, count).Select(i => Entry(routing8, cents, code, i));
}
