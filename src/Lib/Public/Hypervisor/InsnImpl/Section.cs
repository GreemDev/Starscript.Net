using System.Runtime.CompilerServices;
using System.Text;
using Starscript.Internal;

namespace Starscript;

public partial class StarscriptHypervisor
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)] 
    protected override void Section(
        ref StringBuilder sb, 
        ref ExecutableScript script, 
        ref StringSegment? firstSegment, 
        ref StringSegment? segment, 
        ref int index, 
        ref int insnPtr)
    {
        if (firstSegment is null)
        {
            firstSegment = new StringSegment(index, sb.ToString());
            segment = firstSegment;
        }
        else if (segment is not null)
        {
            segment.Next = new StringSegment(index, sb.ToString());
            segment = segment.Next;
        }

        sb.Length = 0;
        index = script[insnPtr++];
    }
}