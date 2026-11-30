using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
namespace MobileGameFramework.Services
{
    [Serializable] public sealed class DeletionStatus {
        public string operationId, subjectUid, state, stage, errorCode, createdAt, updatedAt, expiresAt, completedAt, operationToken;
        public int scopeVersion=1, stateVersion, retryAfterSeconds;
        public bool retryable;
    }
    [Serializable] public sealed class DeletionJournal {
        public int version=1;
        public string endpoint, uid, prepareKey, retryKey, operationToken;
        public bool dispatched, unknown;
        public long nextQueryUtc;
        public DeletionStatus status;
        public List<string> blockedUids=new List<string>();
    }
    public interface IDeletionStore { DeletionJournal Load(); void Save(DeletionJournal journal); }
    public interface IDeletionTransport {
        Task<DeletionStatus> Prepare(string endpoint,string bearer,string key);
        Task<DeletionStatus> Confirm(string endpoint,string id,string bearer,string receipt,string key);
        Task<DeletionStatus> Query(string endpoint,string id,string receipt);
        Task<DeletionStatus> Retry(string endpoint,string id,string receipt,string key);
    }
    public sealed class DeletionApiException : Exception {
        public readonly int Code, RetryAfter;
        public DeletionApiException(int code,int retryAfter=0):base("삭제 서비스 응답을 확인하지 못했습니다."){Code=code;RetryAfter=retryAfter;}
    }
    // Durable operation state, independent of popup lifetime and game progress.
    public sealed class AccountDeletionWorkflow {
        readonly IDeletionStore store;
        readonly IDeletionTransport api;
        readonly Func<long> now;
        DeletionJournal journal;
        int failures;
        public bool Busy {get;private set;}
        public bool StorageFault {get;private set;}
        public bool AutomaticQueryBlocked {get;private set;}
        public string Message {get;private set;}
        public event Action Changed;
        public DeletionJournal Snapshot=>Copy(journal);
        public bool HasOperation=>journal?.status!=null;
        public bool CanStartGuest(string owner)=>!Busy && !StorageFault && journal!=null && !journal.unknown &&
            journal.dispatched && !string.IsNullOrEmpty(owner) && journal.uid==owner &&
            journal.status?.subjectUid==owner && journal.status.state=="completed" &&
            !string.IsNullOrWhiteSpace(journal.status.completedAt) && journal.blockedUids.Contains(owner);
        public bool CanQuery=>HasOperation && !Busy && !StorageFault && now()>=journal.nextQueryUtc;
        public bool RetryAvailable=>HasOperation && !Busy && !StorageFault && !journal.unknown && journal.dispatched && journal.status.state=="retry_wait" && journal.status.retryable;
        public bool CanRetry=>CanQuery && RetryAvailable;
        public bool ShouldPoll=>CanQuery && !AutomaticQueryBlocked && Array.IndexOf(new[]{"completed","expired","cancelled","needs_attention"},journal.status.state)<0;
        public bool Blocks(string uid)=>StorageFault || (!string.IsNullOrEmpty(uid) && journal!=null && (journal.blockedUids.Contains(uid) || (journal.uid==uid && journal.dispatched && journal.status?.state!="expired" && journal.status?.state!="cancelled")));
        static T Copy<T>(T value)=>value==null?default:JsonConvert.DeserializeObject<T>(JsonConvert.SerializeObject(value));
        public AccountDeletionWorkflow(IDeletionStore store,IDeletionTransport api,Func<long> clock=null) {
            this.store=store;this.api=api;now=clock??(()=>DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            try {
                journal=store.Load();
                if(journal!=null){
                    if(journal.version!=1 || journal.blockedUids==null || string.IsNullOrEmpty(journal.uid) || string.IsNullOrEmpty(journal.prepareKey))throw new Exception();
                    AccountDeletionClient.ValidateEndpoint(journal.endpoint);
                    if(journal.status!=null){Validate(journal.status,journal.uid,null);if(string.IsNullOrEmpty(journal.operationToken))throw new Exception();}
                    if(journal.dispatched && journal.status==null)throw new Exception();
                    Message="보관된 삭제 작업을 복구했습니다. 상태 조회 후 계속해 주세요.";
                }
            }catch{StorageFault=true;Message="삭제 작업 보안 저장소를 복구해야 합니다. 자동 로그인과 업로드를 중지했습니다.";}
        }
        void Notify(){if(Changed!=null)foreach(Action action in Changed.GetInvocationList())try{action();}catch{}}
        void Save(DeletionJournal value){try{store.Save(Copy(value));journal=value;}catch{StorageFault=true;throw;}}
        public static void Validate(DeletionStatus value,string uid,DeletionStatus previous){
            if(value==null || value.subjectUid!=uid || string.IsNullOrWhiteSpace(value.operationId) || value.operationId.Length>200 || value.scopeVersion!=1 || value.stateVersion<1 || value.retryAfterSeconds<0 || value.retryAfterSeconds>86400)throw new InvalidOperationException("삭제 응답 대상/버전 오류");
            foreach(char c in value.operationId)if(!(c>='a'&&c<='z') && !(c>='A'&&c<='Z') && !(c>='0'&&c<='9') && c!='-' && c!='_')throw new InvalidOperationException("삭제 작업 ID 오류");
            if(Array.IndexOf(new[]{"prepared","queued","processing","retry_wait","needs_attention","completed","expired","cancelled"},value.state)<0)throw new InvalidOperationException("삭제 상태 오류");
            if(value.state=="completed" && string.IsNullOrWhiteSpace(value.completedAt))throw new InvalidOperationException("삭제 완료 증거 누락");
            if(previous!=null && (value.operationId!=previous.operationId || value.stateVersion<previous.stateVersion || (value.stateVersion==previous.stateVersion && value.state!=previous.state) || (previous.state=="completed" && value.state!="completed") || (previous.state!="prepared" && value.state=="prepared")))throw new InvalidOperationException("삭제 상태 역행");
            if(previous!=null && Array.IndexOf(new[]{"queued","processing","retry_wait","needs_attention","completed"},previous.state)>=0 && (value.state=="expired" || value.state=="cancelled"))throw new InvalidOperationException("실행된 삭제 작업은 취소되지 않습니다.");
        }
        void Apply(DeletionStatus status,bool preparing=false){
            Validate(status,journal.uid,preparing?null:journal.status);
            var next=Copy(journal);
            if(journal.status!=null && status.stateVersion>journal.status.stateVersion)next.retryKey=null; // A newer server version acknowledges the previous attempt.
            if(preparing){if(status.state!="prepared" || string.IsNullOrEmpty(status.operationToken))throw new InvalidOperationException("예약 응답 오류");next.operationToken=status.operationToken;}
            next.status=Copy(status);next.status.operationToken=null;next.unknown=false;next.nextQueryUtc=now()+Math.Max(5,status.retryAfterSeconds);
            next.dispatched=Array.IndexOf(new[]{"prepared","expired","cancelled"},status.state)<0;
            if(status.state=="completed" && !next.blockedUids.Contains(next.uid))next.blockedUids.Add(next.uid);
            Save(next);failures=0;AutomaticQueryBlocked=false;
            Message=status.state=="completed"?"서버 계정 삭제 완료. 기기 진행도·설정·결제 원장은 보존됩니다.":"삭제 상태: "+status.state+" · 작업 "+status.operationId;
        }
        void Fail(Exception error){
            var http=error as DeletionApiException;AutomaticQueryBlocked=http!=null && (http.Code==401 || http.Code==403 || http.Code==404);
            Message=StorageFault?"삭제 작업 보안 저장 실패. 자동 진행을 중지했습니다.":AutomaticQueryBlocked?"삭제 작업의 권한·증표·작업 ID 확인이 필요합니다. 삭제 완료 여부는 알 수 없습니다.":"삭제 결과를 확인하지 못했습니다. 새 요청 대신 같은 작업의 상태를 조회해 주세요.";
            if(journal!=null && !StorageFault){var next=Copy(journal);next.unknown=true;int delay=Math.Min(60,5*(1<<Math.Min(failures++,4)));next.nextQueryUtc=now()+Math.Max(delay+new Random().Next(0,4),http?.RetryAfter??0);try{Save(next);}catch{Message="삭제 작업 보안 저장 실패. 자동 진행을 중지했습니다.";}}
        }
        public async Task<string> Prepare(string uid,string bearer,string endpoint,CancellationToken token){
            if(Busy || StorageFault)return "삭제 작업을 먼저 확인해 주세요.";Busy=true;
            try{
                token.ThrowIfCancellationRequested();AccountDeletionClient.ValidateEndpoint(endpoint);
                if(string.IsNullOrEmpty(uid) || string.IsNullOrEmpty(bearer) || Blocks(uid))throw new InvalidOperationException();
                if(journal?.status!=null && Array.IndexOf(new[]{"completed","expired","cancelled"},journal.status.state)<0){
                    if(journal.uid!=uid || journal.endpoint!=endpoint)throw new InvalidOperationException();
                    return journal.status.state=="prepared"?null:"기존 삭제 작업의 상태를 조회해 주세요.";
                }
                if(journal==null || journal.uid!=uid || journal.status!=null)Save(new DeletionJournal{uid=uid,endpoint=endpoint,prepareKey=Guid.NewGuid().ToString("N"),blockedUids=journal?.blockedUids??new List<string>()});
                if(journal.endpoint!=endpoint)throw new InvalidOperationException();
                Apply(await api.Prepare(journal.endpoint,bearer,journal.prepareKey),true);
                token.ThrowIfCancellationRequested();return null;
            }catch(Exception e){Fail(e);return Message;}finally{Busy=false;Notify();}
        }
        public async Task<string> Confirm(string uid,string bearer,CancellationToken token,Action suspend){
            if(Busy || StorageFault || !HasOperation || journal.status.state!="prepared" || journal.uid!=uid || journal.unknown)return "동일 계정으로 재확인하고 삭제 상태를 조회해 주세요.";Busy=true;
            try{
                token.ThrowIfCancellationRequested();if(string.IsNullOrEmpty(bearer))throw new InvalidOperationException();
                var next=Copy(journal);next.dispatched=true;Save(next);
                suspend();Notify();token.ThrowIfCancellationRequested();
                var response=await api.Confirm(journal.endpoint,journal.status.operationId,bearer,journal.operationToken,journal.prepareKey);
                if(response==null || Array.IndexOf(new[]{"queued","processing","retry_wait","needs_attention","completed"},response.state)<0)throw new InvalidOperationException("삭제 접수 확인 실패");
                Apply(response);return null;
            }catch(Exception e){Fail(e);return Message;}finally{Busy=false;Notify();}
        }
        public async Task<string> Query(){
            if(!CanQuery)return "현재 작업을 기다린 뒤 상태를 다시 확인해 주세요.";Busy=true;
            try{Apply(await api.Query(journal.endpoint,journal.status.operationId,journal.operationToken));return null;}
            catch(Exception e){Fail(e);return Message;}finally{Busy=false;Notify();}
        }
        public async Task<string> Retry(){
            if(!CanRetry)return "먼저 상태를 조회하고 서버 재시도 대기 시간을 확인해 주세요.";Busy=true;
            try{
                var next=Copy(journal);if(string.IsNullOrEmpty(next.retryKey))next.retryKey=Guid.NewGuid().ToString("N");Save(next);
                Apply(await api.Retry(journal.endpoint,journal.status.operationId,journal.operationToken,journal.retryKey));
                next=Copy(journal);next.retryKey=null;Save(next);return null;
            }catch(Exception e){Fail(e);return Message;}finally{Busy=false;Notify();}
        }
    }
}
