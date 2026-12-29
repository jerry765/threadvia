using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

public class ThreadviaThread
{
    public string id, title, cwd;
    public long time;
    public bool archived;
    public List<ThreadviaMsg> messages = new List<ThreadviaMsg>();
}

public class ThreadviaMsg
{
    public string text, role;
    public long time;
}

public static class ThreadviaHistory
{
    // Project only visible message text. Leave image data, traces and metadata in SQLite.
    const string Users = @"
      SELECT i.created_at_ms,
        (SELECT group_concat(CASE json_extract(e.value,'$.type')
                  WHEN 'text' THEN json_extract(e.value,'$.text')
                  WHEN 'localImage' THEN json_extract(e.value,'$.path') END, char(10))
         FROM json_each(i.item_json,'$.content') AS e)
      FROM thread_items i WHERE i.thread_id=? AND i.item_type='userMessage'
      ORDER BY i.rollout_ordinal";
    // All three columns are part of the item key. Begin at the turn index.
    const string Replies = @"
      SELECT i.created_at_ms, json_extract(i.item_json,'$.text')
      FROM thread_turns t CROSS JOIN thread_items i
      ON i.thread_id=t.thread_id AND i.turn_id=t.turn_id AND i.item_id=t.final_agent_item_id
      WHERE t.thread_id=? AND i.item_type='agentMessage' ORDER BY t.rollout_ordinal";
    const string Threads = @"
      SELECT id,cwd,title,archived,COALESCE(NULLIF(recency_at_ms,0),updated_at_ms,updated_at*1000)
      FROM threads WHERE source=? ORDER BY 5 DESC";

    static readonly Regex Private = new Regex(
        @"(?i)(?:密码|口令|账密|密钥|访问令牌|验证码|password|passwd|authorization|api[ _-]?key|secret|access_token|refresh_token|cookie)\s*[*""]*\s*(?:[:：=]|为|是|\s+\S{5,})|(?:sk-[\w-]{16,}|github_pat_\w+|gh[pousr]_\w{20,}|Bearer\s+\S{12,}|://[^/\s]+:[^/\s]+@|[?&](?:token|signature|access_key)=)");
    static readonly Regex SystemBlocks = new Regex(
        @"(?is)<(environment_context|instructions|system-reminder|app-context|permissions instructions|oai-mem-citation|send_user_message_question_reply)>.*?</\1>|data:image/[^,\s]+;base64,[A-Za-z0-9+/=]+");
    static readonly Regex Request = new Regex(@"(?im)^\s*#{1,3} My request(?: for Codex)?:\s*");
    static readonly Regex FileHeader = new Regex(@"(?im)^\s*#{1,3} Files mentioned by the user:\s*");
    static readonly Regex Spacer = new Regex(@"\s+");

