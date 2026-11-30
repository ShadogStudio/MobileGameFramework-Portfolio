using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;
namespace MobileGameFramework.Services {
 public sealed class DeletionSecureStore : IDeletionStore {
  readonly string windowsPath;
  public DeletionSecureStore(string isolatedWindowsPath=null){windowsPath=isolatedWindowsPath??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LocalReference",Application.identifier,"account-deletion.dpapi");}
  public DeletionJournal Load(){string text=Read();if(text==null)return null;if(text.Length>65536)throw new IOException("삭제 저장소 크기 오류");return JsonConvert.DeserializeObject<DeletionJournal>(text)??throw new IOException("삭제 저장소 손상");}
  public void Save(DeletionJournal value)=>Write(JsonConvert.SerializeObject(value));
  string Read(){
#if UNITY_ANDROID && !UNITY_EDITOR
   using(var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var context=unity.GetStatic<AndroidJavaObject>("currentActivity"))using(var bridge=new AndroidJavaClass("com.localreference.security.DeletionVault"))return bridge.CallStatic<string>("load",context);
#elif UNITY_IOS && !UNITY_EDITOR
   IntPtr value=LRDeletionLoad();if(value==IntPtr.Zero)throw new IOException("Keychain 읽기 실패");try{string text=Marshal.PtrToStringAnsi(value);return text==""?null:text;}finally{LRDeletionFree(value);}
#else
   RequireWindows();return File.Exists(windowsPath)?Encoding.UTF8.GetString(Protect(File.ReadAllBytes(windowsPath),false)):null;
#endif
  }
  void Write(string text){
#if UNITY_ANDROID && !UNITY_EDITOR
   using(var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var context=unity.GetStatic<AndroidJavaObject>("currentActivity"))using(var bridge=new AndroidJavaClass("com.localreference.security.DeletionVault"))bridge.CallStatic("save",context,text);
#elif UNITY_IOS && !UNITY_EDITOR
   if(LRDeletionSave(text)!=0)throw new IOException("Keychain 저장 실패");
#else
   RequireWindows();Directory.CreateDirectory(Path.GetDirectoryName(windowsPath));File.WriteAllBytes(windowsPath+".tmp",Protect(Encoding.UTF8.GetBytes(text),true));
   if(File.Exists(windowsPath))File.Replace(windowsPath+".tmp",windowsPath,null);else File.Move(windowsPath+".tmp",windowsPath);
#endif
  }
  static void RequireWindows(){if(Application.platform!=RuntimePlatform.WindowsEditor&&Application.platform!=RuntimePlatform.WindowsPlayer)throw new PlatformNotSupportedException("계정 삭제 보안 저장소 미지원 플랫폼");}
  [StructLayout(LayoutKind.Sequential)] struct Blob{public int size;public IntPtr data;}
  [DllImport("crypt32.dll",SetLastError=true,CharSet=CharSet.Unicode)]static extern bool CryptProtectData(ref Blob input,string description,IntPtr entropy,IntPtr reserved,IntPtr prompt,int flags,out Blob output);
  [DllImport("crypt32.dll",SetLastError=true)]static extern bool CryptUnprotectData(ref Blob input,IntPtr description,IntPtr entropy,IntPtr reserved,IntPtr prompt,int flags,out Blob output);
  [DllImport("kernel32.dll")]static extern IntPtr LocalFree(IntPtr memory);
  static byte[] Protect(byte[] bytes,bool encrypt){
   var input=new Blob{size=bytes.Length,data=Marshal.AllocHGlobal(bytes.Length)};Blob output=default;
   try{Marshal.Copy(bytes,0,input.data,bytes.Length);bool ok=encrypt?CryptProtectData(ref input,"Account deletion",IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,1,out output):CryptUnprotectData(ref input,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,1,out output);
    if(!ok)throw new IOException("OS 보안 저장소 처리 실패");var result=new byte[output.size];Marshal.Copy(output.data,result,0,result.Length);return result;
   }finally{Marshal.FreeHGlobal(input.data);if(output.data!=IntPtr.Zero)LocalFree(output.data);Array.Clear(bytes,0,bytes.Length);}
  }
#if UNITY_IOS && !UNITY_EDITOR
  [DllImport("__Internal")]static extern IntPtr LRDeletionLoad();
  [DllImport("__Internal")]static extern int LRDeletionSave(string value);
  [DllImport("__Internal")]static extern void LRDeletionFree(IntPtr value);
#endif
 }
}
