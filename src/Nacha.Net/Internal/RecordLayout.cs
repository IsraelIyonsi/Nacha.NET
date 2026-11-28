namespace Nacha.Internal;

internal static class RecordLayout
{
    public const int RecordLength = 94;
    public const int BlockingFactor = 10;
    public const int DecimalBase = 10;
    public const int CentsPerUnit = 100;
    public const char FillerChar = '9';
    public const char PadChar = ' ';
    public const char ZeroChar = '0';
    public const char FirstPrintable = ' ';
    public const char LastPrintable = '~';
    public const int FileRecordSize = 94;
    public const int FileFormatCode = 1;
    public const char FileHeaderType = '1';
    public const char BatchHeaderType = '5';
    public const char EntryDetailType = '6';
    public const char AddendaType = '7';
    public const char BatchControlType = '8';
    public const char FileControlType = '9';
    public const int TypeCodePaymentRelated = 5;
    public const int TypeCodeNotificationOfChange = 98;
    public const int TypeCodeReturn = 99;
    public const char AddendaIndicatorYes = '1';
    public const char AddendaIndicatorNo = '0';
    public const int DefaultPriorityCode = 1;
    public const char DefaultFileIdModifier = 'A';
    public const char DefaultOriginatorStatus = '1';
    public const string DefaultStandardEntryClass = "PPD";

    public static readonly Field RecordType = new(0, 1, "Record Type Code");

    public static class FileHeader
    {
        public static readonly Field PriorityCode = new(1, 2, "Priority Code");
        public static readonly Field ImmediateDestination = new(3, 10, "Immediate Destination");
        public static readonly Field ImmediateOrigin = new(13, 10, "Immediate Origin");
        public static readonly Field CreationDate = new(23, 6, "File Creation Date");
        public static readonly Field CreationTime = new(29, 4, "File Creation Time");
        public static readonly Field IdModifier = new(33, 1, "File ID Modifier");
        public static readonly Field RecordSize = new(34, 3, "Record Size");
        public static readonly Field BlockingFactor = new(37, 2, "Blocking Factor");
        public static readonly Field FormatCode = new(39, 1, "Format Code");
        public static readonly Field DestinationName = new(40, 23, "Immediate Destination Name");
        public static readonly Field OriginName = new(63, 23, "Immediate Origin Name");
        public static readonly Field ReferenceCode = new(86, 8, "Reference Code");

        public static readonly Field[] All =
        {
            RecordType, PriorityCode, ImmediateDestination, ImmediateOrigin, CreationDate, CreationTime, IdModifier,
            RecordSize, BlockingFactor, FormatCode, DestinationName, OriginName, ReferenceCode,
        };
    }

    public static class BatchHeader
    {
        public static readonly Field ServiceClassCode = new(1, 3, "Service Class Code");
        public static readonly Field CompanyName = new(4, 16, "Company Name");
        public static readonly Field CompanyDiscretionaryData = new(20, 20, "Company Discretionary Data");
        public static readonly Field CompanyIdentification = new(40, 10, "Company Identification");
        public static readonly Field StandardEntryClass = new(50, 3, "Standard Entry Class Code");
        public static readonly Field CompanyEntryDescription = new(53, 10, "Company Entry Description");
        public static readonly Field CompanyDescriptiveDate = new(63, 6, "Company Descriptive Date");
        public static readonly Field EffectiveEntryDate = new(69, 6, "Effective Entry Date");
        public static readonly Field SettlementDate = new(75, 3, "Settlement Date");
        public static readonly Field OriginatorStatusCode = new(78, 1, "Originator Status Code");
        public static readonly Field OriginatingDfi = new(79, 8, "Originating DFI Identification");
        public static readonly Field BatchNumber = new(87, 7, "Batch Number");

        public static readonly Field[] All =
        {
            RecordType, ServiceClassCode, CompanyName, CompanyDiscretionaryData, CompanyIdentification,
            StandardEntryClass, CompanyEntryDescription, CompanyDescriptiveDate, EffectiveEntryDate,
            SettlementDate, OriginatorStatusCode, OriginatingDfi, BatchNumber,
        };
    }

    public static class EntryDetail
    {
        public static readonly Field TransactionCode = new(1, 2, "Transaction Code");
        public static readonly Field ReceivingDfi = new(3, 8, "Receiving DFI Identification");
        public static readonly Field CheckDigit = new(11, 1, "Check Digit");
        public static readonly Field DfiAccountNumber = new(12, 17, "DFI Account Number");
        public static readonly Field Amount = new(29, 10, "Amount");
        public static readonly Field IndividualIdentification = new(39, 15, "Individual Identification Number");
        public static readonly Field IndividualName = new(54, 22, "Individual Name");
        public static readonly Field DiscretionaryData = new(76, 2, "Discretionary Data");
        public static readonly Field AddendaIndicator = new(78, 1, "Addenda Record Indicator");
        public static readonly Field TraceNumber = new(79, 15, "Trace Number");

