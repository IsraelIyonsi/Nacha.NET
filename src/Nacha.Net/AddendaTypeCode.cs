namespace Nacha;

/// <summary>Addenda type code. The numeric value is the raw two-digit code from the file.</summary>
public enum AddendaTypeCode
{
    /// <summary>02: point-of-sale and shared-network addenda (kept as <see cref="RawAddenda"/>).</summary>
    PointOfSale = 2,

    /// <summary>05: payment-related information.</summary>
    PaymentRelated = 5,

    /// <summary>98: notification of change.</summary>
    NotificationOfChange = 98,

    /// <summary>99: return.</summary>
    Return = 99,
}
