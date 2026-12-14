using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Foxhound
{
	// Registered messages from the title select an account page. Its WebView2 controller belongs to the title HWND.
	internal partial class MainForm
	{
		private static readonly int OpenPageMessage = PageNative.RegisterWindowMessage("BrokestarOpenPage");

		private GamePage gamePage;
		private bool IsDriftLab { get { return Store.LocalLab && mpServer == "127.0.0.1:17788"; } }

		protected override void WndProc(ref Message m)
		{
			if (OpenPageMessage != 0 && m.Msg == OpenPageMessage)
			{
				int page = (int)m.WParam.ToInt64(), pid = (int)m.LParam.ToInt64();
				BeginInvoke((Action)delegate { OpenGamePage(page, pid); });
				return;
			}
			base.WndProc(ref m);
		}

		private void OpenGamePage(int page, int pid)
		{
			if (page < 1 || page > 6 || game == null || game.HasExited || mpTicketFile == null) return;
			if (page != 4 && page != 6 && (!mpOfficial || IsDriftLab)) return;
			if (page == 5 && AccountToken().Length == 0) return;
			IntPtr window = PageNative.MainWindowOf(pid);
			if (window == IntPtr.Zero || PageNative.IsIconic(window)) return;
			if (gamePage != null && gamePage.Window == window)
			{
				if (gamePage.Joining) {
					if (page == 5) gamePage.DeferPreload(pid);
					return;
				}
				if (page == 6 && gamePage.visible) return;
				if (page == 5 || (page != 4 && page != 6 && gamePage.Reopen(page))) return;
			}
			if (!PageNative.FromLaunch(pid, game.Id)) return;
			if (gamePage != null) gamePage.Dispose();
			gamePage = new GamePage(this, window, page);
			gamePage.Open();
		}

		// The WebView2 controller is born under the title HWND. There is no Form to
		// reparent, activate or leave parked when the game recreates its window.
		private sealed class GamePage : IDisposable
		{
			private readonly MainForm owner;
			internal readonly IntPtr Window;
			internal readonly bool Joining;
			private readonly string destination;
			private readonly string sessionFile, sessionAccount;
			private readonly Timer follow = new Timer();
			private CoreWebView2Controller controller;
			private CoreWebView2Environment env;
			private bool raised, raiseSaid;
			private DateTime nextRaise;
			private bool disposed, login, gReleased, wanted, ready, shopLoadFailed;
			internal bool visible;
			private readonly bool panel;
			private string panelNonce;
			private DateTime panelExpiry;
			private bool panelReady;
			private readonly System.Collections.Generic.List<string> panelEvents = new System.Collections.Generic.List<string>();
			private long panelSecond;
			private int panelSent;
			private bool waitForRelease;
			private long closedAt;
			private Rectangle bounds;

			internal GamePage(MainForm owner, IntPtr window, int page)
			{
				this.owner = owner;
				Window = window;
				Joining = page == 4;
				panel = page == 6;
				sessionFile = owner.mpTicketFile;
				sessionAccount = panel ? "" : owner.AccountToken();
				wanted = page != 5;
				login = !panel && (Joining || owner.AccountToken().Length == 0);
				destination = Destination(page);
				gReleased = !PageNative.GDown();
				follow.Interval = 40;
				follow.Tick += delegate { RefreshPage(); };
			}

			private static string Destination(int page)
			{
				return page == 2 ? "shop.html#account" : page == 3 ? "shop.html#garage" : "shop.html";
			}

			internal bool Reopen(int page)
			{
				if (panel || disposed || destination != Destination(page) || sessionFile != owner.mpTicketFile || sessionAccount != owner.AccountToken()) return false;
				if (closedAt != 0 && Stopwatch.GetTimestamp()-closedAt < Stopwatch.Frequency/5) return true;
				// Don't reuse a failed preload or a dismissed error page. OpenGamePage starts a fresh request.
				if (shopLoadFailed && !visible) return false;
				// The game asks only while the page does not hold the input: a second G before the page could show
				// takes the open back.
				if (wanted) { if (!visible) wanted = false; return true; }
				gReleased = !PageNative.GDown();
				wanted = true;
				ShowReady();
				return true;
			}

			private void ShowReady()
			{
				if (disposed || !wanted || (!ready && !shopLoadFailed) || visible || controller == null) return;
				Place();
				PageNative.Capture(Window, owner.Handle);
				waitForRelease = false;
				if (!panel && !login) PageNative.MarkShop(Window, owner.Handle);
				controller.IsVisible = true;
				visible = true;
				if (PageNative.IsForeground(Window)) controller.MoveFocus(CoreWebView2MoveFocusReason.Programmatic);
				if (!panel) Header();
			}

			internal async void Open()
			{
				try
				{
					// Chromium's own occlusion check takes a child of a full-screen game's window for covered and throttles its
					// frames, and backgrounds a renderer it thinks unseen: the G menu lagged with the blur gone (2026-12-08).
					var options = new CoreWebView2EnvironmentOptions("--disable-features=CalculateNativeWinOcclusion "
						+ "--disable-renderer-backgrounding --disable-backgrounding-occluded-windows --disable-background-timer-throttling");
					env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Store.Dir, panel ? "resource-webview" : "game-webview"), options);
					if (disposed || !PageNative.IsWindow(Window)) { Dispose(); return; }
					var c = await env.CreateCoreWebView2ControllerAsync(Window);
					if (disposed || !PageNative.IsWindow(Window)) { c.Close(); Dispose(); return; }
					controller = c;
					c.IsVisible = false;
					var core = c.CoreWebView2;
					core.Settings.AreDefaultContextMenusEnabled = false;
					core.Settings.IsZoomControlEnabled = false;
					core.Settings.IsStatusBarEnabled = false;
					core.Settings.IsSwipeNavigationEnabled = false;
					if (panel) { OpenPanel(core); return; }
					core.SetVirtualHostNameToFolderMapping(new Uri(LibraryIndex).Host, Path.Combine(owner.here, "library"), CoreWebView2HostResourceAccessKind.DenyCors);
					core.NavigationStarting += (s,e) => { if (!IsAccountPage(e.Uri)) e.Cancel = true; };
					core.NewWindowRequested += (s,e) => { e.Handled = true; };
					core.NavigationCompleted += async (s,e) => {
						if (disposed) return;
						if (!e.IsSuccess) { Failed(new InvalidOperationException("account page " + e.WebErrorStatus)); return; }
						if (!IsAccountPage(core.Source)) return;
						try {
							// A 401 or sign-out can also take a running shop to the login page.
							if (!login && new Uri(core.Source).AbsolutePath.EndsWith("/auth.html",StringComparison.Ordinal)) {
								login = true;
								if (visible) { PageNative.ClearShop(Window); Place(); }
								c.DefaultBackgroundColor = Color.FromArgb(14,15,17);
							}
							// Older installed shop pages finish rendering during navigation.
							if (login || await core.ExecuteScriptAsync("typeof startShop !== 'function'")=="true") {
								if (!disposed) { ready = true; ShowReady(); }
							}
						} catch (COMException ex) { Failed(ex); } catch (InvalidOperationException ex) { Failed(ex); }
					};
					core.WebMessageReceived += (s,e) => {
						if (!disposed && IsAccountPage(e.Source)) {
							try { OnMessage(e.TryGetWebMessageAsString()); } catch (COMException ex) { Failed(ex); }
						}
					};
					// Over the game the stage's full-screen backdrop blur has nothing to blur (the page is transparent) but costs a
					// full-screen pass on every repaint, on the GPU the game is using: the G menu lagged (2026-12-08). Off in game.
					await core.AddScriptToExecuteOnDocumentCreatedAsync(@"if (/shop\.html$/.test(location.pathname)) {
							document.addEventListener('DOMContentLoaded', function () {
								var style = document.createElement('style');
								style.textContent = 'html,#stage{background:transparent!important}body{background:rgba(11,11,13,.82)!important}#stage::before{display:none!important;backdrop-filter:none!important}';
								document.head.appendChild(style);
							});
						}");
					// How smooth the page is in game: frames, the longest gap between two and the frames over 50 ms in each
					// 5 s it is shown and drawing (the launcher's log, "game page perf:").
					await core.AddScriptToExecuteOnDocumentCreatedAsync(@"if (/shop\.html$/.test(location.pathname)) {
						let n=0, worst=0, slow=0, last=0, since=performance.now();
						const tick=t=>{ if(last){ const d=t-last; n++; if(d>worst) worst=d; if(d>50) slow++; } last=t;
							if(t-since>=5000){ if(n>10 && document.visibilityState==='visible') chrome.webview.postMessage('perf: '+Math.round(n*1000/(t-since))+' fps, longest '+Math.round(worst)+' ms, '+slow+' over 50 ms');
								n=0; worst=0; slow=0; since=t; }
							requestAnimationFrame(tick); };
						requestAnimationFrame(tick);
						addEventListener('visibilitychange',()=>{ last=0; n=0; worst=0; slow=0; since=performance.now(); });
					}");
					await core.AddScriptToExecuteOnDocumentCreatedAsync(@"{
						const auth=/auth\.html$/.test(location.pathname) && !/ingame=1/.test(location.search);
						const close=(e,msg)=>{e.stopImmediatePropagation(); e.preventDefault(); chrome.webview.postMessage(msg);};
						const back=()=>document.querySelector('#v-code.on,#v-forgot.on');
						// Optional sign-in has no splash to go back to. Leave nested recovery and verification alone.
						if (auth) addEventListener('click',e=>{
							if (e.target.closest('#leave') && !back()) close(e,'acct-close');
						},true);
						if (auth || /shop\.html$/.test(location.pathname)) addEventListener('keydown', e => {
							if (e.repeat || e.isComposing || document.querySelector('dialog[open]')) return;
							const g=e.code==='KeyG' && !e.ctrlKey && !e.altKey && !e.metaKey && !e.target.closest('input,textarea,select,[contenteditable=true]');
							if (g || (e.key==='Escape' && !document.querySelector('.modal.on') && !(auth && back())))
								close(e,g?'menu-g':'acct-close');
						},true);
					}");
					await core.AddScriptToExecuteOnDocumentCreatedAsync(@"if (/auth\.html$/.test(location.pathname) && !/ingame=1/.test(location.search)) {
						document.addEventListener('DOMContentLoaded', () => {
							const style=document.createElement('style');
							style.textContent='#stage{width:640px!important;transform:translate(-50%,-50%) scale(var(--panel-scale))!important}.brand,.press{display:none!important}';
							document.head.appendChild(style);
							const fit=()=>document.documentElement.style.setProperty('--panel-scale', Math.min(innerWidth/640,innerHeight/1080));
							fit(); addEventListener('resize',fit);
						});
					}");
					if (disposed) return;
					Place();
					c.DefaultBackgroundColor = login ? Color.FromArgb(14,15,17) : Color.Transparent;
					core.Navigate(owner.AccountUrl(login ? (Joining ? "auth.html?ingame=1" : "auth.html#login") : destination));
					follow.Start();
				}
				catch (COMException ex) { Failed(ex); }
				catch (Exception ex) { Failed(ex); }
			}

			// A resource never shares a document, profile, host mapping or message handler with Accounts.
			private void OpenPanel(CoreWebView2 core)
			{
				string file = Path.ChangeExtension(sessionFile,"panel");
				if (!File.Exists(file) || new FileInfo(file).Length > 131100) { Dispose(); return; }
				string packet = File.ReadAllText(file);
				if (packet.Length < 17 || packet[16] != '\n') { Dispose(); return; }
				panelNonce = packet.Substring(0,16);
				if (!System.Text.RegularExpressions.Regex.IsMatch(panelNonce, @"\A[0-9a-f]{16}\z")) {
					panelNonce = null;
					Dispose();
					return;
				}
				panelExpiry = DateTime.UtcNow.AddSeconds(120);
				core.Settings.AreHostObjectsAllowed = false;
				core.Settings.AreDevToolsEnabled = false;
				core.Settings.AreDefaultScriptDialogsEnabled = false;
				core.Settings.AreBrowserAcceleratorKeysEnabled = false;
				core.PermissionRequested += (s,e) => { e.State = CoreWebView2PermissionState.Deny; };
				core.NewWindowRequested += (s,e) => { e.Handled = true; };
				core.DownloadStarting += (s,e) => { e.Cancel = true; };
				// NavigateToString reports a data URI at NavigationStarting, then about:blank
				// as the document/message origin. Only the exact initial document is allowed.
				string document = PanelDocument(packet.Substring(17));
				string initial = "data:text/html;charset=utf-8;base64," + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(document));
				bool first = true;
				core.NavigationStarting += (s,e) => {
					e.Cancel = !first || (e.Uri != "about:blank" && e.Uri != initial);
					first = false;
				};
				core.FrameNavigationStarting += (s,e) => { e.Cancel = e.Uri != "about:srcdoc" && e.Uri != "about:blank"; };
				core.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
				core.WebResourceRequested += (s,e) => {
					if (!disposed && !e.Request.Uri.StartsWith("about:",StringComparison.Ordinal))
						e.Response = env.CreateWebResourceResponse(null,403,"Blocked","");
				};
				core.WebMessageReceived += (s,e) => {
					if (disposed || e.Source != "about:blank") return;
					try {
						string text = e.TryGetWebMessageAsString();
						if (text == null || text.Length == 0 || text.Length > 4162) return;
						if (text[0] == 'C' && text.Length <= 1025) {
							FinishPanel(text.Substring(1));
							Dispose();
						} else if (text == "R" && !panelReady) {
							panelReady = true;
							panelEvents.Add(text);
						} else if (panelReady && panelEvents.Count < 16 && PanelMessage(text)) {
							long sec = Stopwatch.GetTimestamp() / Stopwatch.Frequency;
							if (sec != panelSecond) { panelSecond = sec; panelSent = 0; }
							if (++panelSent <= 60) panelEvents.Add(text);
						}
					} catch (COMException) { Dispose(); }
				};
				core.NavigationCompleted += (s,e) => {
					if (disposed) return;
					if (!e.IsSuccess) { Dispose(); return; }
					ready = true;
					ShowReady();
				};
				Place();
				controller.DefaultBackgroundColor = Color.Transparent;
				core.NavigateToString(document);
				follow.Start();
			}

			private static bool PanelMessage(string text)
			{
				if (text.Length < 3 || text.Length > 4162 || text[0] != 'M' || text.IndexOf('\0') >= 0) return false;
				int split = text.IndexOf('\n');
				return split >= 2 && split <= 65
					&& System.Text.RegularExpressions.Regex.IsMatch(text.Substring(1, split-1), @"\A[A-Za-z0-9_.:-]+\z")
					&& System.Text.Encoding.UTF8.GetByteCount(text.Substring(split + 1)) <= 4096;
			}

			// A new panel may have taken the same game ticket since the last timer tick.
			private bool CurrentPanel()
			{
				if (panelNonce == null || sessionFile != owner.mpTicketFile) return false;
				try {
					using (var file = new FileStream(Path.ChangeExtension(sessionFile,"panel"), FileMode.Open,
						FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) {
						byte[] header = new byte[17];
						return file.Read(header,0,17) == 17 && System.Text.Encoding.ASCII.GetString(header) == panelNonce + "\n";
					}
				} catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; }
			}

			private string Mailbox(string channel)
			{
				return Path.ChangeExtension(sessionFile, "nui-" + panelNonce + "-" + channel);
			}

			private void FlushEvents(string channel)
			{
				if (panelEvents.Count == 0) return;
				string file = Mailbox(channel);
				if (File.Exists(file)) return;
				File.WriteAllText(file + ".part", string.Join("\0",panelEvents));
				File.Move(file + ".part",file);
				panelEvents.Clear();
			}

			private void PumpPanel()
			{
				if (!panelReady || !ready || disposed) return;
				try {
					FlushEvents("from");
					string file = Mailbox("to");
					if (!File.Exists(file)) return;
					if (new FileInfo(file).Length > 71000) { Dispose(); return; }
					string batch = File.ReadAllText(file);
					File.Delete(file);
					int count = 0;
					foreach (string item in batch.Split('\0')) {
						if (++count > 17) break;
						if (item == "C") { Dispose(); return; }
						if (PanelMessage(item)) controller.CoreWebView2.PostWebMessageAsString(item);
					}
				} catch (IOException) { } catch (UnauthorizedAccessException) { Dispose(); }
			}

			private void FinishPanel(string text)
			{
				if (!CurrentPanel()) { panelNonce = null; return; }
				string answer = Path.ChangeExtension(sessionFile,"answer");
				try {
					// Before publishing the close callback, flush anything queued
					// since the preceding tick, even if "from" has not been read.
					FlushEvents("last");
					File.WriteAllText(answer + ".part",panelNonce + "\n" + text);
					File.Move(answer + ".part",answer);
				} catch (IOException) { } catch (UnauthorizedAccessException) { }
				panelNonce = null;
			}

			internal static string PanelDocument(string html)
			{
				const string policy = "<meta http-equiv=\"Content-Security-Policy\" content=\"default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; img-src data:; font-src data:; base-uri 'none'; form-action 'none'; frame-src 'none'\">";
				const string api = @"<script>(()=>{
const listeners=new Map(), enc=new TextEncoder(), valid=t=>typeof t==='string'&&/^[A-Za-z0-9_.:-]{1,64}$/.test(t);
let closed=false, ready=false, pending=[];
function post(s){parent.postMessage(s,'*')}
window.Brokestar=Object.freeze({
  on(topic,fn){
    if(!valid(topic)||typeof fn!=='function')throw new TypeError('Invalid panel subscription');
    let set=listeners.get(topic);if(!set)listeners.set(topic,set=new Set());
    set.add(fn);return ()=>{set.delete(fn);if(!set.size&&listeners.get(topic)===set)listeners.delete(topic)};
  },
  send(topic,text){
    if(closed||!valid(topic)||typeof text!=='string'||text.length>4096||text.includes('\0')||enc.encode(text).length>4096)return false;
    const packet='M'+topic+'\n'+text;
    if(ready)post(packet);else if(pending.length<15)pending.push(packet);else return false;
    return true;
  },
  close(value){if(!closed){closed=true;post('C'+String(value??'').slice(0,1024))}}
});
addEventListener('DOMContentLoaded',()=>{
  if(closed)return;ready=true;post('R');pending.forEach(post);pending=[];
},{once:true});
addEventListener('message',e=>{
  if(closed||e.source!==parent||typeof e.data!=='string'||e.data[0]!=='M')return;
  const i=e.data.indexOf('\n'), topic=e.data.slice(1,i), value=e.data.slice(i+1);
  if(i<2||!valid(topic))return;
  for(const fn of [...(listeners.get(topic)||[])]){try{fn(value)}catch(error){console.error(error)}}
});
addEventListener('keydown',e=>{if(e.key==='Escape')Brokestar.close()});
})()</script>";
				const string host = @"<script>(()=>{
