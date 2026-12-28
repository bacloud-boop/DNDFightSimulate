using System;
using System.Collections.Generic;
using P=WallGeometry.Point;
using Edge=WallGeometry.Edge;

// Keep panel identity and damage independent of the current pieces on the board.
// Each opening clips all collinear panels it touches, even across panel seams.
internal sealed class StoneOpenings
{
    internal sealed class Cut
    {
        public readonly Edge Axis;
        public readonly P Middle;
        public readonly double HalfWidth;
        public readonly long? Expires;
        public Cut(Edge axis,P middle,int feet,long? expires)
        {
            Axis=axis;Middle=middle;HalfWidth=feet*.1;Expires=expires;
        }
        public P End(int sign)=>P.Lerp(Axis.A,Axis.B,(Axis.Along(Middle)+sign*HalfWidth)/Axis.Length);
    }
    readonly WallGeometry wall;
    readonly List<Edge> original;
    readonly List<Cut> cuts=new List<Cut>();
    public bool Empty=>cuts.Count==0;
    public StoneOpenings(WallGeometry source)
    {
        wall=source;
        original=new List<Edge>(source.Edges);
    }
    public void Open(Cut cut)
    {
        cuts.Add(cut);
        Rebuild();
    }
    public bool Expire(long now)
    {
        if(cuts.RemoveAll(c=>c.Expires.HasValue&&c.Expires.Value<=now)==0)return false;
        Rebuild();
        return true;
    }
    void Rebuild()
    {
        wall.Edges.Clear();
        var longest=new Dictionary<WallGeometry.Panel,double>();
        foreach(var e in original)
        {
            var spans=new List<(double start,double end)>();
            foreach(var cut in cuts)
            {
                if(Math.Abs(e.Side(cut.Axis.A))>1e-7||Math.Abs(e.Side(cut.Axis.B))>1e-7)continue;
                double mid=e.Along(cut.Middle);
                double a=Math.Max(0,mid-cut.HalfWidth),b=Math.Min(e.Length,mid+cut.HalfWidth);
                if(b-a>1e-7)spans.Add((a,b));
            }
            spans.Sort((x,y)=>x.start.CompareTo(y.start));
            double cursor=0;
            foreach(var span in spans)
            {
                Keep(cursor,span.start);
                cursor=Math.Max(cursor,span.end);
            }
            Keep(cursor,e.Length);
            void Keep(double a,double b)
            {
                if(b-a<=1e-7)return;
                var piece=a==0&&b==e.Length?e:new Edge{
                    A=P.Lerp(e.A,e.B,a/e.Length),B=P.Lerp(e.A,e.B,b/e.Length),Length=b-a,Panel=e.Panel};
                wall.Edges.Add(piece);
                if(!longest.TryGetValue(e.Panel,out double max)||max<piece.Length)
                {
                    e.Panel.Mid=P.Lerp(piece.A,piece.B,.5);
                    longest[e.Panel]=piece.Length;
                }
            }
        }
    }
}
