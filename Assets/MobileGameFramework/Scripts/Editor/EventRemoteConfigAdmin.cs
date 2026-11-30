using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using MobileGameFramework.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
namespace MobileGameFramework.Editor {
    public sealed class EventTemplateSnapshot {
        public JObject Template; public string ETag,Project;
        public string Version=>(string)Template["version"]?["versionNumber"]??"0";
    }
    public static class EventTemplateRules {
        public static JObject Parameters(JObject template,bool create=false) {
            var root=template["parameters"] as JObject;
            JObject found=root?.Property(EventSettings.RemoteConfigParameter)!=null?root:null;
            foreach(var group in (template["parameterGroups"] as JObject)?.Properties()??Enumerable.Empty<JProperty>()) {
                var map=group.Value["parameters"] as JObject;
                if(map?.Property(EventSettings.RemoteConfigParameter)==null) continue;
                if(found!=null) throw new InvalidDataException("중복 이벤트 파라미터"); found=map;
            }
            if(found!=null) return found;
            if(root==null && create) template["parameters"]=root=new JObject();
            return root;
        }
        public static string Events(JObject template) {
            var parameter=Parameters(template)?[EventSettings.RemoteConfigParameter];
            if(parameter==null) return null;
            if(parameter["conditionalValues"] is JObject conditions && conditions.Count>0) throw new InvalidDataException("이벤트 파라미터에 조건부 값이 있습니다. 이 도구는 전역 이벤트만 지원하며 기존 조건을 자동 제거하지 않습니다.");
            return (string)parameter["defaultValue"]?["value"]??throw new InvalidDataException("이벤트 기본값이 문자열이 아닙니다.");
        }
        public static JObject Merge(JObject original,string json,EventSettings settings) {
            var next=GameEvents.Parse(json,settings);
            GameEvents.ValidatePublishingImages(next,settings);
            if(next.events.Any(e=>e.unmapped)) throw new InvalidDataException("등록되지 않은 아이템/아이콘이 있습니다. Unity 설정을 확인하세요.");
            string old=Events(original);
            if(old!=null) EventConfigStore.ValidateTransition(GameEvents.Parse(old,settings),next);
            var merged=(JObject)original.DeepClone();
            var parameters=Parameters(merged,true);
            var value=parameters[EventSettings.RemoteConfigParameter] as JObject??new JObject();
            value["defaultValue"]=new JObject { ["value"]=json };
            value["valueType"]="JSON"; parameters[EventSettings.RemoteConfigParameter]=value;
            merged.Remove("version"); // Server-managed response metadata, not template content.
            long chars=merged.Descendants().OfType<JProperty>().Where(p=>p.Name=="value" && p.Value.Type==JTokenType.String).Sum(p=>(long)((string)p.Value).Length);
            if(chars>1000000) throw new InvalidDataException("전체 파라미터 값 1,000,000자 제한 초과");
            return merged;
        }
        public static string Error(int code) {
            if(code==409 || code==412) return "동시 수정 충돌: 현재 게시본을 다시 불러와 차이를 검토하세요. 강제 덮어쓰기는 하지 않습니다.";
            if(code==403) return "권한 부족 또는 API 비활성: Remote Config 수정 권한과 API 사용 설정을 확인하세요.";
            if(code==401) return "운영자 인증이 만료되었습니다. 다시 로그인하세요.";
            if(code==400) return "템플릿 검증 실패 또는 버전 불일치: 게시본과 입력값을 다시 확인하세요.";
            if(code==429) return "API 요청 제한입니다. 잠시 후 다시 시도하세요.";
            return "Firebase API 실패 (HTTP "+code+"). 게시 요청이었다면 결과가 불명확할 수 있으므로 현재 게시본을 다시 조회하세요.";
        }
    }
    public sealed class EventRemoteConfigAdmin {
        readonly Func<CancellationToken,bool,Task<string>> accessToken;
        readonly Func<HttpClient> httpFactory;
        public EventRemoteConfigAdmin(EventOperatorAuth auth) : this((t,f)=>auth.Access(t,f),EventOperatorAuth.CreateHttp) { }
        public EventRemoteConfigAdmin(Func<CancellationToken,bool,Task<string>> accessToken,Func<HttpClient> httpFactory) { this.accessToken=accessToken; this.httpFactory=httpFactory; }
        static string Url(string project) {
            if(!Regex.IsMatch(project??"","^[a-z][a-z0-9-]{4,28}[a-z0-9]$")) throw new InvalidOperationException("Firebase 프로젝트 ID를 확인하세요.");
            return "https://firebaseremoteconfig.googleapis.com/v1/projects/"+project+"/remoteConfig";
        }
        public async Task<EventTemplateSnapshot> Get(string project,CancellationToken token) => await Send(project,null,null,false,token);
        public async Task Validate(EventTemplateSnapshot snapshot,JObject merged,CancellationToken token) { await Send(snapshot.Project,merged,snapshot.ETag,true,token); }
        public async Task<EventTemplateSnapshot> Publish(EventTemplateSnapshot snapshot,JObject merged,CancellationToken token) => await Send(snapshot.Project,merged,snapshot.ETag,false,token);
        async Task<EventTemplateSnapshot> Send(string project,JObject body,string etag,bool validate,CancellationToken token) {
            if(body!=null && (string.IsNullOrWhiteSpace(etag) || etag=="*")) throw new InvalidOperationException("읽어 온 ETag가 필요합니다.");
            for(int attempt=0;attempt<2;attempt++) {
                string access=await accessToken(token,attempt>0);
                using(var http=httpFactory()) using(var request=new HttpRequestMessage(body==null?HttpMethod.Get:HttpMethod.Put,Url(project)+(validate?"?validate_only=true":""))) {
                    request.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",access);
                    request.Headers.AcceptEncoding.ParseAdd("gzip");
                    if(body!=null) { request.Headers.TryAddWithoutValidation("If-Match",etag); request.Content=new StringContent(body.ToString(Formatting.None),Encoding.UTF8,"application/json"); }
                    using(var response=await http.SendAsync(request,token)) {
                        if((int)response.StatusCode==401 && attempt==0) continue;
                        if(!response.IsSuccessStatusCode) throw new InvalidOperationException(EventTemplateRules.Error((int)response.StatusCode));
                        string text=await response.Content.ReadAsStringAsync();
                        if(text.Length>5000000) throw new InvalidDataException("템플릿 크기 초과");
                        // Firebase can return an opaque unquoted ETag that the typed .NET
                        // ETag parser ignores. Preserve the wire value for If-Match.
                        string tag=response.Headers.TryGetValues("ETag",out var tags)?tags.SingleOrDefault():null;
                        if(string.IsNullOrEmpty(tag)) throw new InvalidDataException("ETag 없는 응답. 게시했다면 현재 게시본을 다시 조회하세요.");
                        return new EventTemplateSnapshot { Project=project,ETag=tag,Template=JObject.Parse(text) };
                    }
                }
            }
            throw new InvalidOperationException("운영자 재로그인이 필요합니다.");
        }
    }
}

