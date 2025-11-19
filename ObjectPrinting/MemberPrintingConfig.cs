using System;
using System.Reflection;

namespace ObjectPrinting;

public class MemberPrintingConfig<TOwner, TType>
{
    private readonly PrintingConfig<TOwner> printingConfig;
    private readonly MemberInfo memberInfo;
    
    public MemberPrintingConfig(PrintingConfig<TOwner> printingConfig, MemberInfo memberInfo = null)
    {
        this.printingConfig = printingConfig;
        this.memberInfo = memberInfo;
    }
    
    public PrintingConfig<TOwner> Using(Func<TType, string> serializer)
    {
        if (memberInfo == null)
        {
            printingConfig.TypeSerializers[typeof(TType)] = serializer;
        }
        else
        {
            printingConfig.PropertySerializers[memberInfo] = serializer;
        }

        return printingConfig;
    }
    
}