let second=0, sent=0, ready=false, closed=false;
addEventListener('message',e=>{
  if(closed||!frames[0]||e.source!==frames[0]||typeof e.data!=='string')return;
  const s=e.data;
  if(s[0]==='C'&&s.length<=1025)closed=true;
  else if(s==='R'&&!ready)ready=true;
  else if(ready&&s[0]==='M'&&s.length<=4162&&!s.includes('\0')){
    const now=Math.floor(performance.now()/1000);
    if(now!==second){second=now;sent=0}
    if(++sent>60)return;
  }else return;
  chrome.webview.postMessage(s);
});
chrome.webview.addEventListener('message',e=>{
  if(ready&&!closed&&frames[0]&&typeof e.data==='string'&&e.data[0]==='M'&&e.data.length<=4162)
    frames[0].postMessage(e.data,'*');
});
})()</script>";
				return "<!doctype html><style>body{margin:0}iframe{position:fixed;inset:0;width:100%;height:100%;border:0}</style>"
					+ host
					+ "<iframe sandbox=\"allow-scripts\" srcdoc=\"" + System.Net.WebUtility.HtmlEncode(policy + api + html) + "\"></iframe>";
			}

			private void Place()
			{
				Rectangle area;
				if (!PageNative.ClientOnScreen(Window, out area) || area.Width < 1 || area.Height < 1) return;
				int w = login && !Joining ? Math.Max(1,(int)Math.Round(640 * Math.Min(area.Width/1920.0,area.Height/1080.0))) : area.Width;
				var next = new Rectangle(area.Width - w,0,w,area.Height);
				if (next != bounds) { controller.Bounds = next; bounds = next; }
			}

			private void RefreshPage()
			{
				if (disposed || !PageNative.IsWindow(Window)) { Dispose(); return; }
				try {
					if (!PageNative.GDown()) gReleased = true;
					if (waitForRelease && !PageNative.CloseKeyDown()) {
						waitForRelease = false;
						if (login) { Dispose(); return; }
						PageNative.Release(Window);
					}
					Place();
					Prioritize(visible);
					// Activating the game (Alt+Tab back) gives its own window the focus: the keys (G, Esc, typing) belong
					// to the page while it shows, so the focus goes back into it.
					if (visible && PageNative.IsForeground(Window) && PageNative.FocusOf(Window) == Window)
						controller.MoveFocus(CoreWebView2MoveFocusReason.Programmatic);
					if (panel) {
						if (DateTime.UtcNow > panelExpiry || !CurrentPanel()
							|| (PageNative.IsForeground(Window) && PageNative.EscapeDown())) Dispose();
						else PumpPanel();
					}
					else if (Joining) CheckJoin();
					else if (visible && DateTime.UtcNow >= nextHeader) Header();
				} catch (COMException ex) { Failed(ex); }
			}

			// The game runs above normal (launcher's priority option, its title threads at 10-15): the page's processes at
			// normal (Chromium even puts a renderer at idle) get the cores late and the case reel and every transition
			// stutter under load. While the page shows: one class above the game's, and the GPU process's queue above
			// normal; back to normal when it hides. Again every second: Chromium sets its renderers' class itself.
			private void Prioritize(bool on)
			{
				if (env == null || (on == raised && (!on || DateTime.UtcNow < nextRaise))) return;
				raised = on;
				nextRaise = DateTime.UtcNow.AddSeconds(1);
				ProcessPriorityClass cls = ProcessPriorityClass.Normal;
				if (on) {
					ProcessPriorityClass game = ProcessPriorityClass.Normal;
					try { using (Process p = Process.GetProcessById(PageNative.ProcessOf(Window))) game = p.PriorityClass; }
					catch (Exception) { }
					cls = game == ProcessPriorityClass.Normal || game == ProcessPriorityClass.BelowNormal || game == ProcessPriorityClass.Idle
						? ProcessPriorityClass.AboveNormal : ProcessPriorityClass.High;
				}
				var done = new System.Collections.Generic.List<string>();
				try {
					foreach (CoreWebView2ProcessInfo info in env.GetProcessInfos()) {
						if (info.Kind != CoreWebView2ProcessKind.Browser && info.Kind != CoreWebView2ProcessKind.Renderer
							&& info.Kind != CoreWebView2ProcessKind.Gpu) continue;
						try {
							using (Process p = Process.GetProcessById(info.ProcessId)) {
								if (p.PriorityClass != cls) p.PriorityClass = cls;
								string gpu = "";
								// 12-08: above normal still left the page at 49-69 fps with 90-146 ms stalls over the game; high now.
								if (info.Kind == CoreWebView2ProcessKind.Gpu)
									gpu = " (GPU queue status " + PageNative.GpuPriority(p.Handle, on ? PageNative.GpuHigh : PageNative.GpuNormal).ToString("x") + ")";
								done.Add(info.Kind + " " + info.ProcessId + gpu);
							}
						} catch (Exception) { }
					}
				} catch (COMException) { } catch (InvalidOperationException) { }
				if (on && !raiseSaid && done.Count > 0) {
					raiseSaid = true;
					Updater.Log("game page: " + cls + " for " + string.Join(", ", done.ToArray()));
				}
			}

			private DateTime nextHeader;
			private int preloadPid;
			internal void DeferPreload(int pid) { preloadPid = pid; }
			private string joinResult;
			private bool waitingForSpawn, restartOffered;
			private DateTime nextJoinCheck, joinDeadline;

			private void TicketSubmitted(string path)
			{
				if (disposed) return;
				joinResult = path;
				nextJoinCheck = DateTime.UtcNow;
				joinDeadline = nextJoinCheck.AddSeconds(25);
				Reply("{\"ingame\":{\"pending\":true}}");
			}

			private void CheckJoin()
			{
				DateTime now = DateTime.UtcNow;
				if (now < nextJoinCheck || (joinResult == null && !waitingForSpawn)) return;
				nextJoinCheck = now.AddMilliseconds(150);
				if (waitingForSpawn) {
					if (File.Exists(Path.ChangeExtension(sessionFile, "spawned"))) {
						Finish();
						if (preloadPid != 0) owner.OpenGamePage(5, preloadPid);
						return;
					}
					if (now < joinDeadline || restartOffered) return;
					restartOffered = true;
					Reply("{\"ingame\":{\"pending\":true,\"world\":\"delayed\"}}");
					return;
				}
				try {
					if (File.Exists(joinResult)) {
						string result = File.ReadAllText(joinResult);
						if (result == "ok") {
							joinResult = null;
							waitingForSpawn = true;
							joinDeadline = now.AddMinutes(1);
							Reply("{\"ingame\":{\"pending\":true,\"world\":\"loading\"}}");
							return;
						}
						if (result.StartsWith("rejected\n", StringComparison.Ordinal)) {
							joinResult = null;
							Reply(owner.json.Serialize(new { ingame = new { status = 403, body = new { message = result.Substring(9) } } }));
							return;
						}
					}
				} catch (IOException) { }
				if (now >= joinDeadline) {
					joinResult = null;
					Reply("{\"ingame\":{\"status\":504}}");
				}
			}
			private void Header()
			{
				nextHeader = DateTime.UtcNow.AddMilliseconds(500);
				object header = null;
				try {
					string[] lines = File.ReadAllLines(Path.ChangeExtension(owner.mpTicketFile,"online"));
					int count,max;
					if (lines.Length == 3 && int.TryParse(lines[1],out count) && int.TryParse(lines[2],out max))
						header = new { name=lines[0],count=count,max=max };
				} catch (IOException) { }
				// Before the game's welcome (the login page over the loading world) the game has no header yet: the
				// server list's row of the server being joined, its players and slots refreshed now and then.
				if (header == null) header = owner.ListedHeader();
				Reply(owner.json.Serialize(new {sessionHeader=header}));
			}

			private void Reply(string json)
			{
				if (disposed || controller == null) return;
				try { controller.CoreWebView2.PostWebMessageAsJson(json); }
				catch (COMException ex) { Failed(ex); }
			}

			private void OnMessage(string text)
			{
				if (text == null) return;
				if (text=="shop-ready" && !login) { shopLoadFailed=false; ready=true; ShowReady(); }
				else if (!login && text.StartsWith("shop-load-failed:", StringComparison.Ordinal)) {
					// Only log the stage and a status or error class. Never log a URL, response body or stack.
					if (text.Length < 64 && System.Text.RegularExpressions.Regex.IsMatch(text,
						@"\Ashop-load-failed:(catalog|profile|prepare|render):(0|[1-5][0-9]{2}|invalid|timeout|script|TypeError|ReferenceError|RangeError)\z"))
						Updater.Log("game page: " + text);
					shopLoadFailed=true; ready=false; ShowReady();
				}
				else if (text.StartsWith("perf:",StringComparison.Ordinal)) Updater.Log("game page " + text);
				else if (text.StartsWith("acct:",StringComparison.Ordinal)) owner.AccountMessage(text, Reply);
				else if (text == "acct-restart-entry" && Joining && waitingForSpawn && restartOffered
					&& owner.gamePage == this && owner.mpTicketFile == sessionFile
					&& !File.Exists(Path.ChangeExtension(sessionFile, "spawned"))) {
					restartOffered = false;
					// WebView2 must finish delivering this event before its controller is closed.
					owner.BeginInvoke((Action)delegate {
						if (disposed || owner.gamePage != this || owner.mpTicketFile != sessionFile
							|| File.Exists(Path.ChangeExtension(sessionFile, "spawned"))) return;
						Dispose();
						owner.RestartGame();
					});
				}
				else if (Joining && !waitingForSpawn && joinResult == null && (text=="acct-ingame" || text=="acct-play")) owner.IngameTicket(Reply, TicketSubmitted);
				// «Играть» on the login: the page asked for; also after a logout and a new login inside the shop.
				else if (!Joining && text=="acct-play") {
					login=false; ready=false; visible=false; controller.IsVisible=false;
					Place(); controller.DefaultBackgroundColor=Color.Transparent;
					controller.CoreWebView2.Navigate(owner.AccountUrl(destination));
				}
				else if (!Joining && visible && (text=="acct-close" || text=="acct-back" || (text=="menu-g" && gReleased))) {
					if (login) owner.BeginInvoke((Action)Finish);
					else Finish();
				}
				else if (text=="session-header") Header();
			}

			private void Finish()
			{
				if (disposed) return;
				if (Joining) Dispose();
				else {
					closedAt=Stopwatch.GetTimestamp();
					wanted=false; visible=false; controller.IsVisible=false;
					PageNative.ClearShop(Window);
					waitForRelease=PageNative.CloseKeyDown();
					if (login) {
						if (!waitForRelease) Dispose();
					} else {
						if (!waitForRelease) PageNative.Release(Window);
						Reply("{\"shopClosed\":true}");
					}
				}
				if (PageNative.IsWindow(Window) && PageNative.IsForeground(Window)) PageNative.SetForegroundWindow(Window);
			}

			private void Failed(Exception ex)
			{
				if (!disposed) Updater.Log("game page: " + ex.GetType().Name + " " + ex.HResult.ToString("X8") + " " + ex.Message);
				Dispose();
			}

			public void Dispose()
			{
				if (disposed) return;
				disposed=true;
				if (panel) FinishPanel("");
				if (PageNative.IsWindow(Window)) PageNative.Release(Window);
				if (!login && PageNative.IsWindow(Window)) PageNative.ClearShop(Window);
				if (owner.gamePage == this) owner.gamePage=null;
				follow.Dispose();
				if (raised) { try { Prioritize(false); } catch (Exception) { } }
				if (controller != null) {
					try { controller.Close(); } catch (COMException) { } catch (InvalidOperationException) { }
					controller=null;
				}
			}
		}
	}

	internal static class PageNative
	{
		[DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "SetPropW", ExactSpelling = true)]
		private static extern bool SetProp(IntPtr hwnd, string key, IntPtr value);
		[DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "RemovePropW", ExactSpelling = true)]
		private static extern IntPtr RemoveProp(IntPtr hwnd, string key);
		internal static void MarkShop(IntPtr game, IntPtr launcher) { SetProp(game, "BrokestarShopOpen", launcher); }
		internal static void ClearShop(IntPtr game) { RemoveProp(game, "BrokestarShopOpen"); }
		internal static void Capture(IntPtr game, IntPtr owner) { SetProp(game, "BrokestarPageInput", owner); }
		internal static void Release(IntPtr game) { RemoveProp(game, "BrokestarPageInput"); }
		[DllImport("user32.dll")] private static extern short GetAsyncKeyState(int code);
		internal static bool GDown() { return GetAsyncKeyState(0x47) < 0; }
		internal static bool EscapeDown() { return GetAsyncKeyState(0x1B) < 0; }
		internal static bool CloseKeyDown() { return GDown() || GetAsyncKeyState(0x1B) < 0 || GetAsyncKeyState(0x01) < 0; }
		private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

		// Darner play owns a second process which hosts the actual game window.
		internal const int GpuNormal = 2, GpuAboveNormal = 3, GpuHigh = 4;
		[DllImport("gdi32.dll")] private static extern int D3DKMTSetProcessSchedulingPriorityClass(IntPtr process, int priority);

		// The GPU scheduler's class of a process (D3DKMT_SCHEDULINGPRIORITYCLASS); a failure leaves it.
		internal static int GpuPriority(IntPtr process, int priority)
		{
			try { return D3DKMTSetProcessSchedulingPriorityClass(process, priority); } catch (EntryPointNotFoundException) { return -1; }
		}

		internal static int ProcessOf(IntPtr hwnd)
		{
			uint pid;
			GetWindowThreadProcessId(hwnd, out pid);
			return (int)pid;
		}

		internal static bool FromLaunch(int pid, int root)
		{
			try
			{
				for (int depth = 0; pid > 0 && depth < 8; depth++)
				{
					if (pid == root) return true;
					using (ManagementObject p = new ManagementObject("Win32_Process.Handle='" + pid + "'"))
						pid = Convert.ToInt32(p["ParentProcessId"]);
				}
			}
			catch (ManagementException) { }
			catch (UnauthorizedAccessException) { }
			return false;
		}

		[StructLayout(LayoutKind.Sequential)]
		private struct RECT
		{
			public int Left;
			public int Top;
			public int Right;
			public int Bottom;
		}

		[StructLayout(LayoutKind.Sequential)]
		private struct POINT
		{
			public int X;
			public int Y;
		}

		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		public static extern int RegisterWindowMessage(string name);

		[DllImport("user32.dll")]
		public static extern bool IsWindow(IntPtr hwnd);


		[DllImport("user32.dll")]
		public static extern bool IsIconic(IntPtr hwnd);

		[DllImport("user32.dll")]
		public static extern bool SetForegroundWindow(IntPtr hwnd);

		[DllImport("user32.dll")]
		private static extern bool EnumWindows(EnumWindowsProc proc, IntPtr lParam);

		[DllImport("user32.dll")]
		private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);


		[DllImport("user32.dll")]
		private static extern bool IsWindowVisible(IntPtr hwnd);

		[DllImport("user32.dll")]
		private static extern IntPtr GetWindow(IntPtr hwnd, uint cmd);

		[DllImport("user32.dll")]
		private static extern bool GetClientRect(IntPtr hwnd, out RECT r);

		[DllImport("user32.dll")]
		private static extern bool ClientToScreen(IntPtr hwnd, ref POINT p);

		[DllImport("user32.dll")]
		private static extern IntPtr GetForegroundWindow();


		// The process's main window: the biggest visible unowned top-level one.
		public static IntPtr MainWindowOf(int pid)
		{
			IntPtr best = IntPtr.Zero;
			long bestArea = 0;
			EnumWindows(delegate(IntPtr hwnd, IntPtr unused)
			{
				uint owner;
				GetWindowThreadProcessId(hwnd, out owner);
				RECT r;
				if (owner == (uint)pid && IsWindowVisible(hwnd) && GetWindow(hwnd, 4u) == IntPtr.Zero && GetClientRect(hwnd, out r))
				{
					long area = (long)(r.Right - r.Left) * (r.Bottom - r.Top);
					if (area > bestArea)
					{
						best = hwnd;
						bestArea = area;
					}
				}
				return true;
			}, IntPtr.Zero);
			return best;
		}

		[StructLayout(LayoutKind.Sequential)]
		private struct GUITHREADINFO
		{
			public int cbSize;
			public int flags;
			public IntPtr hwndActive;
			public IntPtr hwndFocus;
			public IntPtr hwndCapture;
			public IntPtr hwndMenuOwner;
			public IntPtr hwndMoveSize;
			public IntPtr hwndCaret;
			public RECT rcCaret;
		}

		[DllImport("user32.dll")]
		private static extern bool GetGUIThreadInfo(uint thread, ref GUITHREADINFO info);

		// The window with the keyboard focus on hwnd's thread (with the page shown: the page's own window, or the game's).
		public static IntPtr FocusOf(IntPtr hwnd)
		{
			uint pid;
			uint thread = GetWindowThreadProcessId(hwnd, out pid);
			GUITHREADINFO info = default(GUITHREADINFO);
			info.cbSize = Marshal.SizeOf(typeof(GUITHREADINFO));
			return thread != 0 && GetGUIThreadInfo(thread, ref info) ? info.hwndFocus : IntPtr.Zero;
		}

		public static bool IsForeground(IntPtr hwnd)
		{
			return hwnd != IntPtr.Zero && GetForegroundWindow() == hwnd;
		}

		public static bool ClientOnScreen(IntPtr hwnd, out Rectangle rect)
		{
			rect = Rectangle.Empty;
			RECT r;
			POINT p = default(POINT);
			if (!GetClientRect(hwnd, out r) || !ClientToScreen(hwnd, ref p))
			{
				return false;
			}
			rect = new Rectangle(p.X, p.Y, r.Right - r.Left, r.Bottom - r.Top);
			return true;
		}

	}
}
