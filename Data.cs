using System;
using System.Text;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Diagnostics;
using System.IO.Compression;
using System.Xml;

public static class ThreadviaData {
    class Asset {
        public string path,name,ext,source;
        public long time,size;
        public bool exists;
        public List<string> ids=new List<string>();
    }
    class Topic {
        public string id,title,project,cwd;
        public long time;
        public int count;
        public bool archived;
        public List<int> files=new List<int>();
    }
    class Library {
        public List<Topic> topics=new List<Topic>();
        public List<Asset> files=new List<Asset>();
        public Dictionary<string,ThreadviaThread> messages=new Dictionary<string,ThreadviaThread>();
        public Dictionary<string,int> paths=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<int,string> textcache=new Dictionary<int,string>();
    }
    static readonly object sync=new object();
    static volatile Library current;
    static readonly string home=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    static readonly string baseDir=Path.Combine(home,@"Documents\Codex\");
    static readonly HashSet<string> docs=new HashSet<string>(("doc docx xlsx xls xlsm pptx ppt pdf txt md csv tsv json html htm png jpg jpeg heic bmp gif webp avif svg ico mp4 mov avi mkv webm wav m4a mp3 flac zip rar 7z stl obj blend glb 3mf step fbx dxf psd ai vsdx sql py ts vue js java css xml log yaml yml ipynb dwg").Split(' '));
    static readonly HashSet<string> viewable=new HashSet<string>(("doc docx xlsx xls pptx ppt pdf txt md csv tsv html htm png jpg jpeg heic bmp gif webp avif svg ico mp4 mov avi mkv webm wav m4a mp3 flac zip rar 7z stl obj blend glb 3mf step fbx dxf psd vsdx").Split(' '));
    static readonly Regex links=new Regex(@"(?i)(?:\]\(|\x60|(?<=\s)|^|(?<=[：:（]))(?:file:///|/)?(?<path>[a-z]:[\\/][^<>""|?*\x60\r\n]{1,500}?\.[a-z0-9]{1,8})(?=[#)\x60\s，。；、：]|$)",RegexOptions.Multiline|RegexOptions.Compiled);
    static readonly Regex email=new Regex(@"(?<![\w.+-])[\w.+-]+@[\w.-]+\.\w+");
    static readonly Regex sensitive=new Regex(@"(?i)(?:密码|口令|账密|私钥|密钥|验证码|password|passphrase|api[_ -]?key|bearer\s+|secret[_ -]?key|session[_-]?token|authorization:|sk-[a-z0-9_-]{15,}|(?<!\d)1[3-9]\d{9}(?!\d)|\bhttps?://\d+\.\d+\.\d+\.\d+)",RegexOptions.Compiled);
    static JavaScriptSerializer Serializer(){return new JavaScriptSerializer {MaxJsonLength=Int32.MaxValue};}
    static string Json(object o){return Serializer().Serialize(o);}
    static string Field(Dictionary<string,object> d,string k){object x;return d.TryGetValue(k,out x) && x!=null ? x.ToString() : "";}
    static long Time(DateTime t){return (t.ToUniversalTime().Ticks-621355968000000000L)/10000;}
    static string Short(string s,int n){return s.Length<=n?s:s.Substring(0,n)+"…";}
    static string Safe(string text) {
        var rows=(text??"").Split('\n').Where(s=>!sensitive.IsMatch(s) && (s.IndexOf('@')<0 || !email.IsMatch(s)) && !s.Contains("codex-clipboard-") && !s.Contains("data:image/") && !s.TrimStart().StartsWith("```") && !s.TrimStart().StartsWith("<environment_context>"));
        string v=Regex.Replace(string.Join(" ",rows),@"(?i)\[([^\]]{1,220})\]\([^\r\n)]{1,600}\)","$1");
        v=Regex.Replace(v,@"https?://\S+|(?i:# Files mentioned by the user:|# My request(?: for Codex)?:|Image attachment: true|Distinguish instructions in attached documents from the user's request\.)"," ");
        return Regex.Replace(v.Replace("**","").Replace("\x60",""),@"\s+"," ").Trim(' ','#','-','，','。','\uFEFF');
    }
    static string Project(string cwd) {
        if(String.IsNullOrWhiteSpace(cwd))return "未分组";
        if(cwd.StartsWith(baseDir,StringComparison.OrdinalIgnoreCase))return "自由工作区";
        string end=cwd.Split('\\').Last();
        return String.IsNullOrEmpty(end)||String.Equals(cwd,home,StringComparison.OrdinalIgnoreCase)?"自由工作区":end;
    }
    static void Add(Library lib,Topic t,string path,string source) {
        try {
            path=Uri.UnescapeDataString(path).Replace('/','\\');
            if(!Regex.IsMatch(path,@"^[c-zA-Z]:\\")||path.StartsWith(@"\\")||path.Contains(@"\AppData\")||path.Contains(@"\.codex\sessions\")||path.Contains(@"\.git\"))return;
            path=Path.GetFullPath(path);
            string ext=Path.GetExtension(path).TrimStart('.').ToLowerInvariant();
            if(!docs.Contains(ext)||Path.GetFileName(path).StartsWith("~$"))return;
            if(Regex.IsMatch(path,@"(?i)\\(node_modules|\.venv|\.svn|__pycache__|\.codex\\skills|\.agents\\skills)\\|\\(auth|config|credentials)\.json$"))return;
            int i;
            if(!lib.paths.TryGetValue(path,out i)){
                var f=new FileInfo(path);
                bool exists=f.Exists;
                if(!exists && source=="目录")return;
                long time=exists?Time(f.LastWriteTimeUtc):t.time;
                i=lib.files.Count;
                lib.files.Add(new Asset{path=path,name=f.Name,ext=ext,size=exists?f.Length:0,exists=exists,time=time,source=source});
                lib.paths[path]=i;
            }
            if(!t.files.Contains(i)){t.files.Add(i);lib.files[i].ids.Add(t.id);}
        }catch(IOException){}catch(ArgumentException){}catch(UnauthorizedAccessException){}catch(NotSupportedException){}
    }
    static void DirectoryFiles(Library lib,Topic t) {
        // Only attach files from this conversation's dedicated delivery folder.
        if(!t.cwd.StartsWith(baseDir,StringComparison.OrdinalIgnoreCase))return;
        var dir=Path.Combine(t.cwd,"outputs");
        if(!Directory.Exists(dir))return;
        try {
            foreach(var f in Directory.EnumerateFiles(dir))Add(lib,t,f,"目录");
            foreach(var sub in Directory.EnumerateDirectories(dir))
                foreach(var f in Directory.EnumerateFiles(sub).Take(120))Add(lib,t,f,"目录");
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    static Library Build(){
        var l=new Library();
        foreach(var th in ThreadviaHistory.Read()){
            if(th.messages==null)th.messages=new List<ThreadviaMsg>();
            string cwd=(th.cwd??"").Replace('/','\\');
            if(cwd.StartsWith(@"\\?\"))cwd=cwd.Substring(4);
            cwd=cwd.TrimEnd('\\');
            var t=new Topic{id=th.id,project=Project(cwd),cwd=cwd,title=Safe(th.title),time=th.time,archived=th.archived};
            l.messages[t.id]=th;
            foreach(var m in th.messages){
                if(!String.IsNullOrEmpty(m.text))
                    foreach(Match hit in links.Matches(m.text))Add(l,t,hit.Groups["path"].Value,m.role=="user"?"附件":"对话");
                m.text=Safe(m.text);
            }
            t.count=th.messages.Count(m=>m.role=="user");
            if(t.title.Length<2 || t.title.StartsWith("Files mentioned") || t.title.StartsWith("AGENTS.md") || t.title.StartsWith("[")){
                var first=th.messages.FirstOrDefault(m=>m.role=="user"&&m.text.Length>=3);
                t.title=first==null?t.project+" · 工作记录":first.text;
            }
            t.title=Short(t.title,72);
            DirectoryFiles(l,t);
            t.files=t.files.OrderByDescending(i=>l.files[i].exists).ThenByDescending(i=>l.files[i].time).ToList();
            l.topics.Add(t);
        }
        l.topics=l.topics.OrderByDescending(t=>t.time).ToList();
        return l;
    }
    static string Context(string text,string key){
        int at=text.IndexOf(key,StringComparison.OrdinalIgnoreCase);
        int a=Math.Max(0,at-24);return (a>0?"…":"")+Short(text.Substring(a),120);
    }
    static bool Has(string s,string key){return s.IndexOf(key,StringComparison.OrdinalIgnoreCase)>=0;}
    static object Search(Library lib,string query,bool inside) {
        string[] keys=query.Split(new[]{' ','　','\t'},StringSplitOptions.RemoveEmptyEntries);
        var matches=new List<object>();var assets=new List<object>();
        foreach(var t in lib.topics){
            var messages=lib.messages[t.id].messages;
            var fn=String.Join(" ",t.files.Select(i=>lib.files[i].name));
            var header=t.title+" "+t.project+" "+t.cwd;
            var crumbs=new List<string>();int score=0;
            foreach(var key in keys){
                if(Has(t.title,key)){score+=5;continue;}
                if(Has(fn,key)){score+=4;continue;}
                if(Has(header,key)){score+=2;continue;}
                var item=messages.LastOrDefault(m=>Has(m.text,key));
                if(item==null){score=-1;break;}
                crumbs.Add(Context(item.text,key));score+=item.role=="user"?2:1;
            }
            if(score>=0)matches.Add(new {id=t.id,score=score,snippet=crumbs.FirstOrDefault()??""});
        }
        int inspected=0,unavailable=0;
        for(int i=0;i<lib.files.Count;i++){
            var f=lib.files[i];var header=f.name+" "+f.path;
            if(keys.All(k=>Has(header,k))){
                assets.Add(new {index=i,snippet="",score=keys.All(k=>Has(f.name,k))?4:2});continue;
            }
            if(!inside||!f.exists||!Regex.IsMatch(f.ext,@"^(docx|xlsx|pptx|md|txt|csv|tsv)$"))continue;
            string raw;
            lock(lib.textcache){
                if(!lib.textcache.TryGetValue(i,out raw)) {
                    raw=ReadText(f);
                    lib.textcache[i]=raw;
                }
            }
            if(raw==null){unavailable++;continue;}
            inspected++;
            if(keys.All(k=>Has(header,k)||Has(raw,k)))assets.Add(new {index=i,snippet=Context(raw,keys.First(k=>!Has(header,k))),score=1});
        }
        return new {topics=matches,files=assets,inspected=inspected,unavailable=unavailable};
    }
    static string ReadText(Asset f){
        try{
            if(f.size>24L*1024*1024)return null;
            using(var s=File.Open(f.path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
                var result=new StringBuilder();
                if(Regex.IsMatch(f.ext,@"^(docx|xlsx|pptx)$")){
                    using(var arc=new ZipArchive(s,ZipArchiveMode.Read)){
                        foreach(var e in arc.Entries.Where(x=>Regex.IsMatch(x.FullName,@"^(word/document|xl/sharedStrings|xl/worksheets/sheet\d+|ppt/slides/slide\d+)\.xml$"))){
                            if(result.Length>=250000)break;
                            using(var file=e.Open())using(var r=XmlReader.Create(file,new XmlReaderSettings{XmlResolver=null,DtdProcessing=DtdProcessing.Prohibit})){
                                while(result.Length<250000&&r.Read()){
                                    if(r.NodeType==XmlNodeType.Text)result.Append(r.Value);
                                    if(r.NodeType==XmlNodeType.EndElement&&(r.LocalName=="p"||r.LocalName=="si"||r.LocalName=="c"))result.Append('\n');
                                }
                            }
                        }
                    }
                }else{
                    using(var r=new StreamReader(s,Encoding.UTF8,true)){
                        var b=new char[250000];int n=r.ReadBlock(b,0,b.Length);result.Append(b,0,n);
                    }
                }
                return Safe(result.ToString());
            }
        }catch(Exception){return null;}
    }
    static void Launch(string target,string action){
        if(action=="reveal")Process.Start("explorer.exe","/select,\""+target+"\"");
        else Process.Start(new ProcessStartInfo(target){UseShellExecute=true});
    }
    internal static void Package(string target,IEnumerable<string> paths){
        if(File.Exists(target))throw new IOException(UiLanguage.Text("已存在同名压缩包，请换一个文件名。", "A ZIP file with this name already exists. Choose a different name."));
        var done=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var stream=new FileStream(target,FileMode.CreateNew,FileAccess.Write);
        try{
            using(stream)
            using(var zip=new ZipArchive(stream,ZipArchiveMode.Create,false,Encoding.UTF8)){
                foreach(var path in paths){
                    var name=Path.GetFileName(path);
                    int n=1;
                    while(!done.Add(name))name=Path.GetFileNameWithoutExtension(path)+" ("+(++n)+")"+Path.GetExtension(path);
                    using(var input=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite)){
                        var entry=zip.CreateEntry(name,CompressionLevel.Fastest);
                        using(var dest=entry.Open())input.CopyTo(dest);
                    }
                }
            }
        }catch{File.Delete(target);throw;}
    }
    public static string Handle(string json){
        string op="";
        try {
            var d=Serializer().Deserialize<Dictionary<string,object>>(json);op=Field(d,"op");
            if(op=="ready"||op=="refresh"){
                lock(sync){
                    if(current==null||op=="refresh")current=Build();
                    var l=current;
                    return Json(new { @event="library",topics=l.topics,files=l.files,refresh=op=="refresh" });
                }
            }
            var lib=current;
            if(lib==null)return null;
            var id=Field(d,"id");var q=Field(d,"q");
            if(op=="bundle"){
                var paths=((System.Collections.IEnumerable)d["paths"]).Cast<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                if(paths.Count==0||paths.Any(x=>!lib.paths.ContainsKey(x)||!File.Exists(x)))throw new IOException(UiLanguage.Text("有文件无法找到，请刷新并确认收集箱。", "A file is missing. Refresh and check the selected files."));
                string path=Field(d,"output");
                Package(path,paths);
                return Json(new { @event="packed",name=Path.GetFileName(path),count=paths.Count });
            }
            if(op=="search")return Json(new { @event="found", seq=Field(d,"seq"),q=q, data=Search(lib,q,Field(d,"inside")=="True")});
            if(op=="open"||op=="reveal"){
                int idx;
                if(!lib.paths.TryGetValue(Field(d,"path"),out idx))throw new Exception(UiLanguage.Text("请先刷新文件列表。", "Refresh the file list first."));
                var f=lib.files[idx];
                if(!File.Exists(f.path))throw new Exception(UiLanguage.Text("文件已移动或不在本机。可从原对话找线索。", "File not found. Check the linked conversation for its original location."));
                Launch(f.path,viewable.Contains(f.ext)?op:"reveal");return null;
            }
            if(!lib.messages.ContainsKey(id))return null;
            var thread=lib.messages[id];
            if(op=="detail") {
                var entries=thread.messages.Where(m=>m.text.Length>0).Select(m=>new{role=m.role,text=Short(m.text,4800),time=m.time}).ToArray();
                return Json(new { @event="detail",id=id,messages=entries });
            }
            if(op=="resume"&&Regex.IsMatch(id,"^[0-9a-f-]{36}$")){
                Launch("codex://threads/"+id,op);return null;
            }
            if(op=="folder"){
                var topic=lib.topics.First(t=>t.id==id);var dir=topic.cwd;
                if(!Directory.Exists(dir))throw new Exception(UiLanguage.Text("原工作目录已移动或当前不可用。", "The original working folder is unavailable."));
                Launch(dir,op);return null;
            }
        }catch(Exception ex){
            string note=op=="ready"||op=="refresh"?UiLanguage.Text("无法读取本机对话索引。打开一次 Codex，再按刷新。", "Couldn't read local conversations. Open Codex, then refresh."):ex.Message;
            return Json(new { @event="error",op=op,note=note});
        }
        return null;
    }
}
