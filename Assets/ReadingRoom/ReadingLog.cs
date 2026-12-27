using UnityEngine;
using System;
using System.Collections.Generic;
using System.IO;

// Stable book and evidence keys for the later case files. Only the reading progress is changed here.
[Serializable] public sealed class ReadingLog {
 public int stage=1;
 public List<string> readBooks=new List<string>();
 public List<string> viewedArt=new List<string>();
 public void See(string id){
  if(viewedArt.Contains(id))return;
  viewedArt.Add(id);Save();
 }
 public List<string> evidence=new List<string>();
 public bool Read(string id)=>readBooks.Contains(id);
 public bool Has(string key)=>evidence.Contains(key);
 public bool CanCiteDeliberation(int hearing)=>hearing==3 && Has("deliberation_code");
 public static bool Test=>Array.IndexOf(Environment.GetCommandLineArgs(),"-books-qa")>=0 || Array.IndexOf(Environment.GetCommandLineArgs(),"-furniture-qa")>=0;
 static string testDir;
 // Reused Mac players may still report the previous Unity product name.
 // Keep the story and reading notes together without writing to the old edition.
 internal static string SaveDirectory {
  get{
   string root=Application.persistentDataPath;
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
   if(Path.GetFileName(root)=="Gallery Books")
    return Path.Combine(Path.GetDirectoryName(root),"The Fourteenth Seat");
#endif
   return root;
  }
 }
 internal static string PreviousFile(string filename,string edition="Gallery Books")=>
  Path.Combine(Path.GetDirectoryName(SaveDirectory),edition,filename);
 static string FileName=>Path.Combine(testDir??SaveDirectory,"gallery-reading-v1.json");
 internal static void TestStore(string location){
  if(!Test)throw new InvalidOperationException();
  testDir=location;live=null;
 }
 static ReadingLog live;
 public static ReadingLog State {
  get{
   if(live==null){
    string path=FileName;
    if(!Test && !File.Exists(path)){
     // Offer the original reading progress when launching this edition for the first time.
     var legacy=PreviousFile("gallery-reading-v1.json");
     if(!File.Exists(legacy))legacy=PreviousFile("gallery-reading-v1.json","慧骃国 - 画廊藏书");
     if(File.Exists(legacy))path=legacy;
    }
    if((!Test||testDir!=null) && File.Exists(path)){
     try{live=JsonUtility.FromJson<ReadingLog>(File.ReadAllText(path));if(live!=null&&path!=FileName)live.Save();}
     catch(Exception ex){Debug.LogWarning("Reading notes: "+ex.Message);}
    }
    if(live==null)live=new ReadingLog();
   }
   return live;
  }
 }
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
 static void Reset(){live=null;}
 public bool Collect(string id){
  if(string.IsNullOrEmpty(id)||Has(id))return false;
  evidence.Add(id);Save();return true;
 }
 public void Complete(VolumeInfo doc){
  bool first=!Read(doc.id);
  if(first)readBooks.Add(doc.id);
  if(!Collect(doc.evidence)&&first)Save();
 }
 void Save(){
  if(Test && testDir==null)return;
  try{
   Directory.CreateDirectory(Path.GetDirectoryName(FileName));
   File.WriteAllText(FileName+".new",JsonUtility.ToJson(this,true));
   if(File.Exists(FileName))File.Replace(FileName+".new",FileName,null);else File.Move(FileName+".new",FileName);
  }catch(Exception ex){Debug.LogWarning("Reading notes: "+ex.Message);}
 }
}
