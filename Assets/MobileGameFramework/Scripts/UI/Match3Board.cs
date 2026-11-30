using System;
using System.Collections.Generic;
namespace MobileGameFramework.UI {
 public sealed class Match3Board {
  public const int Size=8, Colors=6;
  readonly int[] cells=new int[Size*Size];readonly Random random;readonly int colorCount;
  public int this[int i]=>cells[i];
  public Match3Board(int seed,int colors=Colors){if(colors<3||colors>Colors)throw new ArgumentOutOfRangeException(nameof(colors));colorCount=colors;random=new Random(seed);Regenerate();}
  public static bool Adjacent(int a,int b)=>a>=0&&b>=0&&a<64&&b<64&&Math.Abs(a/Size-b/Size)+Math.Abs(a%Size-b%Size)==1;
  void Swap(int a,int b){int v=cells[a];cells[a]=cells[b];cells[b]=v;}
  public bool TrySwap(int a,int b){if(!Adjacent(a,b))return false;Swap(a,b);if(Matches().Count>0)return true;Swap(a,b);return false;}
  public HashSet<int> Matches(){
   var result=new HashSet<int>();
   for(int y=0;y<Size;y++)for(int x=0;x<Size;x++){
    int i=y*Size+x,c=cells[i];if(c<0)continue;
    if(x<=Size-3&&cells[i+1]==c&&cells[i+2]==c){int end=x;while(end<Size&&cells[y*Size+end]==c)result.Add(y*Size+end++);}
    if(y<=Size-3&&cells[i+Size]==c&&cells[i+2*Size]==c){int end=y;while(end<Size&&cells[end*Size+x]==c)result.Add(end++*Size+x);}
   }return result;
  }
  public bool HasMove(){for(int i=0;i<64;i++)foreach(int j in new[]{i+1,i+Size})if(Adjacent(i,j)){Swap(i,j);bool yes=Matches().Count>0;Swap(i,j);if(yes)return true;}return false;}
  public int[] Collapse(HashSet<int> removed){
   var distances=new int[Size*Size];
   foreach(int i in removed)cells[i]=-1;
   for(int x=0;x<Size;x++){
    int dst=Size-1;
    for(int y=Size-1;y>=0;y--)if(cells[y*Size+x]>=0){distances[dst*Size+x]=dst-y;cells[dst--*Size+x]=cells[y*Size+x];}
    int missing=dst+1;
    while(dst>=0){distances[dst*Size+x]=missing;cells[dst--*Size+x]=random.Next(colorCount);}
   }
   return distances;
  }
  public void Regenerate(){
   for(int attempt=0;attempt<512;attempt++){
    for(int i=0;i<64;i++){int c;do{c=random.Next(colorCount);}while((i%Size>=2&&cells[i-1]==c&&cells[i-2]==c)||(i>=Size*2&&cells[i-Size]==c&&cells[i-Size*2]==c));cells[i]=c;}
    if(HasMove())return;
   }throw new InvalidOperationException("Playable board could not be generated.");
  }
 }
}
