namespace WebServer.Shared
{
    public static class EnumWrapper
    {
        public static IReadOnlyDictionary<string, long> GetSignature<TEnum>(this TEnum _)
            where TEnum : struct, Enum
        {
            return GetSignature(typeof(TEnum));
        }

        public static IReadOnlyDictionary<string, long> GetSignature(this Type enumType)
        {
            if(!enumType.IsEnum)
            {
                throw new ArgumentException($"Type {enumType.Name} is not Enum.", nameof(enumType));
            }

            Array values = Enum.GetValues(enumType);
            IDictionary<string, long> result = new Dictionary<string, long>(values.Length, StringComparer.Ordinal);

            for(int i = 0; i < values.Length; i++)
            {
                object value = values.GetValue(i)!;
                result.Add(value.ToString()!, Convert.ToInt64(value));
            }

            return result.AsReadOnly();
        }
    }
}