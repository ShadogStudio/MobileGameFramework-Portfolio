using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using MobileGameFramework.Services;
using MobileGameFramework.UI;
using UnityEngine;

namespace MobileGameFramework.Editor {
 [Serializable] public sealed class MockPurchase { public string id,productId,title,state; public int coins; public long utc; }
 [Serializable] public sealed class MockPurchaseHistory { public List<MockPurchase> entries=new List<MockPurchase>(); }
 // Editor-only: never creates a store, authenticates, or attaches autosave.
 public sealed class MockIapSession : IDisposable {
  public const string Owner="mock-editor-account";
  public readonly string Id,Folder;
  readonly HeartRules rules;
  readonly string historyPath;
  string historySnapshot,progressSnapshot;
  MockPurchaseHistory history=new MockPurchaseHistory();
  public string RecoveryReason {get;private set;}
  public bool RecoveryRequired=>!string.IsNullOrEmpty(RecoveryReason);
  public const string RecoveryMessage="복구가 필요합니다. 자동 재지급하지 않습니다. 원본 임시 파일을 보존하고 일치하는 내역/진행도를 복원한 뒤 다시 읽거나 새 모의 세션을 시작하세요.";
  public LocalProgress Progress {get;private set;}
  public IReadOnlyList<MockPurchase> History=>history.entries;
  public MockIapSession(string id=null) {
   Id=id??Guid.NewGuid().ToString("N");
   if(!Guid.TryParseExact(Id,"N",out _))throw new InvalidDataException("모의 세션 ID 오류");
   Folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../Temp/MockIap",Id));
   Directory.CreateDirectory(Folder);historyPath=Path.Combine(Folder,"history.json");
   rules=ScriptableObject.CreateInstance<HeartRules>();rules.recover=false;
   try {
    if(id==null){
     Progress=new LocalProgress(rules,Path.Combine(Folder,"progress.json"));
     Progress.Commit(d=>d.cloudOwner=Owner);SaveHistory();
    }
    Reload();
   } catch {UnityEngine.Object.DestroyImmediate(rules);throw;}
  }
  public void Reload(){
   Progress?.DisableServerSave();
   RecoveryReason=null;Progress=null;history=new MockPurchaseHistory();
   try {
    var path=Path.Combine(Folder,"progress.json");
    if(!File.Exists(historyPath)||!File.Exists(path))throw new InvalidDataException("내역 또는 진행도 파일이 없습니다.");
    historySnapshot=File.ReadAllText(historyPath);progressSnapshot=File.ReadAllText(path);
    history=JsonUtility.FromJson<MockPurchaseHistory>(historySnapshot);
    if(history?.entries==null||history.entries.Any(e=>e==null||string.IsNullOrEmpty(e.id)||!e.id.StartsWith("mock-")||string.IsNullOrWhiteSpace(e.productId)||e.coins<=0||!new[]{"지급 대기","지급 시작","지급 완료","취소","실패"}.Contains(e.state))||history.entries.Select(e=>e.id).Distinct().Count()!=history.entries.Count)throw new InvalidDataException("모의 구매 내역 형식 오류입니다.");
    LocalProgress.ValidateSnapshot(progressSnapshot);
    Progress=new LocalProgress(rules,path);
    if(Progress.Data.cloudOwner!=Owner)throw new InvalidDataException("모의 계정 불일치입니다.");
    foreach(var e in history.entries){
     bool marker=Progress.Data.fulfilledIapTransactions.Contains(e.id);
     bool success=e.state=="지급 대기"||e.state=="지급 시작"||e.state=="지급 완료";
     if(success&&!marker)throw new InvalidDataException("구매 지급 이력과 진행도의 지급 기록이 일치하지 않습니다.");
     if(!success&&marker)throw new InvalidDataException("취소/실패 거래에 지급 기록이 있습니다.");
     // Reconcile display only. Opening a session never rewrites recovery evidence.
     if(success&&marker)e.state="지급 완료";
    }
    if(Progress.Data.fulfilledIapTransactions.Any(key=>!history.entries.Any(e=>e.id==key)))throw new InvalidDataException("구매 내역에 없는 지급 기록이 있습니다.");
   } catch(Exception ex){RecoveryReason=ex.Message;if(history?.entries==null)history=new MockPurchaseHistory();}
  }
  void EnsureReady(){
   if(RecoveryRequired)throw new InvalidOperationException(RecoveryReason+" "+RecoveryMessage);
   try {
    if(File.ReadAllText(historyPath)!=historySnapshot||File.ReadAllText(Path.Combine(Folder,"progress.json"))!=progressSnapshot)Reload();
   }catch(Exception ex){RecoveryReason=ex.Message;}
   if(RecoveryRequired||Progress==null)throw new InvalidOperationException(RecoveryReason+" "+RecoveryMessage);
  }
  public MockPurchase Buy(ShopProduct product,string outcome){
   EnsureReady();
   if(product==null||product.method!=PurchaseMethod.InAppPurchase||product.rewardCoins<=0||product.rewardHearts!=0||(product.items?.Length??0)>0||string.IsNullOrWhiteSpace(product.id))throw new InvalidOperationException("현재 모의 결제는 코인 소모성 상품만 지원합니다.");
   if(outcome!="성공"&&outcome!="취소"&&outcome!="실패")throw new InvalidOperationException("모의 결과 오류");
   var e=new MockPurchase{id="mock-"+Guid.NewGuid().ToString("N"),productId=product.id,title=product.title,coins=product.rewardCoins,utc=LocalProgress.UtcNow,state=outcome=="성공"?"지급 대기":outcome};
   history.entries.Add(e);try{SaveHistory();}catch{history.entries.Remove(e);RecoveryReason="구매 내역 저장 결과를 확인해야 합니다.";throw;}
   if(outcome=="성공")Deliver(e.id);
   return e;
  }
  public bool Deliver(string id){
   EnsureReady();
   var e=history.entries.Single(t=>t.id==id);
   if(e.state!="지급 대기"&&e.state!="지급 완료")throw new InvalidOperationException("취소/실패 거래는 지급할 수 없습니다.");
   if(e.state=="지급 완료"&&!Progress.Data.fulfilledIapTransactions.Contains(e.id)){
    RecoveryReason="이미 지급한 거래의 진행도 기록이 없습니다.";throw new InvalidOperationException(RecoveryMessage);
   }
   try {
    if(Progress.Data.fulfilledIapTransactions.Contains(e.id))return false;
    e.state="지급 시작";SaveHistory();
    bool granted=IapGrant.Coins(Progress,Owner,e.id,e.productId,e.coins);
    progressSnapshot=File.ReadAllText(Path.Combine(Folder,"progress.json"));
    e.state="지급 완료";SaveHistory();return granted;
   }catch{RecoveryReason="지급 또는 내역 저장 결과를 확인해야 합니다.";throw;}
  }
  void SaveHistory(){
   File.WriteAllText(historyPath+".tmp",JsonUtility.ToJson(history,true));
   if(File.Exists(historyPath))File.Replace(historyPath+".tmp",historyPath,null);else File.Move(historyPath+".tmp",historyPath);
   historySnapshot=File.ReadAllText(historyPath);
  }
  public void Dispose(){Progress?.DisableServerSave();if(rules!=null)UnityEngine.Object.DestroyImmediate(rules);}
 }
}
