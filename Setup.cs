using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
[assembly:AssemblyTitle("PoE2 • Spolszczenie PL/EN")]
[assembly:AssemblyVersion("11.0.0.0")]
public static class Patch {
 const string Clean="54E351E41AF084D7A425DD2566285ECE5FF8F0CEED04C5207E1C4E489E69E59F",Dll="019CAFD2A2A955E4B12B34492162A9261053BEF09C6CF3209A85B25A9952C613";
 const string Patched="1E8EEB70ECE9C8AC8431890C32870BDE183F8AEF25B8A4A087B03816A983A757",Bundle="A939A15249061A9A047D6EC13BDD0F9091AD84C80A3EFEDDD8D9035C63B8101B";
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr LoadLibraryEx(string path,IntPtr h,uint flags);
 [DllImport("kernel32.dll",CharSet=CharSet.Ansi,ExactSpelling=true)] static extern IntPtr GetProcAddress(IntPtr h,string name);
 [DllImport("kernel32.dll")]static extern bool FreeLibrary(IntPtr h);
 delegate long Unpack(IntPtr src,long n,IntPtr dst,long len,int safe,int crc,int verbose,IntPtr basePtr,long baseLen,IntPtr cb,IntPtr ctx,IntPtr scratch,long scratchLen,int phase);
 delegate long Pack(int codec,IntPtr src,long n,IntPtr dst,IntPtr level,IntPtr opts,IntPtr dict,IntPtr lrm,IntPtr tmp,long size);
 static Unpack decode;static Pack encode;
 static void Check(bool ok,string msg){if(!ok)throw new IOException(msg);}
 static string Hex(byte[] x){return BitConverter.ToString(x).Replace("-","");}
 static string Hash(string p){using(var input=File.OpenRead(p))using(var sha=SHA256.Create())return Hex(sha.ComputeHash(input));}
 static string Hash(byte[] p){using(var sha=SHA256.Create())return Hex(sha.ComputeHash(p));}
 static int I(byte[] b,int at){return BitConverter.ToInt32(b,at);}
 static void Set(byte[] b,int at,int v){Buffer.BlockCopy(BitConverter.GetBytes(v),0,b,at,4);}
 const int Block=262144;
 static unsafe byte[] Read(string path,int offset,int len){
 using(var f=File.OpenRead(path))using(var br=new BinaryReader(f)){
 byte[] h=br.ReadBytes(60);int n=I(h,36),step=I(h,40),total=I(h,0);
 Check(total>0&&n>0&&n<100000&&step>0&&step<=4194304&&n==(total-1)/step+1,"Nieznany format archiwum: "+Path.GetFileName(path));
 if(len<0)len=total;
 Check(offset>=0&&len>0&&len<=total-offset,"Nieprawidłowy zakres danych.");
 byte[] result=new byte[len],chunk=new byte[step+64];int[] sizes=new int[n];
 for(int i=0;i<n;i++)sizes[i]=br.ReadInt32();
 for(int i=0;i<n&&i*step<offset+len;i++){
 int size=sizes[i],start=i*step,count=Math.Min(step,total-start);
 Check(size>0&&size<=step*2,"Uszkodzone archiwum.");
 if(start+count<=offset){f.Position+=size;continue;}
 byte[] src=br.ReadBytes(size);Check(src.Length==size,"Niepełne archiwum.");
 fixed(byte* a=src,b=chunk){
 Check(decode((IntPtr)a,size,(IntPtr)b,count,1,1,0,IntPtr.Zero,0,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,0,3)==count,"Nie można odczytać danych: "+Path.GetFileName(path));
 }
 int s=Math.Max(offset,start);Buffer.BlockCopy(chunk,s-start,result,s-offset,Math.Min(offset+len,start+count)-s);
 }
 return result;
 }}
 static unsafe void Write(string file,byte[] data){
 int n=(data.Length-1)/Block+1;byte[] h=new byte[60+4*n],buf=new byte[Block*2];
 Set(h,0,data.Length);Set(h,8,h.Length-12);Set(h,12,9);Set(h,16,1);Set(h,20,data.Length);Set(h,36,n);Set(h,40,Block);
 using(var f=new FileStream(file,FileMode.CreateNew,FileAccess.Write)){
 f.Position=h.Length;
 fixed(byte* a=data,b=buf){
 for(int i=0;i<n;i++){
 int len=Math.Min(Block,data.Length-i*Block);
 int z=(int)encode(9,(IntPtr)(a+i*Block),len,(IntPtr)b,(IntPtr)1,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,0);
 Check(z>0&&z<=buf.Length,"Błąd pakowania.");
 Set(h,60+4*i,z);f.Write(buf,0,z);
 }}
 Set(h,4,(int)f.Length-h.Length);Set(h,28,I(h,4));f.Position=0;f.Write(h,0,h.Length);f.Flush(true);
 }}
 static void Build(string root,string next,string data,Action<int,string> progress){
 using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("pl.gz"))
 using(var br=new BinaryReader(new GZipStream(stream,CompressionMode.Decompress))){
 progress(5,"Odczyt indeksu gry");
 int p=br.ReadInt32(),len=br.ReadInt32(),n=br.ReadInt32();
 Check(n==912&&len==104224516&&p==2395140,"Nieznany pakiet.");
 byte[] original=Read(Path.Combine(root,"_.index.bin"),0,-1),index=new byte[original.Length+18],dest=new byte[len];
 Buffer.BlockCopy(original,0,index,0,p);Buffer.BlockCopy(original,p,index,p+18,original.Length-p);
 int bid=I(index,0);Set(index,0,bid+1);Set(index,p,10);Encoding.ASCII.GetBytes("PoE2PL11/0").CopyTo(index,p+4);Set(index,p+14,len);
 original=null;
 for(int i=0;i<n;i++){
 string path=Encoding.UTF8.GetString(br.ReadBytes(br.ReadInt32()));
 int at=br.ReadInt32(),off=br.ReadInt32(),size=br.ReadInt32(),to=br.ReadInt32(),newsize=br.ReadInt32();
 byte[] src=Read(Path.Combine(root,path),off,size);
 Check(Hash(src)==Hex(br.ReadBytes(32)),"Niezgodne dane gry: "+path);
 Set(index,at,bid);Set(index,at+4,to);Set(index,at+8,newsize);
 int a=0,b=to;
 for(;;){
 int copy=br.ReadInt32();if(copy==-1)break;
 int skip=br.ReadInt32(),add=br.ReadInt32();
 Buffer.BlockCopy(src,a,dest,b,copy);a+=copy+skip;b+=copy;
 if(add>0){br.ReadBytes(add).CopyTo(dest,b);b+=add;}
 }
 Check(b+size-a==to+newsize,"Błąd rozmiaru tłumaczenia.");Buffer.BlockCopy(src,a,dest,b,size-a);
 if(i%20==0)progress(12+i*48/n,"Odtwarzanie tłumaczenia  ·  "+(i+1)+" / "+n);
 }
 string ih=Hex(br.ReadBytes(32)),dh=Hex(br.ReadBytes(32));
 Check(Hash(index)==ih&&Hash(dest)==dh,"Dane nie odpowiadają wersji V11.");
 progress(62,"Pakowanie tłumaczenia");Write(data,dest);
 progress(72,"Pakowanie indeksu");Write(next,index);
 progress(87,"Sprawdzanie gotowych archiwów");
 Check(Hash(Read(data,0,-1))==dh&&Hash(Read(next,0,-1))==ih,"Błąd ponownego odczytu.");
 }}
 static void Closed(){Check(!Process.GetProcesses().Any(x=>x.ProcessName.StartsWith("PathOfExile",StringComparison.OrdinalIgnoreCase)),"Zamknij Path of Exile i spróbuj ponownie.");}
 public static string Run(string folder,bool undo,Action<int,string> progress){
 using(var mutex=new Mutex(false,"Local\\PoE2PL11Installer")){
 try{Check(mutex.WaitOne(0),"Instalator jest już uruchomiony.");}catch(AbandonedMutexException){}
 try{return RunLocked(folder,undo,progress??delegate{});}finally{mutex.ReleaseMutex();}
 }}
 static string RunLocked(string folder,bool undo,Action<int,string> progress){
 Closed();
 string home=Path.GetFullPath(folder.Trim().Trim('"')),root=Path.Combine(home,"Bundles2"),idx=Path.Combine(root,"_.index.bin"),dir=Path.Combine(root,"PoE2PL11"),backup=Path.Combine(dir,"original.index.bak"),data=Path.Combine(dir,"0.bundle.bin"),dll=Path.Combine(home,"oo2core_9_win64.dll");
 Check(File.Exists(idx),"Wskaż katalog Path of Exile 2 zawierający folder Bundles2.");
 Check((File.GetAttributes(root)&FileAttributes.ReparsePoint)==0&&(!Directory.Exists(dir)||(File.GetAttributes(dir)&FileAttributes.ReparsePoint)==0),"Wymagany rzeczywisty folder Bundles2 i kopii zapasowej.");
 progress(1,"Sprawdzanie wersji gry");
 string current=Hash(idx);
 if(current==Patched&&!undo){Check(File.Exists(data)&&Hash(data)==Bundle&&File.Exists(backup)&&Hash(backup)==Clean,"Niepełna instalacja. Sprawdź kopię i użyj opcji przywracania.");return "Spolszczenie V11 jest już zainstalowane.";}
 if(current==Clean&&undo){
 if(File.Exists(data)&&Hash(data)==Bundle)File.Delete(data);
 return "Oryginalny indeks jest już aktywny.";
 }
 Check(current==(undo?Patched:Clean),"Inny indeks gry. Obsługiwany jest czysty build Steam 27643583 lub V11 z tego instalatora. Nie zmieniono plików. Nie przywracaj starego indeksu po aktualizacji gry.");
 string id=Guid.NewGuid().ToString("N"),next=Path.Combine(root,id+".tmp"),temp=Path.Combine(root,id+".data"),prev=Path.Combine(root,id+".prev");
 bool placed=false,swapped=false;
 try{
 if(undo){
 Check(File.Exists(backup)&&Hash(backup)==Clean,"Brak prawidłowej kopii. Skorzystaj ze sprawdzania spójności plików Steam.");
 File.Copy(backup,next);
 }else{
 Check(File.Exists(dll)&&Hash(dll)==Dll,"Brak zgodnej biblioteki oo2core_9_win64.dll w folderze gry.");
 Check(!File.Exists(data)||Hash(data)==Bundle,"Konflikt plików w PoE2PL11.");
 Check(!File.Exists(backup)||Hash(backup)==Clean,"Inna kopia zapasowa w PoE2PL11. Nie zostanie nadpisana.");
 IntPtr lib=LoadLibraryEx(dll,IntPtr.Zero,0x900);
 Check(lib!=IntPtr.Zero,"Nie można załadować biblioteki gry.");
 try{
 decode=(Unpack)Marshal.GetDelegateForFunctionPointer(GetProcAddress(lib,"OodleLZ_Decompress"),typeof(Unpack));
 encode=(Pack)Marshal.GetDelegateForFunctionPointer(GetProcAddress(lib,"OodleLZ_Compress"),typeof(Pack));
 Build(root,next,temp,progress);
 }finally{FreeLibrary(lib);}
 Check(Hash(temp)==Bundle,"Niezgodny wynik pakowania danych.");
 Directory.CreateDirectory(dir);
 if(!File.Exists(backup)){File.Copy(idx,temp+".bak");Check(Hash(temp+".bak")==Clean,"Błąd kopii.");File.Move(temp+".bak",backup);}
 if(!File.Exists(data)){File.Move(temp,data);placed=true;}
 Check(Hash(data)==Bundle&&Hash(backup)==Clean,"Nieprawidłowe archiwum lub kopia.");
 }
 progress(95,"Końcowa weryfikacja");
 string expected=undo?Clean:Patched;
 Check(Hash(next)==expected&&Hash(idx)==current,"Indeks uległ zmianie. Operacja przerwana.");Closed();
 File.Replace(next,idx,prev);swapped=true;
 if(Hash(idx)!=expected||Hash(prev)!=current){File.Replace(prev,idx,null);swapped=false;throw new IOException("Przywrócono poprzedni indeks.");}
 TryDelete(prev);
 if(undo&&File.Exists(data)&&Hash(data)==Bundle)TryDelete(data);
 return undo?"Przywrócono oryginalny indeks. Kopia pozostaje w Bundles2\\PoE2PL11.":"Zainstalowano V11. W grze wybierz język English.";
 }finally{TryDelete(next);TryDelete(temp);TryDelete(temp+".bak");if(placed&&!swapped)TryDelete(data);}
 }
 static void TryDelete(string p){try{if(File.Exists(p))File.Delete(p);}catch(IOException){}catch(UnauthorizedAccessException){}}
}
public sealed class Setup : Form {
 TextBox path=new TextBox();
 Button select=new Button(),install=new Button(),undo=new Button();
 Label status;
 ProgressBar bar=new ProgressBar();
 bool busy;
 Color gold=Color.FromArgb(237,196,126),bg=Color.FromArgb(22,27,34),light=Color.FromArgb(226,231,236);
 Label Line(string text,int x,int y,int w,int h,float size,Color color,bool bold){
 var l=new Label{Text=text,Left=x,Top=y,Width=w,Height=h,ForeColor=color,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular)};Controls.Add(l);return l;
 }
 void Btn(Button b,string text,int x,int y,int w,int h,bool accent){
 b.SetBounds(x,y,w,h);b.Text=text;b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderColor=accent?gold:Color.SlateGray;b.BackColor=accent?gold:Color.FromArgb(37,45,56);b.ForeColor=accent?bg:light;b.Cursor=Cursors.Hand;b.Font=new Font("Segoe UI",10,FontStyle.Bold);Controls.Add(b);
 }
 static string Find(){
 try{
 string steam=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath","") as string;
 if(!String.IsNullOrEmpty(steam)){
 string v=Path.Combine(steam,@"steamapps\libraryfolders.vdf");
 var libs=new System.Collections.Generic.List<string>{steam};
 if(File.Exists(v))foreach(string line in File.ReadLines(v)){
 var s=line.Split('"');if(s.Length>=4&&s[1]=="path")libs.Add(s[3].Replace(@"\\",@"\"));
 }
 foreach(var l in libs){string p=Path.Combine(l,@"steamapps\common\Path of Exile 2");if(File.Exists(Path.Combine(p,@"Bundles2\_.index.bin")))return p;}
 }
 }catch(Exception){}
 return "";
 }
 public Setup(){
 AutoScaleMode=AutoScaleMode.None;Text="PoE2  •  Polski PL/EN  |  V11";StartPosition=FormStartPosition.CenterScreen;
 ClientSize=new Size(650,458);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;BackColor=bg;ForeColor=light;
 Line("PATH OF EXILE 2     /     STEAM     /     V11",28,23,585,24,10,gold,true);
 Line("Spolszczenie PL/EN",25,49,600,53,24,light,true);
 Line("Polskie opisy i interfejs. Angielskie nazwy umiejętności i przedmiotów.",29,106,600,32,10,light,false);
 Line("Folder gry",28,151,280,24,10,gold,true);
 path.SetBounds(30,180,461,30);path.Font=new Font("Segoe UI",11);path.BackColor=Color.FromArgb(36,44,55);path.ForeColor=light;path.Text=Find();Controls.Add(path);
 Btn(select,"Wybierz…",503,177,116,34,false);
 select.Click+=delegate{using(var f=new FolderBrowserDialog{Description="Wybierz folder Path of Exile 2",ShowNewFolderButton=false,SelectedPath=path.Text})if(f.ShowDialog()==DialogResult.OK)path.Text=f.SelectedPath;};
 Line("Wymagany build Steam 27643583. Zamknij grę i wstrzymaj aktualizacje.\nInstalator zapisze kopię oryginalnego indeksu przed podmianą.",28,228,598,54,10,light,false);
 Btn(install,"Zainstaluj spolszczenie",30,287,286,46,true);Btn(undo,"Przywróć oryginał",331,287,288,46,false);
 install.Click+=delegate{Start(false);};undo.Click+=delegate{Start(true);};
 bar.SetBounds(30,355,589,8);Controls.Add(bar);
 status=Line("Po instalacji ustaw język gry na English.",28,377,596,74,10,light,false);
 FormClosing+=delegate(object sender,FormClosingEventArgs e){e.Cancel=busy;};
 }
 async void Start(bool remove){
 if(String.IsNullOrWhiteSpace(path.Text)){status.Text="Wybierz folder gry.";return;}
 string folder=path.Text;
 if(MessageBox.Show(this,(remove?"Przywrócić oryginalny indeks?":"Zainstalować wersję V11?")+"\n\n"+folder,Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
 busy=true;select.Enabled=undo.Enabled=install.Enabled=path.Enabled=false;bar.Value=0;status.ForeColor=light;
 try{
 string result=await Task.Run(()=>Patch.Run(folder,remove,(n,t)=>BeginInvoke(new Action(()=>{bar.Value=n;status.Text=t;}))));
 status.Text=result;status.ForeColor=Color.LightGreen;bar.Value=100;
 }catch(Exception ex){status.ForeColor=Color.LightSalmon;status.Text=ex.Message;bar.Value=0;MessageBox.Show(this,ex.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 finally{busy=false;select.Enabled=undo.Enabled=install.Enabled=path.Enabled=true;}
 }
 [STAThread] public static void Main(){Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new Setup());}
}

