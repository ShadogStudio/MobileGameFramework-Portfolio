using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using MobileGameFramework.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
namespace MobileGameFramework.Editor {
    public sealed class EventDraft : ScriptableObject { public EventDocument document; }
    public sealed class EventSettingsWindow : EditorWindow {
        EventOperatorAuth auth; EventRemoteConfigAdmin api; EventTemplateSnapshot baseline;
        EventDraft draft; SerializedObject serialized;
        JObject prepared; string preparedJson;
        CancellationTokenSource operation; bool busy,publishing,review,localSettings;
        string status="운영자 로그인과 프로젝트 연결 후 게시본을 불러오세요.";
        string clientId="",clientSecret="",project="";
        Vector2 scroll,reviewScroll;
        EventSettings Settings=>Resources.Load<EventSettings>("EventSettings");
        [MenuItem("Tools/Mobile Game Framework/이벤트 설정")]
        public static void Open() { var w=GetWindow<EventSettingsWindow>("Firebase 이벤트 운영"); w.minSize=new Vector2(620,480); }
        void OnEnable() {
            try { auth=new EventOperatorAuth(EventOperatorVault.Load()); api=new EventRemoteConfigAdmin(auth); clientId=auth.Session.clientId; clientSecret=auth.Session.clientSecret; project=auth.Session.projectId; }
            catch { status="운영자 저장소를 열지 못했습니다. 동일 Windows 사용자 및 DPAPI 접근을 확인하세요."; }
            titleContent=new GUIContent("Firebase 이벤트 운영");
            draft=CreateInstance<EventDraft>(); draft.hideFlags=HideFlags.HideAndDontSave;
            if(Settings!=null) draft.document=GameEvents.Parse(Settings.defaults.text,Settings);
            serialized=new SerializedObject(draft);
            AssemblyReloadEvents.beforeAssemblyReload+=Cancel;
        }
        void Cancel() { operation?.Cancel(); }
        void OnDisable() { AssemblyReloadEvents.beforeAssemblyReload-=Cancel; Cancel(); if(draft!=null) DestroyImmediate(draft); }
        void Button(string label,Action action,bool enabled=true) {
            using(new EditorGUI.DisabledScope(!enabled)) if(GUILayout.Button(label,GUILayout.Height(26))) EditorApplication.delayCall+=()=>{ if(this!=null) action(); };
        }
        async void Run(Func<CancellationToken,Task> action,bool publish=false) {
            if(busy) return; busy=true; publishing=publish; operation=new CancellationTokenSource(); Repaint();
            try { await action(operation.Token); }
            catch(OperationCanceledException) { status=publish?"게시 결과 불명: 게시본을 다시 조회하세요. 창 닫기는 서버 게시 취소가 아닙니다.":"작업이 취소되었거나 인증 대기 시간이 만료됐습니다."; }
            catch(Exception e) { status=e is InvalidOperationException || e is InvalidDataException ? e.Message : (publish?"게시 결과를 확인하지 못했습니다. 자동 재게시하지 말고 게시본을 다시 조회하세요.":"네트워크/인증/로컬 저장 실패. 설정과 연결을 확인하세요."); }
            finally { if(publish) { baseline=null; prepared=null; review=false; } operation.Dispose(); operation=null; busy=publishing=false; if(this!=null) Repaint(); }
        }
        void Invalidate() { prepared=null; review=false; }
        void SetDraft(string json) { draft.document=GameEvents.Parse(json,Settings); serialized.Update(); Invalidate(); }
        string Json()=>JsonUtility.ToJson(draft.document,true);
        string DraftPath {
            get { string key=string.IsNullOrEmpty(project)?"unconnected":System.Text.RegularExpressions.Regex.Replace(project,"[^a-zA-Z0-9_-]","_"); return Path.Combine(EventOperatorVault.DirectoryPath,"draft-"+key+".json"); }
        }
        void AddEvent(string type) {
            var e=new GameEvent { eventId="event_"+Guid.NewGuid().ToString("N").Substring(0,8),occurrenceId="round_1",type=type,title="새 이벤트",description="이벤트 설명",enabled=false,iconKey=type=="attendance_7day"?"attendance":type=="stage_milestone"?"stage":"gift",startAtUtc=DateTime.UtcNow.Date.ToString("yyyy-MM-ddTHH:mm:ssZ"),endAtUtc=DateTime.UtcNow.Date.AddDays(14).ToString("yyyy-MM-ddTHH:mm:ssZ"),targetStage=type=="stage_milestone"?3:0,rewards=Array.Empty<EventReward>(),days=Array.Empty<EventDay>() };
            if(type=="attendance_7day") { e.days=new EventDay[7];for(int i=0;i<7;i++)e.days[i]=new EventDay {day=i+1,rewards=new[]{new EventReward {kind="coins",itemId="",amount=100}}}; }
            else e.rewards=new[]{new EventReward {kind="coins",itemId="",amount=100}};
            var list=new System.Collections.Generic.List<GameEvent>(draft.document.events);list.Add(e);draft.document.events=list.ToArray();serialized.Update();Invalidate();
        }
        void SaveConnection() {
            if(auth==null) throw new InvalidOperationException("운영자 저장소를 사용할 수 없습니다.");
            bool changed=auth.Session.clientId!=clientId || auth.Session.clientSecret!=clientSecret;
            if(changed) auth.Logout();
            auth.Session.clientId=clientId.Trim(); auth.Session.clientSecret=clientSecret.Trim(); auth.Session.projectId=project.Trim();
            clientId=auth.Session.clientId; project=auth.Session.projectId;
            EventOperatorVault.Save(auth.Session); baseline=null; Invalidate(); status="연결 설정을 프로젝트 밖 DPAPI 저장소에 저장했습니다.";
        }
        void OnGUI() {
            if(draft==null || draft.document==null) { EditorGUILayout.HelpBox("EventSettings/내장 JSON을 확인하세요.",MessageType.Error); return; }
            using(var view=new EditorGUILayout.ScrollViewScope(scroll)) {
                scroll=view.scrollPosition;
                EditorGUILayout.Space(8);
                EditorGUILayout.LabelField("Firebase 이벤트 운영",EditorStyles.largeLabel);
                EditorGUILayout.HelpBox("게임 로그인과 분리된 운영자 인증입니다. 수정 권한은 Firebase IAM에서 결정됩니다. 입력/초안 저장은 게시하지 않습니다.",MessageType.Info);
                EditorGUILayout.HelpBox("운영자 로그인은 cloud-platform 범위를 요청합니다. Remote Config보다 넓으며 계정 IAM 권한 내 다른 Cloud 리소스에도 접근할 수 있습니다. 운영 전용 계정에는 최소 IAM 권한을 권장합니다. 이 도구는 이벤트 Remote Config API만 호출합니다.",MessageType.Warning);
                EditorGUILayout.LabelField("연결 계정",string.IsNullOrEmpty(auth?.Session.email)?"로그인 안 됨":auth.Session.email);
                EditorGUILayout.LabelField("연결 프로젝트",baseline?.Project??"연결 확인 전");
                using(new EditorGUI.DisabledScope(busy)) {
                    EditorGUI.BeginChangeCheck();
                    clientId=EditorGUILayout.TextField("Desktop OAuth client ID",clientId);
                    clientSecret=EditorGUILayout.PasswordField("Desktop secret (선택)",clientSecret);
                    project=EditorGUILayout.TextField("Firebase 프로젝트 ID",project);
                    if(EditorGUI.EndChangeCheck()) { baseline=null; Invalidate(); }
                    Button("연결 설정 저장 (이 PC만)",()=>Run(t=>{SaveConnection();return Task.CompletedTask;}));
                    using(new EditorGUILayout.HorizontalScope()) {
                        Button("운영자 로그인",()=>Run(async t=>{ SaveConnection(); status="기본 브라우저에서 Google 인증을 완료하세요 (3분)."; await auth.Login(t); status="인증 완료. 프로젝트의 게시본을 불러와 권한을 확인하세요."; }),auth!=null && EventOperatorVault.Supported);
                        Button("로그아웃",()=>Run(t=>{auth.Logout();baseline=null;Invalidate();status="이 PC의 운영자 토큰을 제거했습니다. Google 동의 철회는 Google 계정에서 별도로 할 수 있습니다.";return Task.CompletedTask;}),auth!=null);
                    }
                    Button("프로젝트 연결 · 현재 게시본 불러오기",()=>Run(async t=>{
                        if(!EditorUtility.DisplayDialog("초안 교체","현재 초안을 게시본으로 교체합니다. 필요한 초안은 먼저 저장하세요.","불러오기","취소")) return;
                        SaveConnection(); var loaded=await api.Get(project,t); string json=EventTemplateRules.Events(loaded.Template);
                        if(json!=null) SetDraft(json);
                        baseline=loaded; draft.document.revision=Math.Max(draft.document.revision,json==null?0:GameEvents.Parse(json,Settings).revision)+1;
                        Invalidate();status="게시본 버전 "+loaded.Version+" 로드. 읽기 성공만으로 수정 권한을 보장하지 않으며 게시 전 서버 검증에서 확인합니다.";
                    }),auth!=null);
                }
                if(busy) { EditorGUILayout.LabelField(publishing?"게시 중 · 결과 확인 전 재게시하지 마세요":"처리 중…"); Button("로그인/조회 취소",Cancel,!publishing); }
                EditorGUILayout.HelpBox(status,MessageType.Info);
                EditorGUILayout.LabelField("게시본 버전",baseline?.Version??"미조회");
                EditorGUILayout.LabelField("최근 게시 시각",(string)baseline?.Template["version"]?["updateTime"]??"미조회");
                EditorGUILayout.LabelField("파라미터",EventSettings.RemoteConfigParameter);
                using(new EditorGUI.DisabledScope(busy)) {
                    using(new EditorGUILayout.HorizontalScope()) {
                        Button("초안 저장",()=>Run(t=>{Directory.CreateDirectory(EventOperatorVault.DirectoryPath);File.WriteAllText(DraftPath,Json());status="로컬 초안 저장 완료 (미게시)";return Task.CompletedTask;}));
                        Button("초안 열기",()=>Run(t=>{SetDraft(File.ReadAllText(DraftPath));status="로컬 초안 로드 (미게시)";return Task.CompletedTask;}));
                        Button("JSON 가져오기",()=>Run(t=>{string p=EditorUtility.OpenFilePanel("이벤트 JSON 명시적 가져오기","","json");if(p!="")SetDraft(File.ReadAllText(p));return Task.CompletedTask;}));
                        Button("JSON 내보내기",()=>Run(t=>{string p=EditorUtility.SaveFilePanel("이벤트 JSON 내보내기","","events","json");if(p!="")File.WriteAllText(p,Json());return Task.CompletedTask;}));
                    }
                    EditorGUILayout.Space(); EditorGUILayout.LabelField("이벤트 초안",EditorStyles.boldLabel);
                    EditorGUILayout.HelpBox("Image Id: 이벤트는 대표 이미지, Days의 Image Id는 날짜별 카드 이미지입니다. EventSettings > Images에 같은 ID와 Sprite를 등록하세요. 빈 값은 이미지 제거, 이미지 파일 자체는 JSON에 포함하지 않습니다. 새 이미지가 포함된 게임 빌드를 먼저 배포하세요. 구버전 앱은 새 필드를 거부할 수 있습니다.",MessageType.Info);
                    EditorGUILayout.HelpBox("날짜는 UTC ISO 8601(Z). 게임은 한국 시간 자정 기준입니다. 기존 eventId/occurrenceId를 유지하면 보상을 바꿔도 수령 기록이 초기화되지 않습니다. 새 occurrenceId는 새 지급 회차입니다.",MessageType.None);
                    using(new EditorGUILayout.HorizontalScope()) {
                        Button("+ 7일 접속",()=>AddEvent("attendance_7day"));
                        Button("+ 1회 선물",()=>AddEvent("one_time_gift"));
                        Button("+ 스테이지 달성",()=>AddEvent("stage_milestone"));
                    }
                    serialized.Update(); EditorGUI.BeginChangeCheck();
                    var doc=serialized.FindProperty("document");
                    EditorGUILayout.PropertyField(doc.FindPropertyRelative("revision"),new GUIContent("이벤트 revision"));
                    EditorGUILayout.PropertyField(doc.FindPropertyRelative("events"),new GUIContent("이벤트 · Size/+로 추가, 펼쳐서 날짜별 복수 보상 편집"),true);
                    if(EditorGUI.EndChangeCheck()) { serialized.ApplyModifiedProperties(); Invalidate(); }
                    else serialized.ApplyModifiedProperties();
                    Button("초안 로컬 검사 (게시하지 않음)",()=>Run(t=>{
                        var checkedDoc=GameEvents.Parse(Json(),Settings);
                        GameEvents.ValidatePublishingImages(checkedDoc,Settings);
                        if(System.Array.Exists(checkedDoc.events,e=>e.unmapped)) throw new InvalidDataException("등록되지 않은 아이템/아이콘을 확인하세요.");
                        status="로컬 JSON 검사 통과 · "+checkedDoc.events.Length+"개 이벤트. 서버 게시 검증은 프로젝트 연결 후 진행하세요.";return Task.CompletedTask;
                    }));
                    Button("검증 · 변경 내용 확인",()=>Run(async t=>{
                        Invalidate();
                        if(baseline==null || baseline.Project!=project) throw new InvalidOperationException("먼저 대상 프로젝트의 게시본을 불러오세요.");
                        draft.document.updatedAtUtc=DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
                        preparedJson=Json(); prepared=EventTemplateRules.Merge(baseline.Template,preparedJson,Settings);
                        await api.Validate(baseline,prepared,t); review=true; status="로컬/서버 검증 통과. 아래 변경 내용과 대상 프로젝트를 확인 후 명시적으로 게시하세요.";
                    }),baseline!=null);
                    if(review && prepared!=null) {
                        EditorGUILayout.LabelField("게시 전 비교 · "+baseline.Project+" / 기반 버전 "+baseline.Version,EditorStyles.boldLabel);
                        using(var rv=new EditorGUILayout.ScrollViewScope(reviewScroll,GUILayout.Height(240))) {
                            reviewScroll=rv.scrollPosition;
                            EditorGUILayout.LabelField("현재 게시된 이벤트"); var oldJson=EventTemplateRules.Events(baseline.Template)??"(파라미터 없음)"; EditorGUILayout.SelectableLabel(oldJson,EditorStyles.textArea,GUILayout.Height(Mathf.Max(80,EditorStyles.textArea.CalcHeight(new GUIContent(oldJson),position.width-70))));
                            EditorGUILayout.LabelField("게시할 이벤트"); EditorGUILayout.SelectableLabel(preparedJson,EditorStyles.textArea,GUILayout.Height(Mathf.Max(80,EditorStyles.textArea.CalcHeight(new GUIContent(preparedJson),position.width-70))));
                        }
                        Button("확인한 변경 내용을 Remote Config에 게시",()=>{
                            if(!review || prepared==null || baseline==null) return;
                            if(!EditorUtility.DisplayDialog("실제 Remote Config 게시",baseline.Project+"\n기반 템플릿 버전 "+baseline.Version+"\n"+EventSettings.RemoteConfigParameter+"만 변경합니다. 새 회차 ID는 새 보상 지급을 허용합니다.","게시","취소")) return;
                            var snapshot=baseline; var body=(JObject)prepared.DeepClone();
                            Run(async t=>{var result=await api.Publish(snapshot,body,t);status="게시 완료 · "+result.Project+" / 버전 "+result.Version+" / "+(string)result.Template["version"]?["updateTime"]+". 다음 편집 전 게시본을 다시 불러오세요.";},true);
                        });
                    }
                    localSettings=EditorGUILayout.Foldout(localSettings,"Unity 로컬 아이템·아이콘·이미지 등록 정보 (게시 대상 아님)");
                    if(localSettings && Settings!=null) { EditorGUILayout.LabelField("아이템",string.Join(", ",Array.ConvertAll(Settings.items,i=>i.id)));EditorGUILayout.LabelField("아이콘",string.Join(", ",Settings.iconKeys)); EditorGUILayout.LabelField("이미지 ID",string.Join(", ",Array.ConvertAll(Settings.images ?? Array.Empty<EventIconBinding>(),i=>i?.id ?? "(빈 항목)"))); Button("EventSettings 에셋 선택 · Images에서 ID/Sprite 등록",()=>Selection.activeObject=Settings); }
                }
                EditorGUILayout.HelpBox("에디터 Play는 자동 외부 fetch를 하지 않습니다. 모바일 게임은 에디터와 무관하게 Firebase SDK로 30분 간격 조회합니다. 실제 인증/게시 검증은 대상 확인 후 진행하세요.",MessageType.None);
            }
        }
    }
}