        public static readonly Field[] All =
        {
            RecordType, TransactionCode, ReceivingDfi, CheckDigit, DfiAccountNumber, Amount,
            IndividualIdentification, IndividualName, DiscretionaryData, AddendaIndicator, TraceNumber,
        };
    }

    public static class Addenda
    {
        public static readonly Field TypeCode = new(1, 2, "Addenda Type Code");
        public static readonly Field Body = new(3, 91, "Addenda Body");
    }

    public static class PaymentRelated
    {
        public static readonly Field Information = new(3, 80, "Payment Related Information");
        public static readonly Field SequenceNumber = new(83, 4, "Addenda Sequence Number");
        public static readonly Field EntryDetailSequence = new(87, 7, "Entry Detail Sequence Number");

        public static readonly Field[] All =
        {
            RecordType, Addenda.TypeCode, Information, SequenceNumber, EntryDetailSequence,
        };
    }

    public static class Change
    {
        public static readonly Field OriginalTrace = new(3, 15, "Original Entry Trace Number");
        public static readonly Field Reserved1 = new(18, 6, "Reserved");
        public static readonly Field OriginalRdfi = new(24, 8, "Original Receiving DFI Identification");
        public static readonly Field ChangeCode = new(32, 3, "Change Code");
        public static readonly Field CorrectedData = new(35, 29, "Corrected Data");
        public static readonly Field Reserved2 = new(64, 15, "Reserved");
        public static readonly Field TraceNumber = new(79, 15, "Trace Number");

        public static readonly Field[] All =
        {
            RecordType, Addenda.TypeCode, OriginalTrace, Reserved1, OriginalRdfi, ChangeCode, CorrectedData,
            Reserved2, TraceNumber,
        };
    }

    public static class Return
    {
        public static readonly Field ReasonCode = new(3, 3, "Return Reason Code");
        public static readonly Field OriginalTrace = new(6, 15, "Original Entry Trace Number");
        public static readonly Field DateOfDeath = new(21, 6, "Date of Death");
        public static readonly Field OriginalRdfi = new(27, 8, "Original Receiving DFI Identification");
        public static readonly Field AddendaInformation = new(35, 44, "Addenda Information");
        public static readonly Field TraceNumber = new(79, 15, "Trace Number");

        public static readonly Field[] All =
        {
            RecordType, Addenda.TypeCode, ReasonCode, OriginalTrace, DateOfDeath, OriginalRdfi, AddendaInformation,
            TraceNumber,
        };
    }

    public static class BatchControl
    {
        public static readonly Field ServiceClassCode = new(1, 3, "Service Class Code");
        public static readonly Field EntryAddendaCount = new(4, 6, "Entry/Addenda Count");
        public static readonly Field EntryHash = new(10, 10, "Entry Hash");
        public static readonly Field TotalDebit = new(20, 12, "Total Debit Entry Dollar Amount");
        public static readonly Field TotalCredit = new(32, 12, "Total Credit Entry Dollar Amount");
        public static readonly Field CompanyIdentification = new(44, 10, "Company Identification");
        public static readonly Field MessageAuthenticationCode = new(54, 19, "Message Authentication Code");
        public static readonly Field Reserved = new(73, 6, "Reserved");
        public static readonly Field OriginatingDfi = new(79, 8, "Originating DFI Identification");
        public static readonly Field BatchNumber = new(87, 7, "Batch Number");

        public static readonly Field[] All =
        {
            RecordType, ServiceClassCode, EntryAddendaCount, EntryHash, TotalDebit, TotalCredit,
            CompanyIdentification, MessageAuthenticationCode, Reserved, OriginatingDfi, BatchNumber,
        };
    }

    public static class FileControl
    {
        public static readonly Field BatchCount = new(1, 6, "Batch Count");
        public static readonly Field BlockCount = new(7, 6, "Block Count");
        public static readonly Field EntryAddendaCount = new(13, 8, "Entry/Addenda Count");
        public static readonly Field EntryHash = new(21, 10, "Entry Hash");
        public static readonly Field TotalDebit = new(31, 12, "Total Debit Entry Dollar Amount");
        public static readonly Field TotalCredit = new(43, 12, "Total Credit Entry Dollar Amount");
        public static readonly Field Reserved = new(55, 39, "Reserved");

        public static readonly Field[] All =
        {
            RecordType, BatchCount, BlockCount, EntryAddendaCount, EntryHash, TotalDebit, TotalCredit, Reserved,
        };
    }
}
