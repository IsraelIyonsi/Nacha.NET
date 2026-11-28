using System.Globalization;

namespace Nacha.Internal;

internal sealed class RecordBuilder
{
    private readonly char[] _chars = new char[RecordLayout.RecordLength];

    public RecordBuilder(char type)
    {
        Array.Fill(_chars, RecordLayout.PadChar);
        _chars[RecordLayout.RecordType.Start] = type;
    }

    public RecordBuilder Alpha(Field field, string value)
    {
        CheckText(field, value);
        if (value.Length > field.Length)
        {
            throw new NachaWriteException($"{field.Name} is {value.Length} characters but the field holds {field.Length}");
        }

        value.CopyTo(0, _chars, field.Start, value.Length);
        return this;
    }

    public RecordBuilder AlphaExact(Field field, string value)
    {
        if (value.Length != field.Length)
        {
            throw new NachaWriteException($"{field.Name} must be exactly {field.Length} characters but is {value.Length}");
        }

        return Alpha(field, value);
    }

    public RecordBuilder AlphaRight(Field field, string value)
    {
        CheckText(field, value);
        if (value.Length > field.Length)
        {
            throw new NachaWriteException($"{field.Name} is {value.Length} characters but the field holds {field.Length}");
        }

        value.CopyTo(0, _chars, field.End - value.Length, value.Length);
        return this;
    }

    public RecordBuilder Char(Field field, char value)
    {
        CheckText(field, value.ToString());
        _chars[field.Start] = value;
        return this;
    }

    public RecordBuilder Digits(Field field, string value)
    {
        if (value.Length != field.Length || !value.All(char.IsAsciiDigit))
        {
            throw new NachaWriteException($"{field.Name} must be exactly {field.Length} digits but is '{value}'");
        }

        value.CopyTo(0, _chars, field.Start, value.Length);
        return this;
    }

    public RecordBuilder Number(Field field, long value)
    {
        if (value < 0 || value > field.MaxValue)
        {
            throw new NachaWriteException($"{field.Name} value {value.ToString(CultureInfo.InvariantCulture)} does not fit in {field.Length} digits");
        }

        var text = value.ToString(CultureInfo.InvariantCulture).PadLeft(field.Length, RecordLayout.ZeroChar);
        text.CopyTo(0, _chars, field.Start, field.Length);
        return this;
    }

    public RecordBuilder Fixed(Field field, int expected, int actual)
    {
        if (expected != actual)
        {
            throw new NachaWriteException($"{field.Name} must be {expected} but is {actual}");
        }

        return Number(field, actual);
    }

    public string Build() => new(_chars);

    private static void CheckText(Field field, string value)
    {
        foreach (var c in value)
        {
            if (c < RecordLayout.FirstPrintable || c > RecordLayout.LastPrintable)
            {
                throw new NachaWriteException($"{field.Name} contains a character outside printable ASCII (U+{((int)c).ToString("X4", CultureInfo.InvariantCulture)})");
            }
        }
    }
}
