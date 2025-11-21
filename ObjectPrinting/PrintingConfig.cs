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
        private static readonly HashSet<Type> FinalTypes = new HashSet<Type>
        {
            typeof(int), typeof(double), typeof(float), typeof(string),
            typeof(DateTime), typeof(TimeSpan), typeof(Guid)
        };
        
        private readonly HashSet<Type> excludedTypes;
        private readonly HashSet<MemberInfo> excludedProperties;
        internal readonly Dictionary<Type, Delegate> TypeSerializers;
        internal readonly Dictionary<MemberInfo, Delegate> PropertySerializers;
        private readonly Dictionary<Type, CultureInfo> typeCultures;
        
        public PrintingConfig()
        {
            excludedTypes = new HashSet<Type>();
            excludedProperties = new HashSet<MemberInfo>();
            TypeSerializers = new Dictionary<Type, Delegate>();
            PropertySerializers = new Dictionary<MemberInfo, Delegate>();
            typeCultures = new Dictionary<Type, CultureInfo>();
        }
        
        private PrintingConfig(PrintingConfig<TOwner> parent)
        {
            excludedTypes = new HashSet<Type>(parent.excludedTypes);
            excludedProperties = new HashSet<MemberInfo>(parent.excludedProperties);
            TypeSerializers = new Dictionary<Type, Delegate>(parent.TypeSerializers);
            PropertySerializers = new Dictionary<MemberInfo, Delegate>(parent.PropertySerializers);
            typeCultures = new Dictionary<Type, CultureInfo>(parent.typeCultures);
        }
        
        private string PrintCollection(IEnumerable collection, int nestingLevel, List<object> parents)
        {
            var sb = new StringBuilder();
            var type = collection.GetType();
    
            sb.AppendLine(type.Name);
    
            var indentation = new string('\t', nestingLevel + 1);
    
            foreach (var item in collection)
            {
                sb.Append(indentation + PrintToString(item, nestingLevel + 1, parents));
            }
    
            return sb.ToString();
        }
        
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
            var newConfig = new PrintingConfig<TOwner>(this);
            newConfig.excludedTypes.Add(typeof(TType));
            return newConfig;
        }
        
        public PrintingConfig<TOwner> ExcludingProperty<TPropType>(Expression<Func<TOwner, TPropType>> expression)
        {
            var newConfig = new PrintingConfig<TOwner>(this);
            newConfig.excludedProperties.Add(GetMemberInfo(expression));
            return newConfig;
        }
        
        public MemberPrintingConfig<TOwner, TType> Printing<TType>()
        {
            return new MemberPrintingConfig<TOwner, TType>(this);
        }
        
        public PrintingConfig<TOwner> Printing<TType>(CultureInfo culture)
        {
            var newConfig = new PrintingConfig<TOwner>(this);
            newConfig.typeCultures[typeof(TType)] = culture;
            return newConfig;
        }
        
        public MemberPrintingConfig<TOwner, TPropType> Printing<TPropType>(Expression<Func<TOwner, TPropType>> expression)
        {
            return new MemberPrintingConfig<TOwner, TPropType>(this, GetMemberInfo(expression));
        }
        
        internal PrintingConfig<TOwner> AddTypeSerializer<TType>(Delegate serializer)
        {
            var newConfig = new PrintingConfig<TOwner>(this);
            newConfig.TypeSerializers[typeof(TType)] = serializer;
            return newConfig;
        }

        internal PrintingConfig<TOwner> AddPropertySerializer(MemberInfo memberInfo, Delegate serializer)
        {
            var newConfig = new PrintingConfig<TOwner>(this);
            newConfig.PropertySerializers[memberInfo] = serializer;
            return newConfig;
        }
        
        public string PrintToString(TOwner obj)
        {
            return PrintToString(obj, 0);
        }
        
        private string PrintToString(object obj, int nestingLevel, List<object> parents = null)
        {
            if (obj == null)
                return "null" + Environment.NewLine;
            
            var type = obj.GetType();
            
            parents ??= new List<object>();
            
            if (typeCultures.TryGetValue(type, out var culture) && obj is IFormattable formattable)
                return formattable.ToString(null, culture) + Environment.NewLine;
            
            if (FinalTypes.Contains(type))
                return obj + Environment.NewLine;
            
            foreach (var parent in parents)
            {
                if (ReferenceEquals(parent, obj))
                    return "Cyclic reference" + Environment.NewLine;
            }
            var newParents = new List<object>(parents) { obj };

            if (obj is IEnumerable collection)
            {
                return PrintCollection(collection, nestingLevel, newParents);
            }
            
            var identation = new string('\t', nestingLevel + 1);
            var sb = new StringBuilder();
            sb.AppendLine(type.Name);
            foreach (var memberInfo in type.GetMembers(BindingFlags.Public | BindingFlags.Instance)
                         .Where(m => m.MemberType == MemberTypes.Field || m.MemberType == MemberTypes.Property))
            {
                var memberType = memberInfo.GetMemberType();
                var memberValue = memberInfo.GetValue(obj);
                
                if (excludedTypes.Contains(memberType) || excludedProperties.Contains(memberInfo))
                    continue;
                
                if (PropertySerializers.TryGetValue(memberInfo, out var propSerializer))
                {
                    if (memberValue == null)
                        sb.Append(identation + memberInfo.Name + " = null" + Environment.NewLine);
                    else
                        sb.Append(identation + memberInfo.Name + " = " + 
                                  propSerializer.DynamicInvoke(memberValue) + Environment.NewLine);
                    continue;
                }
                
                if (TypeSerializers.TryGetValue(memberType, out var typeSerializer))
                {
                    if (memberValue == null)
                        sb.Append(identation + memberInfo.Name + " = null" + Environment.NewLine);
                    else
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