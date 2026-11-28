namespace Starscript;

/// <summary>
///     Compilation state context.
/// </summary>
public struct CompilerContext
{
#if DEBUG
    public readonly string Source = string.Empty;
#endif

    public readonly MutableScript Script = new();

    public int BlockDepth { get; set; }
    public bool ConstantAppend { get; set; }
    public bool VariableAppend { get; set; }
    public bool GetAppend { get; set; }
    public bool CallAppend { get; set; }

#if DEBUG
    public CompilerContext(string source, MutableScript script)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(script);
        Source = source;
        Script = script;
    }
#else
    public CompilerContext(MutableScript script)
    {
        ArgumentNullException.ThrowIfNull(script);
        Script = script;
    }
#endif
}