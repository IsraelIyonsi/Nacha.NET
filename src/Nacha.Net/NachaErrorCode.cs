namespace Nacha;

/// <summary>Stable code identifying a structural parse error or a validation finding.</summary>
public enum NachaErrorCode
{
    /// <summary>The input contained no records.</summary>
    EmptyInput,

    /// <summary>A record was not exactly 94 characters.</summary>
    RecordLength,

    /// <summary>A record contained a character outside printable ASCII.</summary>
    InvalidCharacter,

    /// <summary>The first character of a record is not a known record type.</summary>
    UnknownRecordType,

    /// <summary>A record appeared where its type is not allowed.</summary>
    RecordOutOfSequence,

    /// <summary>A numeric field contained non-digit characters.</summary>
    NonNumericField,

    /// <summary>A field held a value that is not allowed.</summary>
    InvalidFieldValue,

    /// <summary>A batch or file control record is missing.</summary>
    MissingControl,

    /// <summary>The file declares an unsupported record size, blocking factor or format code.</summary>
    UnsupportedFileFormat,

    /// <summary>An IAT batch was found; IAT is not supported in this version.</summary>
    IatNotSupported,

    /// <summary>The entry/addenda count does not match the control record.</summary>
    EntryAddendaCountMismatch,

    /// <summary>The entry hash does not match the control record.</summary>
    EntryHashMismatch,

    /// <summary>The total debit amount does not match the control record.</summary>
    TotalDebitMismatch,

    /// <summary>The total credit amount does not match the control record.</summary>
    TotalCreditMismatch,

    /// <summary>The batch count in the file control is wrong.</summary>
    BatchCountMismatch,

    /// <summary>The block count in the file control is wrong.</summary>
    BlockCountMismatch,

    /// <summary>The file is not padded with all-nines records to a multiple of the blocking factor.</summary>
    BlockPaddingMismatch,

    /// <summary>The ABA routing check digit is wrong.</summary>
    RoutingCheckDigitInvalid,

    /// <summary>The receiving DFI identification is not eight digits.</summary>
    RoutingNumberMalformed,

    /// <summary>The addenda record indicator disagrees with the presence of addenda.</summary>
    AddendaIndicatorMismatch,

    /// <summary>The trace number does not start with the batch ODFI identification.</summary>
    TraceOdfiMismatch,

    /// <summary>A batch control field disagrees with its batch header.</summary>
    BatchControlHeaderMismatch,

    /// <summary>The service class code disagrees with the entries in the batch.</summary>
    ServiceClassMismatch,

    /// <summary>A prenotification or zero-dollar entry has a non-zero amount.</summary>
    NonZeroAmountOnZeroEntry,

    /// <summary>An amount is negative or exceeds ten digits.</summary>
    AmountOutOfRange,

    /// <summary>The transaction code is not a known credit or debit code.</summary>
    UnknownTransactionCode,

    /// <summary>Addenda sequence numbers or the entry detail sequence number are inconsistent.</summary>
    AddendaSequenceMismatch,
}
