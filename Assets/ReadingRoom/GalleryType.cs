using UnityEngine;

// The old-style printed headings need enough space for their rough edges.
// Smaller labels, controls and arrow keys use the two weights of Alegreya.
internal static class GalleryType {
 static Font han,text,heading,folio;
 static Font Load(ref Font f,string file){
  if(!f)f=Resources.Load<Font>("Press/"+file);
  if(!f)throw new System.IO.FileNotFoundException("Missing interface font: "+file);
  return f;
 }
 public static Font Chinese=>Load(ref han,"HuiwenMinchoGBK");
 public static Font Roman=>Load(ref text,"GalleryText");
 public static Font Display=>Load(ref heading,"GalleryTitle");
 public static Font Folio=>Load(ref folio,"Fell");
 // Titles and prose can contain local record IDs. Isolated key names and page
 // numbers use the same roman faces in both localizations.
 public static bool HasHan(string s){
  foreach(char ch in s)if(ch>='\u3000')return true;
  return false;
 }
 public static Font For(bool chinese,bool strong)=>chinese?Chinese:(strong?Display:Roman);
}
