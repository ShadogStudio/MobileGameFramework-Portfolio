using System;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine.Networking;
namespace MobileGameFramework.Services {
 public sealed class AccountDeletionClient : IDeletionTransport {
  public static void ValidateEndpoint(string endpoint) {
   if(!Uri.TryCreate(endpoint,UriKind.Absolute,out var uri)||uri.Scheme!="https"||!string.IsNullOrEmpty(uri.UserInfo)||!string.IsNullOrEmpty(uri.Query)||!string.IsNullOrEmpty(uri.Fragment))throw new InvalidOperationException("삭제 API HTTPS 주소를 확인해 주세요.");
  }
  public Task<DeletionStatus> Prepare(string endpoint,string bearer,string key)=>Send(endpoint,"POST",bearer,null,key,"{\"scopeVersion\":1}");
  public Task<DeletionStatus> Confirm(string endpoint,string id,string bearer,string receipt,string key)=>Send(Route(endpoint,id)+"/confirm","POST",bearer,receipt,key,"{}");
  public Task<DeletionStatus> Query(string endpoint,string id,string receipt)=>Send(Route(endpoint,id),"GET",null,receipt,null,null);
  public Task<DeletionStatus> Retry(string endpoint,string id,string receipt,string key)=>Send(Route(endpoint,id)+"/retry","POST",null,receipt,key,"{}");
  static string Route(string endpoint,string id){ValidateEndpoint(endpoint);if(string.IsNullOrEmpty(id))throw new InvalidOperationException();return endpoint.TrimEnd('/')+"/"+Uri.EscapeDataString(id);}
  public static DeletionStatus Parse(string json){
   if(string.IsNullOrEmpty(json)||json.Length>16384)throw new InvalidOperationException("삭제 응답 크기 오류");
   var obj=JObject.Parse(json,new JsonLoadSettings{DuplicatePropertyNameHandling=DuplicatePropertyNameHandling.Error});
   foreach(string name in new[]{"operationId","subjectUid","scopeVersion","state","stateVersion"})if(obj[name]==null||obj[name].Type==JTokenType.Null)throw new InvalidOperationException("삭제 응답 누락");
   return obj.ToObject<DeletionStatus>();
  }
  static async Task<DeletionStatus> Send(string url,string method,string bearer,string receipt,string key,string body){
   ValidateEndpoint(url);
   using(var request=new UnityWebRequest(url,method)){
    request.downloadHandler=new DownloadHandlerBuffer();request.redirectLimit=0;request.timeout=30;
    if(body!=null){request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));request.SetRequestHeader("Content-Type","application/json");}
    if(bearer!=null)request.SetRequestHeader("Authorization","Bearer "+bearer);
    if(receipt!=null)request.SetRequestHeader("X-Deletion-Token",receipt);
    if(key!=null)request.SetRequestHeader("Idempotency-Key",key);
    request.SetRequestHeader("Cache-Control","no-store");
    var operation=request.SendWebRequest();while(!operation.isDone)await Task.Yield();
    if(request.result!=UnityWebRequest.Result.Success){
     int delay=0;var header=request.GetResponseHeader("Retry-After");
     if(!int.TryParse(header,out delay)&&DateTimeOffset.TryParse(header,out var date))delay=(int)Math.Max(0,(date-DateTimeOffset.UtcNow).TotalSeconds);
     throw new DeletionApiException((int)request.responseCode,Math.Max(0,Math.Min(86400,delay)));
    }
    return Parse(request.downloadHandler.text);
   }
  }
 }
}
