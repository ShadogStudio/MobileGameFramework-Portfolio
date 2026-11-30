using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Newtonsoft.Json;
namespace MobileGameFramework.Editor {
    // Editor-only Windows DPAPI CurrentUser protection; no portable/plaintext fallback.
    public static class EventOperatorVault {
        [StructLayout(LayoutKind.Sequential)] struct Blob { public int size; public IntPtr data; }
        [DllImport("crypt32.dll", SetLastError=true, CharSet=CharSet.Unicode)] static extern bool CryptProtectData(ref Blob input,string description,IntPtr entropy,IntPtr reserved,IntPtr prompt,int flags,out Blob output);
        [DllImport("crypt32.dll", SetLastError=true)] static extern bool CryptUnprotectData(ref Blob input,IntPtr description,IntPtr entropy,IntPtr reserved,IntPtr prompt,int flags,out Blob output);
        [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr memory);
        public static string DirectoryPath=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LocalReferenceEventOperator");
        static string FilePath=>Path.Combine(DirectoryPath,"operator.dpapi");
        public static bool Supported=>UnityEngine.Application.platform==UnityEngine.RuntimePlatform.WindowsEditor;
        static byte[] Protect(byte[] bytes,bool encrypt) {
            if(!Supported) throw new PlatformNotSupportedException("운영자 인증 저장은 현재 Windows DPAPI를 지원합니다. 다른 OS에서는 인증을 저장하지 않습니다.");
            var input=new Blob { size=bytes.Length,data=Marshal.AllocHGlobal(bytes.Length) }; Blob output=default;
            try {
                Marshal.Copy(bytes,0,input.data,bytes.Length);
                bool ok=encrypt ? CryptProtectData(ref input,"Event operator",IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,1,out output) : CryptUnprotectData(ref input,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,1,out output);
                if(!ok) throw new IOException("OS 자격 증명 저장소 처리 실패");
                var result=new byte[output.size]; Marshal.Copy(output.data,result,0,result.Length); return result;
            } finally { Marshal.FreeHGlobal(input.data); if(output.data!=IntPtr.Zero) LocalFree(output.data); Array.Clear(bytes,0,bytes.Length); }
        }
        public static OperatorSession Load() {
            if(!File.Exists(FilePath)) return new OperatorSession();
            return JsonConvert.DeserializeObject<OperatorSession>(Encoding.UTF8.GetString(Protect(File.ReadAllBytes(FilePath),false)))??new OperatorSession();
        }
        public static void Save(OperatorSession value) {
            Directory.CreateDirectory(DirectoryPath);
            File.WriteAllBytes(FilePath+".tmp",Protect(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(value)),true));
            if(File.Exists(FilePath)) File.Replace(FilePath+".tmp",FilePath,null); else File.Move(FilePath+".tmp",FilePath);
        }
    }
    public sealed class OperatorSession {
        public string clientId="",clientSecret="",projectId="",email="",accessToken="",refreshToken="";
        public long expiresUtc;
    }
}
