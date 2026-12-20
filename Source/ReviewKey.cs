using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Midway {
// One generic credential in the current Windows account. Never serialize
// credentials in Profile, prefill the input or pass a key into a review ticket.
internal sealed class ReviewKey {
 internal static readonly ReviewKey Local=new ReviewKey("Midway Guide/OpenAI");
 readonly string target;
 internal ReviewKey(string name){target=name;}
 const int Generic=1,LocalMachine=2;
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct Credential {
    internal int Flags,Type;
    internal string Target,Comment;
    internal System.Runtime.InteropServices.ComTypes.FILETIME Written;
    internal int Size;
    internal IntPtr Blob;
    internal int Persist,Count;
    internal IntPtr Attributes,Alias;
    internal string User;
 }
 [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
 static extern bool CredRead(string target,int type,int flags,out IntPtr data);
 [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
 static extern bool CredWrite(ref Credential data,int flags);
 [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
 static extern bool CredDelete(string target,int type,int flags);
 [DllImport("advapi32.dll")]
 static extern void CredFree(IntPtr data);
 internal bool Exists{
    get{
       IntPtr p;
       if(!CredRead(target,Generic,0,out p))return false;
       CredFree(p);return true;
    }
 }
 internal string Read(){
    IntPtr p;
    if(!CredRead(target,Generic,0,out p))return null;
    try{
       var entry=(Credential)Marshal.PtrToStructure(p,typeof(Credential));
       return Marshal.PtrToStringUni(entry.Blob,entry.Size/2);
    }finally{CredFree(p);}
 }
 internal static bool Valid(string key){
    return key!=null&&System.Text.RegularExpressions.Regex.IsMatch(key,@"\Ask-[a-zA-Z0-9_-]{16,1000}\z");
 }
 internal bool Write(string key){
    if(!Valid(key))return false;
    var entry=new Credential{Type=Generic,Target=target,User="OpenAI",Persist=LocalMachine,
       Blob=Marshal.StringToCoTaskMemUni(key),Size=key.Length*2};
    try{return CredWrite(ref entry,0);}
    finally{Marshal.ZeroFreeCoTaskMemUnicode(entry.Blob);}
 }
 internal bool Remove(){return CredDelete(target,Generic,0);}
 internal static bool HasEnvironmentKey{get{return !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("OPENAI_API_KEY"));}}
}
public partial class Desk {
 void EditReviewKey(){
    var vault=ReviewKey.Local;
    bool saved=vault.Exists;
    using(var dialog=new Form{Icon=appIcon,Text="Midway Guide  /  OpenAI",BackColor=bg,StartPosition=FormStartPosition.CenterParent,
       FormBorderStyle=FormBorderStyle.FixedDialog,ShowInTaskbar=false,MaximizeBox=false,MinimizeBox=false,ClientSize=new Size(506,256)}){
       var title=new Label{Text="GPT-6 Luna   /   API key",Bounds=new Rectangle(20,17,466,29),Font=Ink.Face(19,true),ForeColor=white};
       var info=new Label{Bounds=new Rectangle(20,53,466,45),Font=Ink.Face(14),ForeColor=sub,
          Text=(saved?"A key is saved. Paste a new one to replace it.":ReviewKey.HasEnvironmentKey?"Using OPENAI_API_KEY. A saved key takes priority.":"Paste your OpenAI project key below.")+
             "\nSaved in Windows Credential Manager for this account."};
       var input=new TextBox{AccessibleName="OpenAI API key",UseSystemPasswordChar=true,Bounds=new Rectangle(20,102,466,34),
          Font=Ink.Face(18),BackColor=up,ForeColor=white,BorderStyle=BorderStyle.FixedSingle,TabIndex=0};
       var feedback=new Label{Bounds=new Rectangle(20,141,466,48),ForeColor=sub,Font=Ink.Face(14),
          Text="Saving leaves AI review off. Enable it on the Plan page.\nOpenAI bills API requests separately from ChatGPT."};
       Func<string,int,Button> button=(text,x)=>new Button{Text=text,Bounds=new Rectangle(x,197,120,38),
          FlatStyle=FlatStyle.Flat,Font=Ink.Face(14,true),BackColor=up,ForeColor=white};
       var save=button(saved?"Replace key":"Save key",366);save.ForeColor=dark;save.BackColor=mint;
       var cancel=button("Cancel",234);cancel.DialogResult=DialogResult.Cancel;
       var remove=button("Remove key",20);remove.Visible=saved;remove.ForeColor=Ink.Red;
       dialog.Controls.AddRange(new Control[]{title,info,input,feedback,save,cancel,remove});
       dialog.CancelButton=cancel;dialog.AcceptButton=save;dialog.ActiveControl=input;
       Action<string> error=msg=>{feedback.Text=msg;feedback.ForeColor=Ink.Red;input.Focus();};
       save.Click+=(s,e)=>{
          string key=input.Text.Trim();
          if(!ReviewKey.Valid(key)){error("Paste the entire secret key beginning with sk- and no spaces.");return;}
          if(!vault.Write(key)){error("Windows could not save the key. Check Credential Manager.");return;}
          dialog.DialogResult=DialogResult.OK;
       };
       remove.Click+=(s,e)=>{
          if(MessageBox.Show(dialog,"Remove the saved key from this PC and turn off AI review? The key will still exist on OpenAI.","Remove saved key",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
          if(!vault.Remove()){error("Windows could not remove the saved key.");return;}
          dialog.DialogResult=DialogResult.OK;
       };
       bool changed=dialog.ShowDialog(this)==DialogResult.OK;
       input.Clear();input.ClearUndo();
       if(!changed)return;
       P.AiReview=false;strategyReview=new StrategyReview();R.Review=null;R.Note=null;Save();Invalidate();
    }
 }
}
}
