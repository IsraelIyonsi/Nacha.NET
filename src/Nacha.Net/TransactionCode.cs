namespace Nacha;

/// <summary>Entry detail transaction code. The numeric value is the raw two-digit code from the file; unknown codes are preserved as undefined values.</summary>
public enum TransactionCode
{
    /// <summary>21: checking return or notification of change credit.</summary>
    CheckingReturnOrNocCredit = 21,

    /// <summary>22: checking credit.</summary>
    CheckingCredit = 22,

    /// <summary>23: checking prenotification credit.</summary>
    CheckingPrenoteCredit = 23,

    /// <summary>24: checking zero-dollar credit with remittance data.</summary>
    CheckingZeroDollarCredit = 24,

    /// <summary>26: checking return or notification of change debit.</summary>
    CheckingReturnOrNocDebit = 26,

    /// <summary>27: checking debit.</summary>
    CheckingDebit = 27,

    /// <summary>28: checking prenotification debit.</summary>
    CheckingPrenoteDebit = 28,

    /// <summary>29: checking zero-dollar debit with remittance data.</summary>
    CheckingZeroDollarDebit = 29,

    /// <summary>31: savings return or notification of change credit.</summary>
    SavingsReturnOrNocCredit = 31,

    /// <summary>32: savings credit.</summary>
    SavingsCredit = 32,

    /// <summary>33: savings prenotification credit.</summary>
    SavingsPrenoteCredit = 33,

    /// <summary>34: savings zero-dollar credit with remittance data.</summary>
    SavingsZeroDollarCredit = 34,

    /// <summary>36: savings return or notification of change debit.</summary>
    SavingsReturnOrNocDebit = 36,

    /// <summary>37: savings debit.</summary>
    SavingsDebit = 37,

    /// <summary>38: savings prenotification debit.</summary>
    SavingsPrenoteDebit = 38,

    /// <summary>39: savings zero-dollar debit with remittance data.</summary>
    SavingsZeroDollarDebit = 39,

    /// <summary>41: general ledger return or notification of change credit.</summary>
    GeneralLedgerReturnOrNocCredit = 41,

    /// <summary>42: general ledger credit.</summary>
    GeneralLedgerCredit = 42,

    /// <summary>43: general ledger prenotification credit.</summary>
    GeneralLedgerPrenoteCredit = 43,

    /// <summary>44: general ledger zero-dollar credit with remittance data.</summary>
    GeneralLedgerZeroDollarCredit = 44,

    /// <summary>46: general ledger return or notification of change debit.</summary>
    GeneralLedgerReturnOrNocDebit = 46,

    /// <summary>47: general ledger debit.</summary>
    GeneralLedgerDebit = 47,

    /// <summary>48: general ledger prenotification debit.</summary>
    GeneralLedgerPrenoteDebit = 48,

    /// <summary>49: general ledger zero-dollar debit with remittance data.</summary>
    GeneralLedgerZeroDollarDebit = 49,

    /// <summary>51: loan return or notification of change credit.</summary>
    LoanReturnOrNocCredit = 51,

    /// <summary>52: loan credit.</summary>
    LoanCredit = 52,

    /// <summary>53: loan prenotification credit.</summary>
    LoanPrenoteCredit = 53,

    /// <summary>54: loan zero-dollar credit with remittance data.</summary>
    LoanZeroDollarCredit = 54,

    /// <summary>55: loan debit (reversal only).</summary>
    LoanDebit = 55,

    /// <summary>56: loan return or notification of change debit.</summary>
    LoanReturnOrNocDebit = 56,
}
