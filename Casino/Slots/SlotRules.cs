namespace ScheduleI.ModMenu.Casino.Slots;

internal static class SlotRules
{
    internal static int[] Predict(uint x, uint y, uint z, uint w)
    {
        if ((x|y|z|w)==0) throw new InvalidOperationException("RNG state is zero");
        var result = new int[3];
        for (int i=0; i<3; i++)
        {
            uint t=x^(x<<11); x=y; y=z; z=w; w=w^(w>>19)^t^(t>>8);
            result[i]=(int)(w%6u);
        }
        return result;
    }
    // Validated mini-win: all three symbols are fruits (0..3). Bell/Seven triples also win.
    internal static bool Wins(int[] a) => (a[0]<4 && a[1]<4 && a[2]<4) || (a[0]==a[1] && a[1]==a[2]);
    internal static bool IsTripleSeven(int[] a, int seven) => a[0]==seven && a[1]==seven && a[2]==seven;
}
