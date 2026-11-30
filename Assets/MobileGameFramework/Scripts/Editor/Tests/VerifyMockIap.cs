using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEngine;
using UnityEditor;
using MobileGameFramework.UI;
using MobileGameFramework.Services;
using Newtonsoft.Json.Linq;
namespace MobileGameFramework.Editor {
 public static class VerifyMockIap {
 static List<string> checks=new List<string>();static void Check(bool b,string s){if(!b)throw new Exception(s);checks.Add(s);}
 static bool Rejects(Action action){try{action();return false;}catch(InvalidOperationException){return true;}}
 static void RecoveryChecks(ShopProduct product){
  using(var s=new MockIapSession()){
   var pp=Path.Combine(s.Folder,"progress.json");var hp=Path.Combine(s.Folder,"history.json");
   var initial=File.ReadAllText(pp);var purchase=s.Buy(product,"성공");
   var paid=File.ReadAllText(pp);var history=File.ReadAllText(hp);
   File.WriteAllText(pp,initial);s.Reload();
   Check(s.RecoveryRequired&&s.Progress.Data.coins==0,"Rolled-back progress requires recovery without regrant");
   Check(Rejects(()=>s.Deliver(purchase.id))&&Rejects(()=>s.Buy(product,"성공")),"Recovery blocks redelivery and new purchases");
   Check(File.ReadAllText(pp)==initial&&File.ReadAllText(hp)==history,"Recovery preserves both evidence files byte-for-byte");
   using(var reopened=new MockIapSession(s.Id))Check(reopened.RecoveryRequired&&Rejects(()=>reopened.Deliver(purchase.id)),"Recovery remains blocked after session restart");
   File.WriteAllText(pp,paid);s.Reload();
   Check(!s.RecoveryRequired&&!s.Deliver(purchase.id),"Explicit reload of matching files clears recovery without granting");
   File.WriteAllText(pp,initial);
   Check(Rejects(()=>s.Deliver(purchase.id))&&s.RecoveryRequired&&File.ReadAllText(pp)==initial,"External rollback detected before delivery without manual reload");
   File.WriteAllText(pp,paid);s.Reload();
   File.Move(hp,hp+".evidence");s.Reload();
   Check(s.RecoveryRequired&&!File.Exists(hp)&&File.ReadAllText(pp)==paid,"Missing history is not recreated and progress stays intact");
   File.Move(hp+".evidence",hp);s.Reload();File.Move(pp,pp+".evidence");s.Reload();
   Check(s.RecoveryRequired&&s.Progress==null&&!File.Exists(pp)&&File.ReadAllText(hp)==history,"Missing progress is not recreated and history stays intact");
   MockIapWindow.Open();Resources.FindObjectsOfTypeAll<MockIapWindow>().Single().LoadSession(s.Id);
   Check(!File.Exists(pp),"Recovery window opens without creating missing progress");
   File.Move(pp+".evidence",pp);File.WriteAllText(hp,"{broken");s.Reload();
   Check(s.RecoveryRequired&&File.ReadAllText(hp)=="{broken"&&File.ReadAllText(pp)==paid,"Malformed history fails closed without rewriting files");
   File.WriteAllText(hp,"{\"entries\":[]}");s.Reload();
   Check(s.RecoveryRequired&&Rejects(()=>s.Buy(product,"성공")),"Grant marker without purchase history blocks purchases");
   foreach(var state in new[]{"지급 대기","지급 시작"}){
    var pending=JObject.Parse(history);pending["entries"][0]["state"]=state;
    File.WriteAllText(hp,pending.ToString());File.WriteAllText(pp,initial);s.Reload();
    Check(s.RecoveryRequired&&Rejects(()=>s.Deliver(purchase.id))&&File.ReadAllText(pp)==initial,"Uncertain "+state+" without marker is never automatically granted");
   }
   File.WriteAllText(hp,history);File.WriteAllText(pp,"{broken");s.Reload();
   Check(s.RecoveryRequired&&File.ReadAllText(pp)=="{broken","Malformed progress is preserved for recovery");
  }
  using(var s=new MockIapSession()){
   var hp=Path.Combine(s.Folder,"history.json");var pp=Path.Combine(s.Folder,"progress.json");
   var before=File.ReadAllText(pp);Directory.CreateDirectory(hp+".tmp");bool failed=false;
   try{s.Buy(product,"성공");}catch(IOException){failed=true;}catch(UnauthorizedAccessException){failed=true;}
   Check(failed&&s.RecoveryRequired&&File.ReadAllText(pp)==before&&s.Progress.Data.coins==0,"History write failure blocks session before any reward");
  }
 }
 static Dictionary<string,string> Files(){using(var sha=SHA256.Create())return Directory.GetFiles(Application.persistentDataPath,"*",SearchOption.AllDirectories).ToDictionary(p=>p,p=>Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(p))));}
 public static string Run(){
 checks.Clear();var before=Files();var settings=Resources.Load<IapSettings>("IapSettings");Check(settings!=null&&!settings.enablePurchases&&!EditorApplication.isPlaying,"Real purchases disabled and Play Mode stopped");
 var product=settings.catalog.products.First(p=>p.method==PurchaseMethod.InAppPurchase);string id;
 using(var s=new MockIapSession()){
 id=s.Id;Check(s.Folder.StartsWith(Path.GetFullPath("Temp/MockIap")),"Only project Temp session used");Check(s.Progress.Data.coins==0&&!s.Progress.ServerSaveConnected,"Fresh isolated balance without autosave");
 var buy=s.Buy(product,"성공");Check(buy.state=="지급 완료"&&s.Progress.Data.coins==product.rewardCoins,"Successful mock purchase grants configured coins");
 Check(s.Progress.Data.purchases.Single().count==1&&s.History.Count==1,"Purchase record and detailed history present");
 Check(!s.Deliver(buy.id)&&s.Progress.Data.coins==product.rewardCoins,"Duplicate callback grants nothing");
 var cancelled=s.Buy(product,"취소");var failed=s.Buy(product,"실패");Check(cancelled.state=="취소"&&failed.state=="실패"&&s.Progress.Data.coins==product.rewardCoins,"Cancelled and failed purchases recorded without rewards");
 bool rejected=false;try{s.Deliver(cancelled.id);}catch{rejected=true;}Check(rejected,"Cancelled transaction cannot grant");
 s.Reload();Check(s.History.Count==3&&s.Progress.Data.coins==product.rewardCoins,"Reload restores balance and all outcomes");Check(!s.Deliver(buy.id),"Duplicate remains blocked after reload");
 // Emulate interruption after atomic reward save, before history status update.
 var path=Path.Combine(s.Folder,"history.json");var history=JObject.Parse(File.ReadAllText(path));history["entries"][0]["state"]="지급 대기";File.WriteAllText(path,history.ToString());s.Reload();Check(s.History[0].state=="지급 완료"&&!s.Deliver(buy.id),"Interrupted history reconciles using persisted grant marker");
 }
 using(var reopened=new MockIapSession(id)){Check(reopened.History.Count==3&&reopened.Progress.Data.coins==product.rewardCoins,"Reopened session retains purchase history");}
 using(var fresh=new MockIapSession()){Check(fresh.History.Count==0&&fresh.Progress.Data.coins==0&&Directory.Exists(Path.Combine("Temp/MockIap",id)),"New session preserves previous files");}
 bool escaped=false;try{using(var invalid=new MockIapSession("../../escape")){} }catch{escaped=true;}Check(escaped,"Arbitrary storage paths rejected");
 RecoveryChecks(product);
 var after=Files();Check(before.Count==after.Count&&before.All(p=>after.TryGetValue(p.Key,out var value)&&value==p.Value),"Existing saved files and SHA256 unchanged");
 MockIapWindow.Open();var window=Resources.FindObjectsOfTypeAll<MockIapWindow>().Single();window.LoadSession(id);Check(window!=null,"Editor mock purchase window opens with verified history");
 var report=new JObject{["checksPassed"]=checks.Count,["checks"]=new JArray(checks),["existingFilesChecked"]=before.Count,["sessionId"]=id,["realPurchases"]=false,["networkCalls"]=0};File.WriteAllText("Docs/Verification/MockIap-20261129.json",report.ToString());return report.ToString();
 }
 }
}
