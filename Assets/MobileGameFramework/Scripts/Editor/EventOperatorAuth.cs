using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;
namespace MobileGameFramework.Editor {
    public sealed class EventOperatorAuth {
        public readonly OperatorSession Session;
        public EventOperatorAuth(OperatorSession session) { Session=session; }
        public static HttpClient CreateHttp()=>new HttpClient(new HttpClientHandler { AllowAutoRedirect=false, AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate }) { Timeout=TimeSpan.FromSeconds(30) };
        static string RandomKey() { var b=new byte[32]; using(var rng=RandomNumberGenerator.Create()) rng.GetBytes(b); return Base64(b); }
        static string Base64(byte[] b)=>Convert.ToBase64String(b).TrimEnd('=').Replace('+','-').Replace('/','_');
        public static string Challenge(string verifier) { using(var sha=SHA256.Create()) return Base64(sha.ComputeHash(Encoding.ASCII.GetBytes(verifier))); }
        public static Dictionary<string,string> ParseQuery(string query)=>query.TrimStart('?').Split('&').Where(x=>x.Contains("=")).Select(x=>x.Split(new[]{'='},2)).ToDictionary(x=>Uri.UnescapeDataString(x[0]),x=>Uri.UnescapeDataString(x[1].Replace('+',' ')));
        public static string ReadCode(string query,string state) {
            var values=ParseQuery(query);
            if(!values.TryGetValue("state",out var returned) || returned!=state) throw new InvalidOperationException("OAuth state 불일치");
            if(values.ContainsKey("error")) throw new OperationCanceledException("Google 인증이 취소되었거나 거부되었습니다.");
            if(!values.TryGetValue("code",out var code) || string.IsNullOrEmpty(code)) throw new InvalidOperationException("인증 코드 없음");
            return code;
        }
        public async Task Login(CancellationToken cancellation) {
            if(!EventOperatorVault.Supported || !Session.clientId.EndsWith(".apps.googleusercontent.com",StringComparison.Ordinal)) throw new InvalidOperationException("Windows에서 Desktop OAuth 클라이언트 ID를 설정하세요.");
            ClearTokens(); EventOperatorVault.Save(Session);
            string verifier=RandomKey(),state=RandomKey();
            using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancellation)) {
                timeout.CancelAfter(TimeSpan.FromMinutes(3)); var token=timeout.Token;
                var listener=new TcpListener(IPAddress.Loopback,0); listener.Start(2);
                try {
                    int port=((IPEndPoint)listener.LocalEndpoint).Port;
                    string redirect="http://127.0.0.1:"+port+"/";
                    var args=new Dictionary<string,string> { ["client_id"]=Session.clientId,["redirect_uri"]=redirect,["response_type"]="code",["scope"]="openid email https://www.googleapis.com/auth/cloud-platform",["state"]=state,["code_challenge"]=Challenge(verifier),["code_challenge_method"]="S256",["access_type"]="offline",["prompt"]="consent select_account" };
                    Application.OpenURL("https://accounts.google.com/o/oauth2/v2/auth?"+string.Join("&",args.Select(p=>Uri.EscapeDataString(p.Key)+"="+Uri.EscapeDataString(p.Value))));
                    string code=null;
                    using(token.Register(()=>listener.Stop())) {
                        while(code==null) {
                            token.ThrowIfCancellationRequested();
                            using(var client=await listener.AcceptTcpClientAsync()) using(token.Register(()=>client.Close())) using(var stream=client.GetStream()) {
                                var buffer=new byte[8192]; int count=0;
                                while(count<buffer.Length) { int n=await stream.ReadAsync(buffer,count,buffer.Length-count,token); if(n==0) break; count+=n; if(Encoding.ASCII.GetString(buffer,0,count).Contains("\r\n\r\n")) break; }
                                string first=Encoding.ASCII.GetString(buffer,0,count).Split('\n')[0];
                                string target=first.Split(' ').Length>1?first.Split(' ')[1]:"";
                                bool callback=first.StartsWith("GET /?",StringComparison.Ordinal);
                                string body=callback?"Authentication response received. Return to Unity.":"Not found";
                                byte[] response=Encoding.ASCII.GetBytes("HTTP/1.1 "+(callback?"200 OK":"404 Not Found")+"\r\nContent-Type: text/plain\r\nCache-Control: no-store\r\nConnection: close\r\nContent-Length: "+body.Length+"\r\n\r\n"+body);
                                await stream.WriteAsync(response,0,response.Length,token);
                                if(callback) code=ReadCode(target.Substring(2),state);
                            }
                        }
                    }
                    await Token(new Dictionary<string,string> { ["code"]=code,["code_verifier"]=verifier,["redirect_uri"]=redirect,["grant_type"]="authorization_code" },token);
                    using(var http=CreateHttp()) using(var request=new HttpRequestMessage(HttpMethod.Get,"https://openidconnect.googleapis.com/v1/userinfo")) {
                        request.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",Session.accessToken);
                        using(var response=await http.SendAsync(request,token)) {
                            if(!response.IsSuccessStatusCode) throw new InvalidOperationException("연결 계정 정보를 확인하지 못했습니다.");
                            Session.email=(string)JObject.Parse(await response.Content.ReadAsStringAsync())["email"]??"Google 계정";
                        }
                    }
                    token.ThrowIfCancellationRequested(); EventOperatorVault.Save(Session);
                } catch { ClearTokens(); EventOperatorVault.Save(Session); token.ThrowIfCancellationRequested(); throw; } finally { listener.Stop(); }
            }
        }
        async Task Token(Dictionary<string,string> form,CancellationToken token) {
            form["client_id"]=Session.clientId;
            if(!string.IsNullOrEmpty(Session.clientSecret)) form["client_secret"]=Session.clientSecret;
            using(var http=CreateHttp()) using(var content=new FormUrlEncodedContent(form)) using(var response=await http.PostAsync("https://oauth2.googleapis.com/token",content,token)) {
                if(!response.IsSuccessStatusCode) { if((int)response.StatusCode==400 || (int)response.StatusCode==401) { ClearTokens(); EventOperatorVault.Save(Session); } throw new InvalidOperationException("토큰 갱신/인증 실패. 만료·동의 취소 여부를 확인하고 다시 로그인하세요."); }
                var json=JObject.Parse(await response.Content.ReadAsStringAsync());
                Session.accessToken=(string)json["access_token"]??throw new InvalidOperationException("토큰 없음");
                Session.refreshToken=(string)json["refresh_token"]??Session.refreshToken;
                Session.expiresUtc=DateTimeOffset.UtcNow.ToUnixTimeSeconds()+((long?)json["expires_in"]??3600);
            }
        }
        public async Task<string> Access(CancellationToken token,bool force=false) {
            if(!force && !string.IsNullOrEmpty(Session.accessToken) && Session.expiresUtc>DateTimeOffset.UtcNow.ToUnixTimeSeconds()+60) return Session.accessToken;
            if(string.IsNullOrEmpty(Session.refreshToken)) throw new InvalidOperationException("운영자 로그인이 필요합니다.");
            await Token(new Dictionary<string,string>{["refresh_token"]=Session.refreshToken,["grant_type"]="refresh_token"},token); EventOperatorVault.Save(Session); return Session.accessToken;
        }
        void ClearTokens() { Session.accessToken=Session.refreshToken=Session.email=""; Session.expiresUtc=0; }
        public void Logout() { ClearTokens(); EventOperatorVault.Save(Session); }
    }
}



