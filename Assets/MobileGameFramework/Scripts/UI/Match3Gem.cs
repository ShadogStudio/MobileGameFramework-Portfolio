using UnityEngine;
using UnityEngine.UI;
namespace MobileGameFramework.UI {
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class Match3Gem:MaskableGraphic {
  public int kind;
  protected override void OnPopulateMesh(VertexHelper vh){
   vh.Clear();int sides=new[]{4,6,3,5,8,4}[Mathf.Clamp(kind,0,5)];var r=rectTransform.rect;float radius=Mathf.Min(r.width,r.height)*.39f;
   var center=r.center;vh.AddVert(center,Color.Lerp(color,Color.white,.25f),Vector2.zero);
   for(int i=0;i<sides;i++){float a=(i*360f/sides+(kind==5?45:0))*Mathf.Deg2Rad;vh.AddVert(center+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*radius,color,Vector2.zero);}
   for(int i=0;i<sides;i++)vh.AddTriangle(0,i+1,(i+1)%sides+1);
  }
  public void SetKind(int value,Color tint){kind=value;color=tint;SetVerticesDirty();}
 }
}
