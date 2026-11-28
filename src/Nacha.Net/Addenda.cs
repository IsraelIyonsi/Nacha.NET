namespace Nacha;

/// <summary>Base type of addenda records (type 7). Use the typed subclasses for 05, 98 and 99.</summary>
public abstract record Addenda
{
    private protected Addenda(AddendaTypeCode typeCode)
    {
        TypeCode = typeCode;
    }

    /// <summary>The addenda type code; the numeric value is the raw two-digit code.</summary>
    public AddendaTypeCode TypeCode { get; }
}

/// <summary>Payment-related addenda (05).</summary>
public sealed record PaymentRelatedAddenda : Addenda
{
    /// <summary>Creates an empty 05 addenda.</summary>
    public PaymentRelatedAddenda()
        : base(AddendaTypeCode.PaymentRelated)
    {
    }

    /// <summary>Free-form payment related information, up to 80 characters.</summary>
    public string PaymentRelatedInformation { get; init; } = string.Empty;

    /// <summary>Sequence of this addenda within the entry, starting at 1.</summary>
    public int AddendaSequenceNumber { get; init; } = 1;

    /// <summary>The last seven digits of the owning entry trace number.</summary>
    public int EntryDetailSequenceNumber { get; init; }
}

/// <summary>Return addenda (99).</summary>
public sealed record ReturnAddenda : Addenda
{
    /// <summary>Creates an empty 99 addenda.</summary>
    public ReturnAddenda()
        : base(AddendaTypeCode.Return)
    {
    }

    /// <summary>The return reason code such as R01.</summary>
    public string ReturnReasonCode { get; init; } = string.Empty;

    /// <summary>Trace number of the entry being returned.</summary>
    public string OriginalEntryTraceNumber { get; init; } = string.Empty;

    /// <summary>Date of death as YYMMDD, only for R14 and R15, otherwise empty.</summary>
    public string DateOfDeath { get; init; } = string.Empty;

    /// <summary>Eight-digit identification of the original receiving DFI.</summary>
    public string OriginalReceivingDfiIdentification { get; init; } = string.Empty;

    /// <summary>Free-form addenda information, up to 44 characters.</summary>
    public string AddendaInformation { get; init; } = string.Empty;

    /// <summary>The trace number of this return entry.</summary>
    public string TraceNumber { get; init; } = string.Empty;

    /// <summary>The standard description of <see cref="ReturnReasonCode"/>, or null when the code is unknown.</summary>
    public string? Description =>
        ReturnReasonCodes.TryGetDescription(ReturnReasonCode, out var description) ? description : null;
}

/// <summary>Notification of change addenda (98), also called COR.</summary>
public sealed record ChangeAddenda : Addenda
{
    /// <summary>Creates an empty 98 addenda.</summary>
    public ChangeAddenda()
        : base(AddendaTypeCode.NotificationOfChange)
    {
    }

    /// <summary>The change code such as C01.</summary>
    public string ChangeCode { get; init; } = string.Empty;

    /// <summary>Trace number of the entry the change relates to.</summary>
    public string OriginalEntryTraceNumber { get; init; } = string.Empty;

    /// <summary>Eight-digit identification of the original receiving DFI.</summary>
    public string OriginalReceivingDfiIdentification { get; init; } = string.Empty;

    /// <summary>The corrected data, up to 29 characters.</summary>
    public string CorrectedData { get; init; } = string.Empty;

    /// <summary>The trace number of this notification entry.</summary>
    public string TraceNumber { get; init; } = string.Empty;

    /// <summary>The standard description of <see cref="ChangeCode"/>, or null when the code is unknown.</summary>
    public string? Description =>
        ChangeCodes.TryGetDescription(ChangeCode, out var description) ? description : null;
}

/// <summary>An addenda type this version does not decode (for example 02). The body is preserved verbatim so the record round-trips.</summary>
public sealed record RawAddenda : Addenda
{
    /// <summary>Creates a raw addenda for the given type code.</summary>
    /// <param name="typeCode">The raw two-digit type code.</param>
    public RawAddenda(AddendaTypeCode typeCode)
        : base(typeCode)
    {
    }

    /// <summary>Characters 4 to 94 of the record, without trailing padding.</summary>
    public string Body { get; init; } = string.Empty;
}
