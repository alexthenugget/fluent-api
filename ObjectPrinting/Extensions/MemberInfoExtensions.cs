using System;
using System.ComponentModel.Design;
using System.Reflection;

namespace ObjectPrinting;

public static class MemberInfoExtensions
{
    public static object? GetValue(this MemberInfo member, object obj)
    {
        return member switch
        {
            FieldInfo field => field.GetValue(obj),
            PropertyInfo prop => prop.GetValue(obj),
            _ => null 
        };
    }

    public static Type GetMemberType(this MemberInfo member)
    {
        return member switch
        {
            FieldInfo field => field.FieldType,
            PropertyInfo prop => prop.PropertyType,
            _ => typeof(object)
        };
    }
}