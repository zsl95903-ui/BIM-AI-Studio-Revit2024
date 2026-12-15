using System;
using System.Collections.Generic;
using System.Linq;
namespace BimBatch2024;

// Keep complete prompt/reply pairs. Never replay a proposal as execution.
internal sealed class Conversation
{
    readonly List<string> entries = new List<string>();
    string document, endpoint, model;
    int generation;
    internal int Begin(string token, ModelSettings service, out string[] history)
    {
        if (string.IsNullOrEmpty(token) || token != document || service.Endpoint != endpoint || model != service.Model)
            Clear();
        document=token; endpoint=service.Endpoint; model=service.Model;
        history=entries.ToArray();
        return ++generation;
    }
    internal string[] Snapshot(string token,ModelSettings config)
    {
        if(string.IsNullOrEmpty(token)||token!=document||config.Endpoint!=endpoint||config.Model!=model)
            throw new InvalidOperationException("当前项目没有匹配此模型的会话。");
        return entries.ToArray();
    }
    internal void Restore(string token, ModelSettings config, string[] values)
    {
        Clear();
        Begin(token,config,out _);
        entries.AddRange(values);
    }
    internal void Clear() { generation++; entries.Clear(); document=null; }
    internal bool Current(int ticket) => ticket==generation;
    internal void Finish(int ticket,string question,string answer)
    {
        if (!Current(ticket) || string.IsNullOrEmpty(document)) return;
        generation++;
        entries.Add(Clip(question)); entries.Add(Clip(answer));
        while(entries.Count>16 || entries.Sum(x=>x.Length)>16000) entries.RemoveRange(0,2);
    }
    static string Clip(string s) => s.Length<=2400 ? s : s.Substring(0,2400)+"…[节选]";
}
