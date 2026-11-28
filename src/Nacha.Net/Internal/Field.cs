namespace Nacha.Internal;

internal readonly record struct Field(int Start, int Length, string Name)
{
    public int End => Start + Length;

    public long MaxValue
    {
        get
        {
            long max = 1;
            for (var i = 0; i < Length; i++)
            {
                max *= RecordLayout.DecimalBase;
            }

            return max - 1;
        }
    }
}
