using Starscript.Internal;
using static Starscript.Internal.Instruction;

namespace Starscript;

public partial class Compiler
{
    public void Visit(Expr.Null expr, ref CompilerContext context)
    {
        context.Script.Write(Null);

#if DEBUG
        DebugLog($"Compiled '{expr.GetSource(context.Source)}'");
#endif
    }

    public void Visit(Expr.String expr, ref CompilerContext context)
    {
        context.Script.Write(context.BlockDepth == 0 || context.ConstantAppend ? ConstantAppend : Constant, expr.Value);

#if DEBUG
        DebugLog(
            $"Compiled {expr.ExprName}: '{expr.GetSource(context.Source)}', ConstAppend {context.ConstantAppend}, BlockDepth {context.BlockDepth}, Value '{expr.Value}'");
#endif
    }

    public void Visit(Expr.Number expr, ref CompilerContext context)
    {
        context.Script.Write(Constant, expr.Value);

#if DEBUG
        DebugLog($"Compiled {expr.ExprName}: '{expr.GetSource(context.Source)}', Value {expr.Value}");
#endif
    }

    public void Visit(Expr.Boolean expr, ref CompilerContext context)
    {
        context.Script.Write(expr.Value ? True : False);

#if DEBUG
        DebugLog($"Compiled {expr.ExprName}: '{expr.GetSource(context.Source)}', Value: {expr.Value}");
#endif
    }

    public void Visit(Expr.Block expr, ref CompilerContext context)
    {
        context.BlockDepth++;

        switch (expr.Expr)
        {
            case Expr.String:
                context.ConstantAppend = true;
                break;
            case Expr.Variable:
                context.VariableAppend = true;
                break;
            case Expr.Get:
                context.GetAppend = true;
                break;
            case Expr.Call:
                context.CallAppend = true;
                break;
        }

        CompileExpr(expr.Expr, ref context);

#if DEBUG
        DebugLog(
            $"Compiled {expr.ExprName}: '{expr.GetSource(context.Source)}', ConstAppend {context.ConstantAppend}, VarAppend {context.VariableAppend}, GetAppend {context.GetAppend}, CallAppend {context.CallAppend}, BlockDepth {context.BlockDepth}");
#endif

        if (context is { ConstantAppend: false, VariableAppend: false, GetAppend: false, CallAppend: false })
            context.Script.Write(Append);
        else
            context.ConstantAppend = context.VariableAppend = context.GetAppend = context.CallAppend = false;

        context.BlockDepth--;
    }

    public void Visit(Expr.Group expr, ref CompilerContext context)
    {
        CompileExpr(expr.Expr, ref context);

#if DEBUG
        DebugLog($"Compiled {expr.ExprName}: '{expr.GetSource(context.Source)}'");
#endif
    }

    public void Visit(Expr.Binary expr, ref CompilerContext context)
    {
        CompileExpr(expr.Left, ref context);

        if (expr.Operator is Token.Plus)
        {
            switch (expr.Right)
            {
                case Expr.String stringExpr:
                    context.Script.Write(AddConstant, stringExpr.Value);
                    return;
                case Expr.Number numberExpr:
                    context.Script.Write(AddConstant, numberExpr.Value);
                    return;
            }
        }

        CompileExpr(expr.Right, ref context);

        switch (expr.Operator)
        {
            case Token.Plus: context.Script.Write(Add); break;
            case Token.Minus: context.Script.Write(Subtract); break;
            case Token.Star: context.Script.Write(Multiply); break;
            case Token.Slash: context.Script.Write(Divide); break;
            case Token.Percentage: context.Script.Write(Modulo); break;
            case Token.DoubleUpArrow: context.Script.Write(Power); break;

            case Token.EqualEqual: context.Script.Write(Instruction.Equals); break;
            case Token.BangEqual: context.Script.Write(NotEquals); break;
            case Token.Greater: context.Script.Write(Greater); break;
            case Token.GreaterEqual: context.Script.Write(GreaterEqual); break;
            case Token.Less: context.Script.Write(Less); break;
            case Token.LessEqual: context.Script.Write(LessEqual); break;
            
            case Token.Ampersand: context.Script.Write(BitwiseAnd); break;
            case Token.VBar: context.Script.Write(BitwiseOr); break;
            case Token.UpArrow: context.Script.Write(BitwiseXor); break;
            case Token.DoubleLess: context.Script.Write(LeftShift); break;
            case Token.DoubleGreater: context.Script.Write(RightShift); break;
            case Token.TripleGreater: context.Script.Write(UnsignedRightShift); break;
        }

#if DEBUG
        DebugLog($"Compiled {expr.ExprName}: '{expr.GetSource(context.Source)}', Operator {Enum.GetName(expr.Operator)}");
#endif
    }

