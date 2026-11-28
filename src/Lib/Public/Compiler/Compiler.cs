using System.Runtime.CompilerServices;
using Starscript.Internal;
using Starscript.Util;
using static Starscript.Internal.Instruction;
// ReSharper disable MemberCanBePrivate.Global

namespace Starscript;

public partial class Compiler : Expr.ICompilerVisitor
{
    /// <summary>
    ///     Run this <see cref="Compiler"/> on the given <see cref="Parser.Result"/> imput, producing a <see cref="MutableScript"/>.
    ///     <br/>
    ///     Using <see cref="MutableScript.MoveToImmutable"/> on the result and storing its return value will allow infinite re-use of this <see cref="Compiler"/> instance.
    /// </summary>
    /// <param name="result">The <see cref="Parser.Result"/> to compile.</param>
    /// <returns>The compiled <see cref="MutableScript"/>.</returns>
    // ReSharper disable once UnusedMethodReturnValue.Global
    public MutableScript Compile(Parser.Result result)
    {
        var script = new MutableScript();
        CompilerContext context =
#if DEBUG
            new CompilerContext(result.Source, script);
#else
            new CompilerContext(script);
#endif
        
        result.Accept(this, ref context);
        
        context.Script.Write(End);
        
#if DEBUG
        DebugLog($"Resulting mutable script size in bytes: {context.Script.CodeBuffer.BufferByteSize}");
#endif

        return script;
    }

    public void CompileExpr(Expr? expr, ref CompilerContext context) => expr?.Accept(this, ref context);

#if DEBUG

    internal static void DebugLog(string message,
        [CallerFilePath] string sourceLocation = default!,
        [CallerLineNumber] int lineNumber = default,
        [CallerMemberName] string callerName = default!)
    {
        if (DebugLogger.CompilerOutput)
            // ReSharper disable ExplicitCallerInfoArgument
            DebugLogger.Print(DebugLogSource.Compiler, message, InvocationInfo.Here(sourceLocation, lineNumber, callerName));
    }
    
#endif

}