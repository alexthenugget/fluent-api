using System;
using System.Reflection;

namespace ObjectPrinting;

public static class MemberInfoExtensions
{
    public static object? GetValue(this MemberInfo member, object obj)
    {
        if (member is FieldInfo field)
            return field.GetValue(obj);
        return ((PropertyInfo)member).GetValue(obj);
    }

    public static Type GetMemberType(this MemberInfo member)
    {
        if (member is FieldInfo field)
            return field.FieldType;
        return ((PropertyInfo)member).PropertyType;
    }
}