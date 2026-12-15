using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace BimBatch2024;

internal sealed class SessionArchive
{
    readonly string folder;
    readonly byte[] entropy;
    public SessionArchive(string root, string identity, ModelSettings config)
    {
        if (string.IsNullOrWhiteSpace(identity)) throw new ArgumentException("请先保存项目。");
        using var hash=SHA256.Create();
        var scope=new JavaScriptSerializer().Serialize(new[]{identity,config.Endpoint,config.Model});
        entropy=hash.ComputeHash(Encoding.UTF8.GetBytes(scope));
        folder=Path.Combine(root,BitConverter.ToString(entropy).Replace("-",""));
    }
    internal string[] List() => Directory.Exists(folder)
        ? Directory.GetFiles(folder,"*.chat").Select(Path.GetFileNameWithoutExtension)
            .OrderByDescending(x=>x).ToArray() : Array.Empty<string>();
    string FileOf(string id)
    {
        if(id==null || !System.Text.RegularExpressions.Regex.IsMatch(id,@"\A[0-9]{8}-[0-9]{6}-[0-9a-f]{12}\z"))
            throw new ArgumentException("无效会话编号");
        return Path.Combine(folder,id+".chat");
    }
    internal string Save(string[] entries)
    {
        Validate(entries);
        var data=Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(entries));
        var encrypted=ProtectedData.Protect(data,entropy,DataProtectionScope.CurrentUser);
        Directory.CreateDirectory(folder);
        var id=DateTime.UtcNow.ToString("yyyyMMdd-HHmmss",System.Globalization.CultureInfo.InvariantCulture)+"-"+Guid.NewGuid().ToString("N").Substring(0,12);
        using var f=new FileStream(FileOf(id),FileMode.CreateNew,FileAccess.Write);
        f.Write(encrypted,0,encrypted.Length);
        return id;
    }
    static void Validate(string[] entries)
    {
        if(entries==null||entries.Length==0||entries.Length%2!=0||entries.Length>16||entries.Any(x=>x==null||x.Length>2500))
            throw new ArgumentException("没有可保存的完整模型问答，或会话格式有误。");
    }
    internal string[] Load(string id)
    {
        string path=FileOf(id);
        if(new FileInfo(path).Length>512000)throw new InvalidDataException("会话过大");
        var data=ProtectedData.Unprotect(File.ReadAllBytes(path),entropy,DataProtectionScope.CurrentUser);
        var entries=new JavaScriptSerializer().Deserialize<string[]>(Encoding.UTF8.GetString(data));
        Validate(entries);
        return entries;
    }
    internal void Delete(string id) => File.Delete(FileOf(id));
}

internal sealed partial class Workbench
{
    void SessionTools(StackPanel page)
    {
        var card=Card(page,"模型会话");
        var list=new ComboBox{MinHeight=30};
        var note=Copy("按项目和模型隔离，手动保存最近 8 组问答。恢复后再次提问会把历史发送给当前模型。");
        card.Children.Add(note);
        card.Children.Add(list);
        foreach(var label in new[]{"列出已保存会话","保存当前问答","打开所选会话","新建会话","导出所选问答","删除所选会话"})
        {
            var b=MakeButton(label,()=>Run(async ()=>{
                try {
                    if(chatTaskPending || pendingLocal!=null || resumeChat!=null)
                        throw new InvalidOperationException("请先处理待确认任务。");
                    if(label=="新建会话"){ResetConversation();return;}
                    if(!(host is RevitWorkbenchHost backend))return;
                    LoadSettings();
                    var scope=await backend.SessionIdentity();
                    var store=new SessionArchive(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "BimBatch2024","sessions"),scope.Identity,modelSettings);
                    var id=list.SelectedItem as string;
                    if(label=="保存当前问答") id=store.Save(memory.Snapshot(scope.Token,modelSettings));
                    else if(label!="列出已保存会话")
                    {
                        if(id==null) throw new InvalidOperationException("请先列出并选择会话。");
                        if(label=="删除所选会话"){
                            if(MessageBox.Show("永久删除此会话副本？"+id,"模型会话",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                            store.Delete(id);id=null;
                        }else{
                            var entries=store.Load(id);
                            if(label=="打开所选会话"){
                                await backend.BindReference(scope.Token);
                                ResetConversation();
                                memory.Restore(scope.Token,modelSettings,entries);
                                for(int i=0;i<entries.Length;i++)AddMessage(entries[i],i%2==0);
                                return;
                            }
                            var dialog=new SaveFileDialog{FileName=id+".txt",Filter="明文会话 (*.txt)|*.txt",OverwritePrompt=true};
                            if(dialog.ShowDialog()==true) File.WriteAllLines(dialog.FileName,entries.Select((x,i)=>(i%2==0?"用户  ":"助手  ")+x),Encoding.UTF8);
                        }
                    }
                    var all=store.List();list.ItemsSource=all;list.SelectedItem=id??all.FirstOrDefault();
                    note.Text="当前项目与模型共 "+all.Length+" 份问答。导出为明文，恢复内容会参与后续对话。";
                }catch(Exception e){note.Text=e.Message;}
            }));
            b.HorizontalAlignment=HorizontalAlignment.Stretch;
            card.Children.Add(b);
        }
    }
    void ResetConversation()
    {
        DiscardDoor();InvalidateChatProposal();memory.Clear();lastExecution=default;
        feed.Children.Clear();hasMessages=false;prompt.Clear();attachments.Clear();FillChips();
        BuildWelcome();Navigate("chat");
    }
}
