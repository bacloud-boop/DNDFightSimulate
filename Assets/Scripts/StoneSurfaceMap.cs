using System.Collections.Generic;
using UnityEngine;
public sealed partial class BattleMap
{
    readonly byte[,,] groundCover=new byte[3,20,20];
    public int Soil(Vector2Int cell)=>Inside(cell,1)?groundCover[Selected,cell.x,cell.y]:0;
    public bool SoftGround(Vector2Int cell)=>Scene==0&&Soil(cell)>0&&!IsWater(cell);
    public bool SetSoil(Vector2Int cell,int soil)
    {
        if(!Inside(cell,1)||soil<0||soil>3||IsWater(cell))return false;
        groundCover[Selected,cell.x,cell.y]=(byte)soil;return true;
    }
    public bool StoneGround(Vector2Int p)=>Inside(p,1)&&!IsWater(p)&&!SoftGround(p);
    public bool StoneContact(Vector2Int body,int spaces)
    {
        if(!Inside(body,spaces))return false;
        for(int y=body.y;y<body.y+spaces;y++)for(int x=body.x;x<body.x+spaces;x++)if(StoneGround(new Vector2Int(x,y)))return true;
        return false;
    }
    // Only edge-connected bare rock transmits tremors.
    public bool SameStoneSurface(Vector2Int a,int aSpaces,Vector2Int b,int bSpaces)
    {
        if(!StoneContact(a,aSpaces)||!StoneContact(b,bSpaces))return false;
        var seen=new bool[Size,Size];var queue=new Queue<Vector2Int>();
        for(int y=a.y;y<a.y+aSpaces;y++)for(int x=a.x;x<a.x+aSpaces;x++){var p=new Vector2Int(x,y);if(StoneGround(p)){seen[x,y]=true;queue.Enqueue(p);}}
        int[] dx={1,-1,0,0},dy={0,0,1,-1};
        while(queue.Count>0){var p=queue.Dequeue();if(p.x>=b.x&&p.y>=b.y&&p.x<b.x+bSpaces&&p.y<b.y+bSpaces)return true;
            for(int i=0;i<4;i++){var next=new Vector2Int(p.x+dx[i],p.y+dy[i]);if(Inside(next,1)&&!seen[next.x,next.y]&&StoneGround(next)){seen[next.x,next.y]=true;queue.Enqueue(next);}}}
        return false;
    }
}
