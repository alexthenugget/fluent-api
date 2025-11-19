using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;

namespace ObjectPrinting
{
    public class PrintingConfig<TOwner>
    {
        private readonly HashSet<Type> excludedTypes = new HashSet<Type>();
        private readonly HashSet<MemberInfo> excludedProperties = new HashSet<MemberInfo>();
        internal readonly Dictionary<Type, Delegate> TypeSerializers = new Dictionary<Type, Delegate>();
        internal readonly Dictionary<MemberInfo, Delegate> PropertySerializers = new Dictionary<MemberInfo, Delegate>();
        private readonly Dictionary<Type, CultureInfo> typeCultures = new Dictionary<Type, CultureInfo>();
        
        private static MemberInfo GetMemberInfo<TPropType>(Expression<Func<TOwner, TPropType>> expression)
        {
            var body = expression.Body;
            if (body is UnaryExpression unaryExpression)
            {
                body = unaryExpression.Operand;
            }
            
            var memberExpression = (MemberExpression)body;
            return memberExpression.Member;
        }
        
        public PrintingConfig<TOwner> ExcludingType<TType>()
        {
            excludedTypes.Add(typeof(TType));
            return this;
        }
        
        public PrintingConfig<TOwner> ExcludingProperty<TPropType>(Expression<Func<TOwner, TPropType>> expression)
        {
            excludedProperties.Add(GetMemberInfo(expression));
            return this;
        }
        
        public MemberPrintingConfig<TOwner, TType> Printing<TType>()
        {
            return new MemberPrintingConfig<TOwner, TType>(this);
        }
        
        public PrintingConfig<TOwner> Printing<TType>(CultureInfo culture)
        {
            typeCultures[typeof(TType)] = culture;
            return this;
        }
        
        public MemberPrintingConfig<TOwner, TPropType> Printing<TPropType>(Expression<Func<TOwner, TPropType>> expression)
        {
            return new MemberPrintingConfig<TOwner, TPropType>(this, GetMemberInfo(expression));
        }
        
        public string PrintToString(TOwner obj)
        {
            return PrintToString(obj, 0, new List<object>());
        }
        
        private string PrintToString(object obj, int nestingLevel, List<object> parents)
        {
            //TODO apply configurations
            if (obj == null)
                return "null" + Environment.NewLine;
            if (typeCultures.TryGetValue(obj.GetType(), out var culture) && obj is IFormattable formattable)
                return formattable.ToString(null, culture) + Environment.NewLine;
            
            var finalTypes = new[]
            {
                typeof(int), typeof(double), typeof(float), typeof(string),
                typeof(DateTime), typeof(TimeSpan), typeof(Guid)
            };
            if (finalTypes.Contains(obj.GetType()))
                return obj + Environment.NewLine;
            
            foreach (var parent in parents)
            {
                if (ReferenceEquals(parent, obj))
                    return "Cyclic reference" + Environment.NewLine;
            }
            var newParents = new List<object>(parents) { obj };

            if (obj is IEnumerable enumerable)
            {
                var identationCol = new string('\t', nestingLevel + 1);
                var sbCol = new StringBuilder();
                var typeCol = obj.GetType();
                sbCol.AppendLine(typeCol.Name);
                foreach (var item in enumerable)
                {
                    sbCol.Append(identationCol + 
                                        PrintToString(item, nestingLevel + 1, newParents));
                }
                return sbCol.ToString();
            }
            
            var identation = new string('\t', nestingLevel + 1);
            var sb = new StringBuilder();
            var type = obj.GetType();
            sb.AppendLine(type.Name);
            foreach (var memberInfo in type.GetMembers(BindingFlags.Public | BindingFlags.Instance)
                         .Where(m => m.MemberType == MemberTypes.Field || m.MemberType == MemberTypes.Property))
            {
                var memberType = memberInfo.GetMemberType();
                var memberValue = memberInfo.GetValue(obj);
                if (excludedTypes.Contains(memberType))
                    continue;
                
                if (excludedProperties.Contains(memberInfo))
                    continue;
                
                if (PropertySerializers.TryGetValue(memberInfo, out var propSerializer))
                {
                    sb.Append(identation + memberInfo.Name + " = " + 
                              propSerializer.DynamicInvoke(memberValue) + Environment.NewLine);
                    continue;
                }
                
                if (TypeSerializers.TryGetValue(memberType, out var typeSerializer))
                {
                    sb.Append(identation + memberInfo.Name + " = " + typeSerializer
                        .DynamicInvoke(memberValue) + Environment.NewLine);
                    continue;
                }
                
                sb.Append(identation + memberInfo.Name + " = " +
                          PrintToString(memberValue, nestingLevel + 1, newParents));
            }
            return sb.ToString();
        }
    }
}