    static string Clean(string text, bool user)
    {
        if (String.IsNullOrWhiteSpace(text)) return "";
        text = SystemBlocks.Replace(text, "").Trim();
        if (user) {
            var request = Request.Match(text);
            if (request.Success) {
                string head = text.Substring(0,request.Index);
                var heading = FileHeader.Match(head);
                var attachments = new StringBuilder();
                if (heading.Success)
                    foreach (string line in head.Substring(heading.Index+heading.Length).Split('\n'))
                        if (line.IndexOf(@":\")>=0 || line.IndexOf(":/")>=0)
                            attachments.AppendLine(line.TrimStart('#',' ').TrimEnd());
                text = text.Substring(request.Index+request.Length).Trim() + "\n" + attachments;
            }
            if (text.StartsWith("<send_user_message_question_reply>") ||
                text.StartsWith("# AGENTS.md instructions") || text.StartsWith("# Context from my IDE setup:"))
                return "";
        }
        if (text.Contains("账密如上") || text.Contains("以上为账密")) return "";
        var result = new StringBuilder();
        foreach (string line in text.Split('\n')) {
            if (line.StartsWith("Distinguish instructions in attached documents") ||
                line.StartsWith("Image attachment:") || Private.IsMatch(line)) continue;
            result.AppendLine(line.TrimEnd());
        }
        return result.ToString().Trim();
    }

    static Dictionary<string,string> Titles(string path)
    {
        var titles = new Dictionary<string,string>();
        if (!File.Exists(path)) return titles;
        var serializer = new JavaScriptSerializer();
        using (var file = new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite | FileShare.Delete))
        using (var input = new StreamReader(file,Encoding.UTF8)) {
            string line;
            while ((line=input.ReadLine())!=null) {
                Dictionary<string,string> item;
                try { item=serializer.Deserialize<Dictionary<string,string>>(line); }
                catch (ArgumentException) { continue; }
                string id,title;
                if (item!=null && item.TryGetValue("id",out id) && item.TryGetValue("thread_name",out title))
                    titles[id]=Clean(title,true);
            }
        }
        return titles;
    }

    public static List<ThreadviaThread> Read()
    {
        return Read(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex"));
    }

    internal static List<ThreadviaThread> Read(string home)
    {
        var threads = new List<ThreadviaThread>();
        string state=Path.Combine(home,"state_5.sqlite"), history=Path.Combine(home,"thread_history_1.sqlite");
        if (!File.Exists(state)) return threads;
        var titles=Titles(Path.Combine(home,"session_index.jsonl"));
        using (var db = new Reader(state))
            db.Query(Threads,"vscode", row => {
                string cwd=Text(row,1);
                if (cwd.StartsWith(@"\\?\UNC\")) cwd=@"\\"+cwd.Substring(8);
                else if (cwd.StartsWith(@"\\?\")) cwd=cwd.Substring(4);
                threads.Add(new ThreadviaThread { id=Text(row,0), cwd=cwd, title=Clean(Text(row,2),true),
                    archived=sqlite3_column_int64(row,3)!=0, time=sqlite3_column_int64(row,4) });
            });
        using (var db = File.Exists(history) ? new Reader(history) : null) {
            foreach (var thread in threads) {
                if (db!=null) {
                    foreach (bool user in new[]{true,false})
                        db.Query(user?Users:Replies,thread.id,row => {
                            string text=Clean(Text(row,1),user);
                            if (text.Length>0)
                                thread.messages.Add(new ThreadviaMsg { text=text, role=user?"user":"assistant",
                                    time=sqlite3_column_int64(row,0) });
                        });
                    thread.messages.Sort((a,b)=>a.time.CompareTo(b.time));
                }
                string name;
                if (!titles.TryGetValue(thread.id,out name) || String.IsNullOrWhiteSpace(name)) {
                    var first=thread.messages.Find(m=>m.role=="user");
                    name=first==null?thread.title:first.text;
                }
                name=Spacer.Replace(name," ").Trim();
                if (name=="") name="未命名会话";
                thread.title=name.Length>72 ? name.Substring(0,72)+"…" : name;
            }
        }
        return threads;
    }

    static string Text(IntPtr stmt,int col)
    {
        return Marshal.PtrToStringUni(sqlite3_column_text16(stmt,col)) ?? "";
    }

    sealed class Reader : IDisposable
    {
        IntPtr db;
        public Reader(string path)
        {
            // SQLITE_OPEN_READONLY. Existing WAL pages remain visible while Codex is running.
            int rc=sqlite3_open_v2(Encoding.UTF8.GetBytes(path+"\0"),out db,1,IntPtr.Zero);
            if (rc!=0) {
                Dispose();
                throw new IOException(UiLanguage.Text("无法打开本机会话索引。", "Couldn't open the local conversation index."));
            }
            sqlite3_busy_timeout(db,1500);
        }
        public void Query(string sql,string id,Action<IntPtr> row)
        {
            IntPtr stmt;
            if (sqlite3_prepare16_v2(db,sql,-1,out stmt,IntPtr.Zero)!=0)
                throw new IOException(UiLanguage.Text("会话索引不可用。", "Conversation index unavailable. ") + Marshal.PtrToStringUni(sqlite3_errmsg16(db)));
            try {
                int rc=sqlite3_bind_text16(stmt,1,id,-1,new IntPtr(-1));
                if (rc==0) while ((rc=sqlite3_step(stmt))==100) row(stmt);
                if (rc!=101) throw new IOException(UiLanguage.Text("读取会话索引失败。", "Couldn't read the conversation index. ") + Marshal.PtrToStringUni(sqlite3_errmsg16(db)));
            } finally { sqlite3_finalize(stmt); }
        }
        public void Dispose() { if (db!=IntPtr.Zero) sqlite3_close(db); db=IntPtr.Zero; }
    }

    const string Sql="winsqlite3.dll";
    [DllImport(Sql)] static extern int sqlite3_open_v2(byte[] name,out IntPtr db,int mode,IntPtr vfs);
    [DllImport(Sql)] static extern int sqlite3_busy_timeout(IntPtr db,int ms);
    [DllImport(Sql,CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int sqlite3_prepare16_v2(IntPtr db,string sql,int len,out IntPtr stmt,IntPtr tail);
    [DllImport(Sql,CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int sqlite3_bind_text16(IntPtr stmt,int pos,string text,int len,IntPtr destructor);
    [DllImport(Sql)] static extern int sqlite3_step(IntPtr stmt);
    [DllImport(Sql)] static extern IntPtr sqlite3_column_text16(IntPtr stmt,int col);
    [DllImport(Sql)] static extern long sqlite3_column_int64(IntPtr stmt,int col);
    [DllImport(Sql)] static extern int sqlite3_finalize(IntPtr stmt);
    [DllImport(Sql)] static extern int sqlite3_close(IntPtr db);
    [DllImport(Sql)] static extern IntPtr sqlite3_errmsg16(IntPtr db);
}
