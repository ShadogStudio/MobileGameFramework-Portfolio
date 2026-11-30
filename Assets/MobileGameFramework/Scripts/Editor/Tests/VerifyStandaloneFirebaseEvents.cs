using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Firebase;
using Firebase.RemoteConfig;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using MobileGameFramework.Services;
using MobileGameFramework.Editor;
using System.Threading;
using MobileGameFramework.UI;
public static class VerifyStandaloneFirebaseEvents {
 static string Hash(string path) { using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path))); }
 static void Check(bool ok,string label) { if(!ok)throw new InvalidOperationException(label); }
 public static async Task<string> Main() {
  Check(!EditorApplication.isPlaying,"Do not run in Play Mode");
  var folder=Path.GetFullPath(Path.Combine("Temp","StandaloneFirebaseEvents-"+Guid.NewGuid().ToString("N")));Directory.CreateDirectory(folder);
  var existing=Directory.Exists(Application.persistentDataPath)?Directory.GetFiles(Application.persistentDataPath,"*",SearchOption.AllDirectories).ToDictionary(p=>p,Hash):new Dictionary<string,string>();
  var original=UnityEngine.Object.FindFirstObjectByType<LobbyController>();
  Check(original!=null,"Open lobby reference required");
  var report=new JObject { ["fixtureDirectory"]=folder,["playMode"]=false,["existingFilesChecked"]=existing.Count };
  FirebaseApp app=null;Scene preview=default;bool sceneCreated=false;
  try {
   var session=EventOperatorVault.Load();
   Check(!string.IsNullOrWhiteSpace(session.projectId),"Operator project connection required");
   var admin=new EventRemoteConfigAdmin(new EventOperatorAuth(session));
   using(var cancellation=new CancellationTokenSource(TimeSpan.FromSeconds(90))) {
    var before=await admin.Get(session.projectId,cancellation.Token);
    string originalJson=EventTemplateRules.Events(before.Template);
    var current=GameEvents.Parse(originalJson,Resources.Load<EventSettings>("EventSettings"));
    Check(current.events.Length==3,"Expected existing three events");
    var draft=JObject.Parse(originalJson);draft["revision"]=(int)draft["revision"]+1;
    var registration=(JObject)((JArray)draft["events"]).First(e=>(string)e["type"]=="one_time_gift").DeepClone();
    registration["eventId"]="validation-"+Guid.NewGuid().ToString("N");registration["occurrenceId"]="validation-only";
    ((JArray)draft["events"]).Add(registration);
    var merged=EventTemplateRules.Merge(before.Template,draft.ToString(),Resources.Load<EventSettings>("EventSettings"));
    await admin.Validate(before,merged,cancellation.Token); // validate_only=true; NEVER Publish.
    var after=await admin.Get(session.projectId,cancellation.Token);
    Check(before.Version==after.Version && before.ETag==after.ETag && JToken.DeepEquals(before.Template,after.Template),"Published template changed during validation");
    report["adminGetSucceeded"]=true;report["registrationValidateOnlySucceeded"]=true;report["candidateEvents"]=4;
    report["publishedVersion"]=after.Version;report["publishedTemplateUnchanged"]=true;report["publishRequests"]=0;
    File.WriteAllText(Path.Combine(folder,"published-events.json"),originalJson);
   }
   var configJson=JObject.Parse(File.ReadAllText("Assets/google-services.json"));
   var client=configJson["client"][0];var project=(string)configJson["project_info"]["project_id"];
   Check(project==session.projectId,"Runtime and operator projects differ");
   var options=new AppOptions { ProjectId=project,AppId=(string)client["client_info"]["mobilesdk_app_id"],ApiKey=(string)client["api_key"][0]["current_key"],MessageSenderId=(string)configJson["project_info"]["project_number"] };
   Check(await FirebaseApp.CheckAndFixDependenciesAsync()==DependencyStatus.Available,"Firebase dependencies unavailable");
   app=FirebaseApp.Create(options,"event-preview-"+Guid.NewGuid().ToString("N"));
   var remote=FirebaseRemoteConfig.GetInstance(app);
   await remote.SetConfigSettingsAsync(new ConfigSettings {MinimumFetchIntervalInMilliseconds=1800000,FetchTimeoutInMilliseconds=15000});
   var source=new FirebaseEventSource(folder);
   typeof(FirebaseEventSource).GetField("config",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(source,remote);
   string json=await source.Fetch(LocalProgress.UtcNow);
   Check(remote.Info.LastFetchStatus==LastFetchStatus.Success,"SDK fetch unsuccessful");
   Check(remote.GetValue(EventSettings.RemoteConfigParameter).Source==ValueSource.RemoteValue,"Not a remote value");
   var expected=File.ReadAllText(Path.Combine(folder,"published-events.json"));
   Check(json==expected,"Fetched JSON differs from published approved draft");
   var settings=Resources.Load<EventSettings>("EventSettings");
   var store=new EventConfigStore(settings,Path.Combine(folder,"events-cache.json"));store.Load();store.UseRemote(json);
   Check(store.Document.events.Length==3&&store.Document.events.All(e=>e.enabled&&!e.unmapped),"Expected three enabled mapped events");
   var cached=new EventConfigStore(settings,Path.Combine(folder,"events-cache.json"));cached.Load();
   Check(cached.IsRemote&&cached.Document.events.Length==3,"Isolated cache reload failed");
   preview=EditorSceneManager.NewPreviewScene();sceneCreated=true;
   var root=new GameObject("Isolated live Firebase events");SceneManager.MoveGameObjectToScene(root,preview);
   var lobby=root.AddComponent<LobbyController>();lobby.hearts=original.hearts;
   var progress=new LocalProgress(original.hearts,Path.Combine(folder,"progress-fixture.json"));
   string progressBefore=File.ReadAllText(Path.Combine(folder,"progress-fixture.json"));
   typeof(LobbyController).GetProperty("Progress").SetValue(lobby,progress);
   var content=new GameObject("Events",typeof(RectTransform));content.transform.SetParent(root.transform);lobby.eventContent=content.transform;
   var popup=new GameObject("Popups");popup.transform.SetParent(root.transform);lobby.popups=popup.AddComponent<PopupHost>();lobby.popups.defaultWindow=original.popups.defaultWindow;
   var holder=new GameObject("Inactive service fixture");SceneManager.MoveGameObjectToScene(holder,preview);holder.SetActive(false);
   var service=holder.AddComponent<GameEventService>();var f=BindingFlags.Instance|BindingFlags.NonPublic;
   typeof(GameEventService).GetField("settings",f).SetValue(service,settings);
   typeof(GameEventService).GetField("store",f).SetValue(service,store);
   typeof(GameEventService).GetField("lobby",f).SetValue(service,lobby);
   typeof(GameEventService).GetMethod("Build",f).Invoke(service,null);
   typeof(GameEventService).GetMethod("Refresh",f).Invoke(service,null);
   var icons=content.GetComponentsInChildren<EventIconView>();
   Check(content.activeSelf&&icons.Length==3,"Three event icons not displayed");
   var titles=icons.Select(i=>i.Label.text).ToArray();
   Check(store.Document.events.All(e=>titles.Contains(e.title)),"Event labels missing");
   var views=(Dictionary<string,LobbyEvent>)typeof(GameEventService).GetField("views",f).GetValue(service);
   Check(views.Count==3&&views.Values.All(v=>!string.IsNullOrEmpty(v.rewards)&&v.period.Contains("2026-12-13")),"Missing reward/period display");
   Check(content.GetComponentsInChildren<UnityEngine.UI.Button>().Any(b=>b.name=="RefreshEvents"),"Refresh control missing");
   Check(progressBefore==File.ReadAllText(Path.Combine(folder,"progress-fixture.json")),"UI changed fixture progress");
   Check(progress.Data.eventClaims.Count==0,"Unexpected claim");
   report["project"]=project;report["sdkFetchStatus"]=remote.Info.LastFetchStatus.ToString();report["valueSource"]="RemoteValue";
   report["exactPublishedJsonMatch"]=true;report["revision"]=store.Document.revision;report["displayedTitles"]=new JArray(titles);
   report["runtimeBuildAndRefreshUsed"]=true;report["isolatedCacheReloadPassed"]=true;report["noClaimsExecuted"]=true;
   report["success"]=true;
  } catch(Exception e) { report["success"]=false;report["errorType"]=e.GetType().Name;report["error"]=e.Message;throw; }
  finally {
   if(sceneCreated)EditorSceneManager.ClosePreviewScene(preview);
   app?.Dispose();
   bool unchanged=existing.All(p=>File.Exists(p.Key)&&Hash(p.Key)==p.Value);
   report["existingPersistentFilesUnchanged"]=unchanged;
   File.WriteAllText(Path.Combine(folder,"verification.json"),report.ToString());
   Check(unchanged,"Existing persistent files changed");
  }
  return report.ToString();
 }
}
