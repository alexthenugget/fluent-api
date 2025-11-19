namespace ObjectPrinting.Tests;

public static class TypePrintingConfigExtensions
{
    public static PrintingConfig<TOwner> Trim<TOwner>(
        this MemberPrintingConfig<TOwner, string> config,
        int length)
    {
        return config.Using(str =>
        {
            if (str.Length < length)
                return str;
            return str.Substring(0, length);
        });
    }
}