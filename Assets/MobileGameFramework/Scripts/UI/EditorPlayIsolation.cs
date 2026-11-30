namespace MobileGameFramework.UI {
 // Explicit Editor-only opt-in. A player build always uses normal save/service paths.
 public static class EditorPlayIsolation {
  public const string Key="LocalReference.Match3.IsolatedPlay";
  public static string ProgressPath {
   get {
#if UNITY_EDITOR
    string value=UnityEditor.SessionState.GetString(Key,"");
    if(string.IsNullOrEmpty(value))return null;
    string root=System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath,"../Temp/Match3Play"))+System.IO.Path.DirectorySeparatorChar;
    string path=System.IO.Path.GetFullPath(value);
    if(!path.StartsWith(root,System.StringComparison.OrdinalIgnoreCase))throw new System.InvalidOperationException("Invalid isolated Play Mode path");
    return path;
#else
    return null;
#endif
   }
  }
  public static bool Enabled=>ProgressPath!=null;
 }
}