    public void Visit(Expr.Unary expr, ref CompilerContext context)
    {
        CompileExpr(expr.Right, ref context);
        switch (expr.Operator)
        {
            case Token.Bang:
                context.Script.Write(Not);
                break;
            case Token.Minus:
                context.Script.Write(Negate);
                break;
            case Token.Tilde:
                context.Script.Write(BitwiseNot);
                break;
        }

#if DEBUG
        DebugLog($"Compiled {expr.ExprName}: '{expr.GetSource(context.Source)}', Token {Enum.GetName(expr.Operator)}");
#endif
    }

    public void Visit(Expr.Variable expr, ref CompilerContext context)
    {
        context.Script.Write(context.VariableAppend ? VariableAppend : Variable, expr.Name);

#if DEBUG
        DebugLog($"Compiled {expr.ExprName}: '{expr.GetSource(context.Source)}', Name {expr.GetSource(context.Source)}");
#endif
    }

    public void Visit(Expr.Get expr, ref CompilerContext context)
    {
        var prevGetAppend = context.GetAppend;
        context.GetAppend = false;

        var variableGet = expr.Object is Expr.Variable;
        if (!variableGet) CompileExpr(expr.Object, ref context);

        context.GetAppend = prevGetAppend;

        if (variableGet)
        {
            context.Script.Write(context.GetAppend ? VariableGetAppend : VariableGet, ((Expr.Variable)expr.Object).Name);
            context.Script.WriteConstant(expr.Name);
        }
        else
            context.Script.Write(context.GetAppend ? GetAppend : Get, expr.Name);

#if DEBUG
        DebugLog($"Compiled {expr.ExprName}: '{expr.GetSource(context.Source)}'");
#endif
    }

    public void Visit(Expr.Call expr, ref CompilerContext context)
    {
        var prevCallAppend = context.CallAppend;
        CompileExpr(expr.Callee, ref context);

        context.CallAppend = false;
        foreach (var arg in expr.Arguments)
            CompileExpr(arg, ref context);

        context.CallAppend = prevCallAppend;
        context.Script.Write(context.CallAppend ? CallAppend : Call, (byte)expr.ArgCount);

#if DEBUG
        DebugLog($"Compiled {expr.ExprName}: '{expr.GetSource(context.Source)}'");
#endif
    }

    public void Visit(Expr.Logical expr, ref CompilerContext context)
    {
        CompileExpr(expr.Left, ref context);

        var endJump = context.Script.WriteJump(expr.Operator is Token.And ? JumpIfFalse : JumpIfTrue);

        context.Script.Write(Pop);
        CompileExpr(expr.Right, ref context);

        context.Script.PatchJump(endJump);

#if DEBUG
        DebugLog($"Compiled {expr.ExprName}: '{expr.GetSource(context.Source)}'");
#endif
    }

    public void Visit(Expr.Conditional expr, ref CompilerContext context)
    {
        CompileExpr(expr.Condition, ref context);

        int falseJump = context.Script.WriteJump(JumpIfFalse);
        context.Script.Write(Pop);

        CompileExpr(expr.TrueBranch, ref context);

        int endJump = context.Script.WriteJump(Jump);
        context.Script.PatchJump(falseJump);
        context.Script.Write(Pop);

        CompileExpr(expr.FalseBranch, ref context);

        context.Script.PatchJump(endJump);

#if DEBUG
        DebugLog($"Compiled {expr.ExprName}: '{expr.GetSource(context.Source)}', FalseJump {falseJump}, EndJump {endJump}");
#endif
    }

    public void Visit(Expr.Section expr, ref CompilerContext context)
    {
        context.Script.Write(Section, expr.Index);
        CompileExpr(expr.Expr, ref context);

#if DEBUG
        DebugLog($"Compiled {expr.ExprName}: '{expr.GetSource(context.Source)}', Index {expr.Index}");
#endif
    }
}