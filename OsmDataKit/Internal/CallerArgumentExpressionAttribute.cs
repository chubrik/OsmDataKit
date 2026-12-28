#if !NET
namespace System.Runtime.CompilerServices;

// The compiler recognizes this attribute by its name, and .NET Standard 2.0 does not have it
[AttributeUsage(AttributeTargets.Parameter)]
internal sealed class CallerArgumentExpressionAttribute : Attribute
{
    public string ParameterName { get; }

    public CallerArgumentExpressionAttribute(string parameterName)
    {
        ParameterName = parameterName;
    }
}
#endif
