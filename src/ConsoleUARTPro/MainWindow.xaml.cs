using System; using System.Net.Http; using System.Diagnostics; using System.Text.Json.Nodes; using System.Reflection; using System.IO; using System.IO.Ports; using System.Linq; using System.Text.Json; using System.Windows; using Microsoft.Win32; namespace ConsoleUARTPro; public partial class MainWindow : Window { SerialPort? serial; readonly object receiveLock=new(); readonly System.Text.StringBuilder pending=new(); readonly System.Windows.Threading.DispatcherTimer flushTimer=new(){Interval=TimeSpan.FromMilliseconds(100)}; const int MaxDisplay=250000; const int MaxPending=1000000; int dropped; string? capturePath; StreamWriter? capture; readonly string settings=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ConsoleUARTPro","settings.json"); public MainWindow(){InitializeComponent(); Log.IsUndoEnabled=false; flushTimer.Tick+=(_,_)=>FlushLog(); flushTimer.Start(); Refresh_Click(this,new RoutedEventArgs()); LoadPrefs(); AppVersion.Text="Version: "+(Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "unknown"); Loaded+=async (_,_)=>{await System.Threading.Tasks.Task.Delay(1500);if(IsLoaded && UpdateMode.SelectedIndex>0)await CheckReleaseAsync(false);}; Closed+=(_,_)=>{flushTimer.Stop(); StopSerial();};} void Refresh_Click(object sender,RoutedEventArgs e){Ports.ItemsSource=SerialPort.GetPortNames().OrderBy(x=>x).ToArray();Ports.SelectedIndex=Ports.Items.Count>0?0:-1;} void Connect_Click(object sender,RoutedEventArgs e){if(Ports.SelectedItem is not string port){Status.Text="Select a serial port.";return;} try {StopSerial(); int baud=int.Parse(((System.Windows.Controls.ComboBoxItem)Bauds.SelectedItem).Content.ToString()!);serial=new SerialPort(port,baud){ReadTimeout=500,Handshake=Handshake.None,DtrEnable=false,RtsEnable=false};lock(receiveLock){capturePath=Path.Combine(Path.GetTempPath(),"ConsoleUARTPro-"+Guid.NewGuid().ToString("N")+".log");capture=new StreamWriter(capturePath){AutoFlush=false};} serial.DataReceived+=Received;serial.Open();Status.Text="Connected to "+port+" (RX-only software; verify hardware adapter safety).";}catch(Exception ex){StopSerial();Status.Text=ex.Message;}} void Received(object sender,SerialDataReceivedEventArgs e)
{
    try {
        if(sender is not SerialPort port)return;
        lock(receiveLock){
            if(!ReferenceEquals(port,serial))return;
            var data=port.ReadExisting();
            try{capture?.Write(data);}catch(IOException){capture?.Dispose();capture=null;dropped=-1;}
            if(pending.Length+data.Length>MaxPending){pending.Clear();if(dropped>=0)dropped++;}
            pending.Append(data.Length>MaxPending?data.Substring(data.Length-MaxPending):data);
        }
    }catch(InvalidOperationException){}catch(IOException){}
}
void FlushLog(){
    string data; int lost;
    lock(receiveLock){data=pending.ToString();pending.Clear();lost=dropped;dropped=0;}
    if(lost!=0)Status.Text=lost<0?"Capture write failed; save visible log.":"Display backlog trimmed; full capture is available in the session file.";
    if(data.Length==0)return;
    bool follow=Log.VerticalOffset+Log.ViewportHeight>=Log.ExtentHeight-24 && Log.SelectionLength==0;
    if(Log.Text.Length+data.Length>MaxDisplay){
        var combined=Log.Text+data;
        Log.Text=combined.Substring(Math.Max(0,combined.Length-MaxDisplay));
    }else Log.AppendText(data);
    if(follow)Log.ScrollToEnd();
}
void StopSerial(){
    var old=serial;serial=null;
    if(old!=null){old.DataReceived-=Received;try{old.Dispose();}catch(IOException){}}
    lock(receiveLock){try{capture?.Dispose();}catch(IOException){Status.Text="Capture flush failed.";}capture=null;}
    FlushLog();
}
void Disconnect_Click(object sender,RoutedEventArgs e){StopSerial();Status.Text="Disconnected";}
void Save_Click(object sender,RoutedEventArgs e){
    FlushLog();
    var dialog=new SaveFileDialog{Filter="Text log|*.txt",FileName="uart-log.txt"};
    if(dialog.ShowDialog()!=true)return;
    try{
        lock(receiveLock){
            if(capturePath!=null && File.Exists(capturePath)){capture?.Flush();File.Copy(capturePath,dialog.FileName,true);}
            else File.WriteAllText(dialog.FileName,Log.Text);
        }
    }catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){Status.Text="Save failed: "+ex.Message;}
}
void Save_ClickPrefs(object sender,RoutedEventArgs e){var data=new Prefs(UpdateMode.SelectedIndex,Database.IsChecked==true,Pico.IsChecked==true,Esp.IsChecked==true,Pi.IsChecked==true,Boardview.IsChecked==true,Thermal.IsChecked==true,Logic.IsChecked==true);Directory.CreateDirectory(Path.GetDirectoryName(settings)!);File.WriteAllText(settings,JsonSerializer.Serialize(data));PrefsStatus.Text="Preferences saved. No software was downloaded or installed.";} void LoadPrefs(){try{var p=JsonSerializer.Deserialize<Prefs>(File.ReadAllText(settings));if(p==null)return;UpdateMode.SelectedIndex=Math.Clamp(p.Mode,0,2);Database.IsChecked=p.Database;Pico.IsChecked=p.Pico;Esp.IsChecked=p.Esp;Pi.IsChecked=p.Pi;Boardview.IsChecked=p.Boardview;Thermal.IsChecked=p.Thermal;Logic.IsChecked=p.Logic;}catch(IOException){}catch(JsonException){}} static readonly HttpClient updatesHttp = CreateUpdateClient();
 static HttpClient CreateUpdateClient() { var client=new HttpClient{Timeout=TimeSpan.FromSeconds(12)};client.DefaultRequestHeaders.UserAgent.ParseAdd("ConsoleUARTPro-UpdateCheck/1.0");return client; }
 bool checkingUpdates;
 async void CheckUpdates_Click(object sender,RoutedEventArgs e) => await CheckReleaseAsync(true);
 async System.Threading.Tasks.Task CheckReleaseAsync(bool manual) {
   if(checkingUpdates)return;
   checkingUpdates=true;
   UpdateCheckStatus.Text="Checking GitHub releases...";
   try {
     using var response=await updatesHttp.GetAsync("https://api.github.com/repos/Brcak/ConsoleUARTPro/releases/latest");
     if(response.StatusCode==System.Net.HttpStatusCode.NotFound){UpdateCheckStatus.Text="No published release available (or repository is private).";return;}
     response.EnsureSuccessStatusCode();
     var data=JsonNode.Parse(await response.Content.ReadAsStringAsync());
     var tag=data?["tag_name"]?.GetValue<string>()??"";
     if(!Version.TryParse(tag.TrimStart('v','V'),out var latest)){UpdateCheckStatus.Text="Release version not recognized.";return;}
     var current=Assembly.GetExecutingAssembly().GetName().Version??new Version(0,0);
     var normalized=new Version(latest.Major,latest.Minor,Math.Max(0,latest.Build),Math.Max(0,latest.Revision));
     if(normalized<=current){UpdateCheckStatus.Text="You have the latest version ("+current+").";return;}
     UpdateCheckStatus.Text="Update available: "+tag;
     if(!IsLoaded || (!manual && (serial?.IsOpen==true || UpdateMode.SelectedIndex==0)))return;
     if(!manual && UpdateMode.SelectedIndex==1)return;
     if(serial?.IsOpen==true){UpdateCheckStatus.Text="Disconnect UART before installing updates.";return;}
     if(MessageBox.Show("Version "+tag+" is available. Download the unsigned installer and verify its SHA-256 checksum?","Console UART Pro update",MessageBoxButton.YesNo,MessageBoxImage.Information)!=MessageBoxResult.Yes)return;
     var assets=data?["assets"]?.AsArray();
     var asset=assets?.FirstOrDefault(x=>x?["name"]?.GetValue<string>()=="ConsoleUARTPro-Setup.exe");
     var digest=asset?["digest"]?.GetValue<string>()??"";
     if(!System.Text.RegularExpressions.Regex.IsMatch(digest,@"^sha256:[a-fA-F0-9]{64}$"))throw new IOException("Release does not provide a valid SHA-256 digest.");
     var url="https://github.com/Brcak/ConsoleUARTPro/releases/download/"+Uri.EscapeDataString(tag)+"/ConsoleUARTPro-Setup.exe";
     var folder=Path.Combine(Path.GetTempPath(),"ConsoleUARTPro-update-"+Guid.NewGuid().ToString("N"));
     Directory.CreateDirectory(folder);
     var installer=Path.Combine(folder,"ConsoleUARTPro-Setup.exe");
     bool launched=false;
     try{
       using var client=new HttpClient{Timeout=TimeSpan.FromMinutes(10)};
       using var download=await client.GetAsync(url,HttpCompletionOption.ResponseHeadersRead);
       download.EnsureSuccessStatusCode();
       long total=download.Content.Headers.ContentLength??0, received=0;
       const long limit=300L*1024*1024;
       if(total>limit)throw new IOException("Installer exceeds download limit.");
       using var timeout=new System.Threading.CancellationTokenSource(TimeSpan.FromMinutes(10));
       await using(var input=await download.Content.ReadAsStreamAsync(timeout.Token))
       await using(var output=new FileStream(installer,FileMode.CreateNew,FileAccess.Write,FileShare.None,65536,true)){
         var buffer=new byte[65536];int count;
         while((count=await input.ReadAsync(buffer.AsMemory(),timeout.Token))>0){
           received+=count;if(received>limit)throw new IOException("Installer exceeds download limit.");
           await output.WriteAsync(buffer.AsMemory(0,count),timeout.Token);
           UpdateCheckStatus.Text=total>0?$"Downloading update: {received*100/total}%":$"Downloading update: {received/1048576.0:F1} MB";
         }
       }
       string hash;
       await using(var file=File.OpenRead(installer)){hash=Convert.ToHexString(await System.Security.Cryptography.SHA256.HashDataAsync(file));}
       if(!string.Equals(hash,digest.Substring(7),StringComparison.OrdinalIgnoreCase))throw new IOException("Installer checksum mismatch.");
       UpdateCheckStatus.Text="Download verified. Ready to install.";
       if(!IsLoaded||serial?.IsOpen==true){UpdateCheckStatus.Text="Installation deferred: disconnect UART and check again.";return;}
       if(MessageBox.Show("Checksum verified. The installer is unsigned. Save any important logs before continuing. Install now and close Console UART Pro?","Install update",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
       Process.Start(new ProcessStartInfo(installer){UseShellExecute=true});
       launched=true;Close();
     }finally{if(!launched){try{Directory.Delete(folder,true);}catch(IOException){}catch(UnauthorizedAccessException){}}}
   }catch(Exception ex){UpdateCheckStatus.Text="Update check failed: "+ex.Message;}
   finally{checkingUpdates=false;}
 }
 void OpenReleases_Click(object sender,RoutedEventArgs e) { Process.Start(new ProcessStartInfo("https://github.com/Brcak/ConsoleUARTPro/releases"){UseShellExecute=true}); }
 
 void OpenLog_Click(object sender,RoutedEventArgs e) {
   var dialog=new OpenFileDialog{Filter="Text logs|*.txt;*.log|All files|*.*"};
   if(dialog.ShowDialog()!=true)return;
   try { StopSerial(); capturePath=null; Log.Text=File.ReadAllText(dialog.FileName); Status.Text="Opened log: "+Path.GetFileName(dialog.FileName); MainTabs.SelectedIndex=0; }
   catch(Exception ex) when(ex is IOException or UnauthorizedAccessException) { MessageBox.Show(ex.Message,"Open log failed",MessageBoxButton.OK,MessageBoxImage.Error); }
 }
 void CopyLog_Click(object sender,RoutedEventArgs e) {
   if(!string.IsNullOrEmpty(Log.SelectedText)) Clipboard.SetText(Log.SelectedText);
   else if(!string.IsNullOrEmpty(Log.Text)) Clipboard.SetText(Log.Text);
 }
 void ClearLog_Click(object sender,RoutedEventArgs e) {
   if(string.IsNullOrEmpty(Log.Text))return;
   if(MessageBox.Show("Clear the current UART log? Save it first if needed.","Clear log",MessageBoxButton.YesNo,MessageBoxImage.Warning)==MessageBoxResult.Yes){FlushLog();Log.Clear();}
 }
 void Exit_Click(object sender,RoutedEventArgs e) => Close();
 void SettingsMenu_Click(object sender,RoutedEventArgs e) => MainTabs.SelectedIndex=1;
 void AboutMenu_Click(object sender,RoutedEventArgs e) => MainTabs.SelectedIndex=2;
 void CheckUpdatesMenu_Click(object sender,RoutedEventArgs e) { MainTabs.SelectedIndex=2; CheckUpdates_Click(sender,e); }
 void OpenProject_Click(object sender,RoutedEventArgs e) { Process.Start(new ProcessStartInfo("https://github.com/Brcak/ConsoleUARTPro"){UseShellExecute=true}); }
 void WiringGuide_Click(object sender,RoutedEventArgs e) { new WiringGuide{Owner=this}.ShowDialog(); }
 void StickTester_Click(object sender,RoutedEventArgs e) { new StickTester{Owner=this}.ShowDialog(); }
 record Prefs(int Mode,bool Database,bool Pico,bool Esp,bool Pi,bool Boardview,bool Thermal,bool Logic); }