using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;
using Newtonsoft.Json.Linq;
using MobileGameFramework.Services;
using MobileGameFramework.Editor;
using MobileGameFramework.UI;
public static class VerifyFirebaseEvents {
    static int count;
    static void Check(bool ok,string name) { if(!ok)throw new Exception(name);count++; }
    static void Reject(Action action,string name) { bool failed=false;try{action();}catch{failed=true;}Check(failed,name); }
    static async Task RejectAsync(Func<Task> action,string name) { bool failed=false;try{await action();}catch{failed=true;}Check(failed,name); }
    sealed class Handler : HttpMessageHandler {
        public Func<HttpRequestMessage,Task<HttpResponseMessage>> Respond;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r,CancellationToken t)=>Respond(r);
    }
    static HttpResponseMessage Response(int code,string body="{}",string etag="\"v1\"") {
        var r=new HttpResponseMessage((HttpStatusCode)code){Content=new StringContent(body)};
        if(etag!=null)r.Headers.TryAddWithoutValidation("ETag",etag);return r;
    }
    public static async Task<string> Main() {
        count=0; var settings=Resources.Load<EventSettings>("EventSettings");
        string folder=Path.GetFullPath(Path.Combine("Temp","FirebaseEvents-"+Guid.NewGuid().ToString("N")));Directory.CreateDirectory(folder);
        string path=Path.Combine(folder,"cache.json");
        var store=new EventConfigStore(settings,path);store.Load();Check(!store.IsRemote,"initial defaults");
        string empty="{\"schemaVersion\":1,\"revision\":0,\"updatedAtUtc\":\"2026-11-29T00:00:00Z\",\"timeZone\":\"Asia/Seoul\",\"events\":[]}";
        store.UseRemote(empty);Check(store.Document.events.Length==0,"empty remote does not revive defaults");
        store=new EventConfigStore(settings,path);store.Load();Check(store.Document.events.Length==0 && store.IsRemote,"empty survives restart");
        foreach(string invalid in new[]{"{broken",empty.Replace("\"schemaVersion\":1","\"schemaVersion\":2"),empty.Replace("\"events\":[]","\"events\":null"),empty.Replace("\"revision\":0","\"revision\":-1"),empty.Replace("\"revision\":0","\"revision\":0,\"revision\":1")}) {
            Reject(()=>store.UseRemote(invalid),"bad remote rejected");Check(File.ReadAllText(path)==empty && store.Document.events.Length==0,"good disk/memory cache preserved");
        }
        var doc=GameEvents.Parse(settings.defaults.text,settings);doc.revision=2;store.UseRemote(JsonUtility.ToJson(doc));
        var changed=GameEvents.Parse(JsonUtility.ToJson(doc),settings);changed.events[0].title="changed";
        Reject(()=>store.UseRemote(JsonUtility.ToJson(changed)),"same revision different payload");
        changed.revision=3;changed.events[0].type="one_time_gift";changed.events[0].days=Array.Empty<EventDay>();changed.events[0].rewards=new[]{new EventReward{kind="coins",itemId="",amount=1}};
        Reject(()=>store.UseRemote(JsonUtility.ToJson(changed)),"type changed rejected");
        File.WriteAllText(path,"broken");store=new EventConfigStore(settings,path);store.Load();Check(store.Document.events.Length==0,"fallback to valid empty backup");
        var original=JObject.Parse("{\"conditions\":[{\"name\":\"keep\",\"expression\":\"true\"}],\"parameters\":{\"other\":{\"defaultValue\":{\"value\":\"keep\"}}},\"parameterGroups\":{\"group\":{\"description\":\"keep\",\"parameters\":{\"another\":{\"defaultValue\":{\"value\":\"yes\"}}}}},\"version\":{\"versionNumber\":\"7\"}}");
        string before=original.ToString();var merged=EventTemplateRules.Merge(original,empty,settings);
        Check(original.ToString()==before,"original immutable");
        Check(JToken.DeepEquals(original["conditions"],merged["conditions"]),"conditions preserved");
        Check(JToken.DeepEquals(original["parameterGroups"],merged["parameterGroups"]),"groups preserved");
        Check(JToken.DeepEquals(original["parameters"]["other"],merged["parameters"]["other"]),"unrelated parameter preserved");
        Check(EventTemplateRules.Events(merged)==empty,"one event parameter");
        var grouped=(JObject)original.DeepClone();grouped["parameterGroups"]["group"]["parameters"][EventSettings.RemoteConfigParameter]=merged["parameters"][EventSettings.RemoteConfigParameter].DeepClone();
        var groupedMerge=EventTemplateRules.Merge(grouped,empty,settings);Check(groupedMerge["parameters"][EventSettings.RemoteConfigParameter]==null && EventTemplateRules.Events(groupedMerge)==empty,"existing group retained");
        var conditional=(JObject)merged.DeepClone();conditional["parameters"][EventSettings.RemoteConfigParameter]["conditionalValues"]=JObject.Parse("{\"keep\":{\"value\":\"{}\"}}");
        Reject(()=>EventTemplateRules.Merge(conditional,empty,settings),"conditional event not silently removed");
        Check(EventOperatorAuth.Challenge("dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk")=="E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM","PKCE RFC vector");
        Check(EventOperatorAuth.ReadCode("state=s&code=a%2Bb","s")=="a+b","callback decode");
        Reject(()=>EventOperatorAuth.ReadCode("state=wrong&code=a","s"),"state mismatch");
        Reject(()=>EventOperatorAuth.ReadCode("state=s&error=access_denied","s"),"consent cancelled");
        var protect=typeof(EventOperatorVault).GetMethod("Protect",BindingFlags.Static|BindingFlags.NonPublic);
        byte[] encrypted=(byte[])protect.Invoke(null,new object[]{Encoding.UTF8.GetBytes("isolated-test-token"),true});
        Check(!Encoding.UTF8.GetString(encrypted).Contains("isolated-test-token"),"DPAPI encrypted");
        Check(Encoding.UTF8.GetString((byte[])protect.Invoke(null,new object[]{encrypted,false}))=="isolated-test-token","DPAPI roundtrip no real credential writes");
        int requests=0;var handlers=new List<Handler>();
        Func<HttpClient> factory=()=>{var h=new Handler();handlers.Add(h);h.Respond=async r=>{
            requests++;Check(r.Headers.Authorization.Parameter=="fake","separate operator token");
            Check(r.Headers.AcceptEncoding.Any(e=>e.Value=="gzip"),"gzip header");
            if(r.Method==HttpMethod.Get)return Response(200,original.ToString(),"\"seven\"");
            Check(r.Headers.GetValues("If-Match").Single()=="\"seven\"","exact If-Match no wildcard");
            var body=JObject.Parse(await r.Content.ReadAsStringAsync());Check(JToken.DeepEquals(body,merged),"reviewed template sent");
            return r.RequestUri.Query.Contains("validate_only=true")?Response(200,body.ToString(),"\"seven-0\""):Response(409);
        };return new HttpClient(h);};
        var api=new EventRemoteConfigAdmin((t,f)=>Task.FromResult("fake"),factory);
        var snap=await api.Get("demo-project",CancellationToken.None);await api.Validate(snap,merged,CancellationToken.None);
        await RejectAsync(async()=>{await api.Publish(snap,merged,CancellationToken.None);},"conflict publish fails");
        Check(requests==3,"no auto overwrite or retry on conflict");
        foreach(int status in new[]{403,429,500}) {
            int calls=0; var failed=new EventRemoteConfigAdmin((t,f)=>Task.FromResult("fake"),()=>new HttpClient(new Handler{Respond=r=>{calls++;return Task.FromResult(Response(status));}}));
            await RejectAsync(async()=>{await failed.Get("demo-project",CancellationToken.None);},"HTTP failure surfaced");Check(calls==1,"no failure loop");
        }
        int accessCalls=0;int httpCalls=0;var renew=new EventRemoteConfigAdmin((t,force)=>{accessCalls++;Check(force==(accessCalls==2),"401 refresh flag");return Task.FromResult("fake");},()=>new HttpClient(new Handler{Respond=r=>Task.FromResult(++httpCalls==1?Response(401):Response(200,original.ToString()))}));
        await renew.Get("demo-project",CancellationToken.None);Check(httpCalls==2,"401 renew once");
        snap.ETag="*";await RejectAsync(async()=>{await api.Publish(snap,merged,CancellationToken.None);},"wildcard rejected");
        var rawTagApi=new EventRemoteConfigAdmin((t,f)=>Task.FromResult("fake"),()=>new HttpClient(new Handler{Respond=r=>{
            if(r.Method==HttpMethod.Get)return Task.FromResult(Response(200,original.ToString(),"etag-opaque"));
            Check(r.Headers.GetValues("If-Match").Single()=="etag-opaque","opaque ETag sent unchanged");
            return Task.FromResult(Response(200,original.ToString(),"etag-opaque-0"));
        }}));
        var rawSnap=await rawTagApi.Get("demo-project",CancellationToken.None);
        Check(rawSnap.ETag=="etag-opaque","unquoted Firebase ETag retained");
        await rawTagApi.Validate(rawSnap,merged,CancellationToken.None);
        long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();File.WriteAllText(Path.Combine(folder,"events-firebase-fetch.txt"),(now+1800).ToString());
        var source=new FirebaseEventSource(folder);Check(!source.Due(now) && source.Due(now+1800),"30 minute schedule survives restart");
        Check(await source.Fetch(now)==null,"manual bypass blocked without SDK request");
        var rules=ScriptableObject.CreateInstance<HeartRules>();var progress=new LocalProgress(rules,Path.Combine(folder,"progress.json"));
        var gift=doc.events.First(e=>e.type=="one_time_gift");long time=GameEvents.Utc(gift.startAtUtc)+1;
        Check(GameEvents.Claim(gift,progress,rules,time)==null,"isolated claim");
        doc.revision++;gift.rewards[0].amount++;store.UseRemote(JsonUtility.ToJson(doc));
        Check(GameEvents.Claim(store.Document.events.First(e=>e.eventId==gift.eventId),progress,rules,time)!=null,"revision/reward edit retains receipt");
        progress=new LocalProgress(rules,Path.Combine(folder,"progress.json"));Check(GameEvents.Record(gift,progress.Data)!=null,"receipt restart");
        UnityEngine.Object.DestroyImmediate(rules);
        return count+" isolated checks passed; no live auth/publish/player data touched. Fixtures: "+folder;
    }
}
