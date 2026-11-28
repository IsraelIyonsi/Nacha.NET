using System.Globalization;

namespace Nacha.Internal;

internal readonly struct RecordReader
{
    private readonly string _record;

    public RecordReader(string record, int number)
    {
        _record = record;
        Number = number;
    }

    public int Number { get; }

    public string Raw(Field field) => _record.Substring(field.Start, field.Length);

    public string Text(Field field) => Raw(field).TrimEnd(RecordLayout.PadChar);

    public string Trimmed(Field field) => Raw(field).Trim(RecordLayout.PadChar);

    public char Char(Field field) => _record[field.Start];

    public string Digits(Field field)
    {
        var value = Raw(field);
        foreach (var c in value)
        {
            if (!char.IsAsciiDigit(c))
            {
                throw Error(NachaErrorCode.NonNumericField, $"Field must be digits only, found '{value}'", field);
            }
        }

        return value;
    }

    public long Long(Field field) => long.Parse(Digits(field), NumberStyles.None, CultureInfo.InvariantCulture);

    public int Int(Field field) => (int)Long(field);

    public NachaParseException Error(NachaErrorCode code, string message, Field field) =>
        new(code, message, Number, field.Name);
}
