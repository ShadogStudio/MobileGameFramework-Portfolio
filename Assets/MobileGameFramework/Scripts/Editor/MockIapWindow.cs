using System;
using System.Linq;
using System.IO;
using MobileGameFramework.Services;
using MobileGameFramework.UI;
using UnityEditor;
using UnityEngine;
namespace MobileGameFramework.Editor {
 public sealed class MockIapWindow:EditorWindow {
  [SerializeField] string sessionId;
  MockIapSession session;string status="새 모의 세션을 시작하세요.";int selected,outcome,savedSelection;Vector2 scroll;
  public void LoadSession(string id){var next=new MockIapSession(id);session?.Dispose();session=next;sessionId=next.Id;status="임시 세션을 불러왔습니다.";Repaint();}
  static readonly string[] outcomes={"성공","취소","실패"};
  [MenuItem("Tools/Mobile Game Framework/모의 결제 · 임시 저장소")]
  public static void Open(){var w=GetWindow<MockIapWindow>("모의 결제");w.minSize=new Vector2(620,520);}
  void OnEnable(){if(!string.IsNullOrEmpty(sessionId))Run(()=>session=new MockIapSession(sessionId));}
  void OnDisable(){session?.Dispose();session=null;}
  void Run(Action action){try{action();}catch(Exception ex){status="처리 실패: "+ex.Message;}Repaint();}
  void OnGUI(){
   EditorGUILayout.LabelField("모의 결제 실험실",EditorStyles.largeLabel);
   EditorGUILayout.HelpBox("실제 청구 없음 · 모의 계정 · 임시 저장 전용\n스토어/영수증/결제 서버/EOS에 연결하지 않습니다. 기존 게임 저장에는 지급하지 않습니다.",MessageType.Info);
   var settings=Resources.Load<IapSettings>("IapSettings");bool blocked=settings==null||settings.enablePurchases||EditorApplication.isPlayingOrWillChangePlaymode;
   if(blocked)EditorGUILayout.HelpBox("Play Mode를 종료하고 IapSettings의 구매 사용을 꺼 주세요.",MessageType.Warning);
   using(new EditorGUI.DisabledScope(blocked)){
    using(new EditorGUILayout.HorizontalScope()){
     if(GUILayout.Button("새 모의 세션 (이전 내역 보존)"))Run(()=>{var next=new MockIapSession();session?.Dispose();session=next;sessionId=next.Id;status="새 임시 계정 · 코인 0";});
     using(new EditorGUI.DisabledScope(session==null)){
      if(GUILayout.Button("저장 다시 읽기"))Run(()=>{session.Reload();status="임시 저장에서 잔액/내역을 다시 읽었습니다.";});
      if(GUILayout.Button("임시 폴더 열기"))EditorUtility.RevealInFinder(session.Folder);
     }
    }
    EditorGUILayout.HelpBox(status,MessageType.None);
    string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../Temp/MockIap"));
    var saved=Directory.Exists(folder)?Directory.GetDirectories(folder).Select(Path.GetFileName).Where(id=>Guid.TryParseExact(id,"N",out _)).OrderBy(id=>id).ToArray():Array.Empty<string>();
    if(saved.Length>0)using(new EditorGUILayout.HorizontalScope()){
     savedSelection=Mathf.Clamp(savedSelection,0,saved.Length-1);savedSelection=EditorGUILayout.Popup("보관된 세션",savedSelection,saved);
     if(GUILayout.Button("불러오기",GUILayout.Width(80)))Run(()=>LoadSession(saved[savedSelection]));
    }
    if(session==null)return;
    EditorGUILayout.LabelField("모의 계정",MockIapSession.Owner);EditorGUILayout.SelectableLabel(session.Folder,GUILayout.Height(32));
    if(session.RecoveryRequired)EditorGUILayout.HelpBox(session.RecoveryReason+"\n"+MockIapSession.RecoveryMessage,MessageType.Error);
    EditorGUILayout.LabelField("보유 코인",session.RecoveryRequired?"복구 확인 필요":session.Progress.Data.coins.ToString(),EditorStyles.boldLabel);
    EditorGUILayout.LabelField("지급 완료 거래",session.RecoveryRequired?"복구 확인 필요":session.Progress.Data.fulfilledIapTransactions.Count.ToString());
    var products=settings?.catalog?.products?.Where(p=>p!=null&&p.method==PurchaseMethod.InAppPurchase).ToArray()??Array.Empty<ShopProduct>();
    if(products.Length>0){
     selected=Mathf.Clamp(selected,0,products.Length-1);selected=EditorGUILayout.Popup("모의 상품",selected,products.Select(p=>p.title+" / "+p.id).ToArray());
     var p=products[selected];EditorGUILayout.LabelField("보상",p.rewardCoins+" 코인");EditorGUILayout.LabelField("금액","모의 거래 — 실제 가격/청구 없음");
     outcome=EditorGUILayout.Popup("모의 결과",outcome,outcomes);
     using(new EditorGUI.DisabledScope(session.RecoveryRequired))
      if(GUILayout.Button("모의 구매 실행",GUILayout.Height(34)))Run(()=>{var e=session.Buy(p,outcomes[outcome]);status=e.state+" · "+e.id;});
    }else EditorGUILayout.HelpBox("카탈로그에 IAP 상품이 없습니다.",MessageType.Info);
    EditorGUILayout.Space();EditorGUILayout.LabelField("구매 내역 (최신순)",EditorStyles.boldLabel);
    using(var view=new EditorGUILayout.ScrollViewScope(scroll)){scroll=view.scrollPosition;
     foreach(var e in session.History.Where(e=>e!=null).Reverse().ToArray())using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox)){
      EditorGUILayout.LabelField(e.title+" · "+e.productId,EditorStyles.boldLabel);
      EditorGUILayout.LabelField(AccountDataChoice.Time(e.utc)+" · "+e.state+" · "+e.coins+" 코인");EditorGUILayout.SelectableLabel(e.id,GUILayout.Height(18));
      using(new EditorGUI.DisabledScope(session.RecoveryRequired))
       if(e.state=="지급 완료"||e.state=="지급 대기")if(GUILayout.Button("같은 거래 다시 전달 (중복 지급 확인)"))Run(()=>status=session.Deliver(e.id)?"보상 지급 완료":"이미 지급한 거래: 추가 지급 없음");
     }
    }
   }
  }
 }
}
