using System;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace OstraCNSetup {
    public sealed class Window : Form {
        const string InstallerName="OstraCN "+Bundle.DisplayVersion;
        readonly Color white=Color.FromArgb(243,244,238), pale=Color.FromArgb(178,201,213);
        readonly Color teal=Color.FromArgb(142,222,216), amber=Color.FromArgb(255,142,59);
        readonly Label state, hint, path;
        readonly Button choose, primary, remove, details;
        readonly ProgressBar bar;
        readonly ToolTip tips = new ToolTip();
        readonly PictureBox art;
        string game, log, action;
        bool busy, installed, repair, interrupted;

        Label Caption(string text, int left, int top, int w, int h, int px, Color color, bool bold) {
            var label=new Label { Text=text, UseMnemonic=false, Bounds=new Rectangle(left,top,w,h),
                Font=new Font("Microsoft YaHei UI",px,bold?FontStyle.Bold:FontStyle.Regular, GraphicsUnit.Pixel),
                ForeColor=color,TextAlign=ContentAlignment.MiddleLeft };
            Controls.Add(label);return label;
        }

        Button MakeButton(string text, int x, int y, int w, int h, bool main) {
            var b=new Button { Text=text, Bounds=new Rectangle(x,y,w,h), FlatStyle=FlatStyle.Flat,
                BackColor=main?amber:Color.FromArgb(32,48,68), ForeColor=main?BackColor:white,
                Cursor=Cursors.Hand,Font=new Font("Microsoft YaHei UI",main?16:14,
                    main?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel) };
            b.FlatAppearance.BorderSize=0;
            b.FlatAppearance.MouseOverBackColor=main?Color.FromArgb(255,168,85):Color.FromArgb(47,69,91);
            Controls.Add(b);return b;
        }

        public Window(string initial) {
            SuspendLayout();
            AutoScaleDimensions=new SizeF(96,96);
            AutoScaleMode=AutoScaleMode.Dpi;
            Text=InstallerName+" · 简体中文汉化";
            Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            BackColor=Color.FromArgb(12,20,34);
            FormBorderStyle=FormBorderStyle.FixedSingle;
            StartPosition=FormStartPosition.CenterScreen;
            MaximizeBox=false;
            ClientSize=new Size(716,336);
            art=new PictureBox {Bounds=new Rectangle(0,0,336,336), SizeMode=PictureBoxSizeMode.Zoom, TabStop=false};
            using(var s=typeof(Window).Assembly.GetManifestResourceStream("Cover.png"))
            using(var image=Image.FromStream(s)) art.Image=new Bitmap(image);
            Controls.Add(art);
            Caption(InstallerName+"   ·   游戏 1.1.0.13",362,19,328,26,14,teal,true);
            state=Caption("",360,51,340,42,25,white,true);
            hint=Caption("",362,99,335,54,15,pale,false);
            Caption("游戏目录",362,158,250,24,13,pale,false);
            path=Caption("",362,185,245,35,14,white,false);
            path.AutoEllipsis=true;
            choose=MakeButton("选择…",613,185,77,35,false);
            bar=new ProgressBar {Bounds=new Rectangle(362,235,328,4), Style=ProgressBarStyle.Marquee,Visible=false};
            Controls.Add(bar);
            primary=MakeButton("",362,256,172,48,true);
            remove=MakeButton("卸载汉化",550,256,140,48,false);
            details=MakeButton("查看详情",550,256,140,48,false);
            choose.Click+=delegate { Pick(); };
            primary.Click+=delegate { if(action=="Choose") Pick(); else if(action=="Close") Close(); else Run(action); };
            remove.Click+=delegate {
                if(MessageBox.Show(this,"确认卸载以下目录的 OstraCN 汉化？\n\n"+game+
                    "\n\n将先核对文件，只移除能确认归属的汉化文件。\n游戏存档和手动修改过的文件将保留。",InstallerName+" · 卸载汉化",MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question, MessageBoxDefaultButton.Button2)==DialogResult.Yes) Run("Uninstall");
            };
            details.Click+=delegate { ShowDetails(); };
            AllowDrop=true;
            DragEnter+=delegate(object sender,DragEventArgs e){
                if(!busy && e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect=DragDropEffects.Copy;
            };
            DragDrop+=delegate(object sender,DragEventArgs e) {
                if (busy) return;
                var paths=e.Data.GetData(DataFormats.FileDrop) as string[];
                if (paths!=null && paths.Length==1) SelectGame(Package.GameFolder(paths[0]));
            };
            FormClosing+=delegate(object sender,FormClosingEventArgs e){if(busy)e.Cancel=true;};
            FormClosed+=delegate { art.Image.Dispose(); tips.Dispose(); };
            AcceptButton=primary;
            primary.TabIndex=0;
            choose.TabIndex=1;
            SelectGame(initial);
            ResumeLayout(true);
        }

        void Pick() {
            using (var dialog=new OpenFileDialog { Title="选择 Ostranauts.exe", Filter="Ostranauts|Ostranauts.exe",
                FileName="Ostranauts.exe",RestoreDirectory=true,CheckFileExists=true }) {
                if (game!=null) dialog.InitialDirectory=game;
                if (dialog.ShowDialog(this)==DialogResult.OK) SelectGame(Package.GameFolder(dialog.FileName));
            }
        }

        void ShowDetails() {
            using (var dialog=CreateDetails()) dialog.ShowDialog(this);
        }

        Form CreateDetails() {
            var dialog=new Form { Text=InstallerName+" · "+state.Text,
                StartPosition=FormStartPosition.CenterParent, ShowInTaskbar=false,
                ClientSize=new Size(ClientSize.Width*4/5,ClientSize.Height*3/4), Padding=new Padding(10) };
            var text=new TextBox { Multiline=true,ReadOnly=true,WordWrap=true,ScrollBars=ScrollBars.Vertical,
                Dock=DockStyle.Fill,Font=hint.Font,Text=dialog.Text+"\r\n"+Regex.Replace(log??"", @"\r?\n","\r\n"),TabIndex=0 };
            var buttons=new FlowLayoutPanel { Dock=DockStyle.Bottom,FlowDirection=FlowDirection.RightToLeft,
                AutoSize=true,Font=hint.Font };
            var close=new Button { Text="关闭",AutoSize=true,DialogResult=DialogResult.Cancel };
            var copy=new Button { Text="复制全部",AutoSize=true };
            copy.Click+=delegate {
                text.Focus();
                text.SelectAll();
                text.Copy();
            };
            buttons.Controls.Add(close);
            buttons.Controls.Add(copy);
            dialog.Controls.Add(text);
            dialog.Controls.Add(buttons);
            dialog.CancelButton=close;
            return dialog;
        }

        // Use scaled control bounds so diagnostics never displace the uninstall action.
        void ArrangeActions(bool withDetails) {
            int width=choose.Right-primary.Left;
            int gap=width/24;
            int side=installed && withDetails ? (width-2*gap)/3 : width*140/328;
            int right=choose.Right;
            if (withDetails) {
                details.SetBounds(right-side,primary.Top,side,primary.Height);
                right=details.Left-gap;
            }
            if (installed) {
                remove.SetBounds(right-side,primary.Top,side,primary.Height);
                right=remove.Left-gap;
            }
            primary.Width=right-primary.Left;
            remove.Visible=installed;
            details.Visible=withDetails;
        }

        string FailureHint() {
            if (log.Contains("请先退出")) return "请先退出游戏，然后重试。";
            if (log.Contains("无法安全恢复上次操作"))
                return "无法安全恢复上次操作。\n请保留临时文件，查看详情。";
            if (log.Contains("检测到未完成的汉化操作"))
                return "上次操作尚未完成，校验未改动文件。\n请退出游戏，选择修复或卸载汉化。";
            // An absent load order also reports that the order of other mods
            // could not be confirmed. Diagnose that file before ownership.
            if (log.Contains("加载顺序文件缺失") || log.Contains("loading_order.json 缺失"))
                return "缺少 loading_order.json\n请恢复原文件，或在游戏中重新保存模组顺序。";
            if (log.Contains("OstraCNPreview.order.bak") || log.Contains("加载顺序备份"))
                return "OstraCNPreview.order.bak\n加载顺序备份异常，请查看详情。";
            if (log.Contains("loading_order.json") || log.Contains("加载顺序"))
                return "loading_order.json\n请查看详情，核对模组加载顺序。";
            if (log.Contains("未能确认")) return "无法确认文件归属，已停止操作。\n请查看详情，核对文件来源。";
            if (log.Contains("OstraCNPreview.install.json") || log.Contains("安装记录") || log.Contains("未识别安装版本"))
                return "OstraCNPreview.install.json\n请查看详情，核对汉化安装记录。";
            if (log.Contains("版本校验")) {
                var match=Regex.Match(log,@"版本校验失败\s+([^\r\n]+)");
                if (match.Success) {
                    string file=match.Groups[1].Value.Trim().Replace('/',Path.DirectorySeparatorChar);
                    string name=file.Substring(file.LastIndexOf(Path.DirectorySeparatorChar)+1);
                    bool original=log.Contains("原版游戏文件") ||
                        (file.IndexOf(@"\Ostranauts_Data\",StringComparison.OrdinalIgnoreCase)>=0 &&
                         file.IndexOf(@"\Ostranauts_Data\Mods\",StringComparison.OrdinalIgnoreCase)<0);
                    // Keep the second line for the next step, even for very long paths.
                    while (name.Length>6 && TextRenderer.MeasureText(name,hint.Font).Width>hint.Width-6) {
                        int middle=name.Length/2-1;
                        name=name.Substring(0,middle)+"…"+name.Substring(middle+2);
                    }
                    return name+"\n"+(original ? "请在 Steam 验证游戏文件完整性。" :
                        log.Contains("汉化文件缺失") ? "文件缺失，可点击“修复汉化”。" : "文件校验失败，请查看详情。");
                }
            }
            if (log.Contains("仅支持干净安装")) return "发现已有加载器或模组。请先检查游戏目录。";
            if (log.Contains("系统字体")) return "请先安装系统字体微软雅黑。";
            return "请查看详情，确认游戏目录和文件状态。";
        }

        string ResultNotice() {
            if (log.Contains("未启用")) return "汉化尚未启用，请查看详情。";
            if (log.Contains("未能确认") || log.Contains("保留已修改"))
                return "部分文件已保留，请查看详情。";
            if (log.Contains("加载顺序备份缺失") || log.Contains("加载顺序备份已更改"))
                return "加载顺序备份异常，请查看详情。";
            if (log.Contains("加载顺序已变动") || log.Contains("保留原有备份"))
                return "加载顺序或备份有变化，请查看详情。";
            if (log.Contains("已保留共享加载器")) return "已保留共享加载器，请查看详情。";
            if (log.Contains("已保留其他模组")) return "已保留其他模组，请查看详情。";
            return null;
        }

        // Hints for presenting the repair actions only. The script verifies
        // file ownership against its manifests before changing any files.
        static bool HasTranslationFiles(string folder) {
            string mod=Path.Combine(folder,@"Ostranauts_Data\Mods\OstraCNPreview");
            return File.Exists(Path.Combine(mod,"mod_info.json")) ||
                File.Exists(Path.Combine(folder,@"BepInEx\plugins\OstraCNPreview\OstraCNPreview.dll")) ||
                File.Exists(Path.Combine(mod,@"data\ads\ads.json")) ||
                File.Exists(Path.Combine(mod,@"data\careers\careers.json"));
        }

        // A marker only offers recovery. Never read a transaction here or
        // follow a link. Older installers only staged numbered files.
        static bool HasPendingOperation(string folder) {
            try {
                var root=new DirectoryInfo(folder);
                if (!root.Exists || (root.Attributes & FileAttributes.ReparsePoint)!=0) return false;
                foreach (var stage in root.EnumerateDirectories("OstraCNPreview.update-*")) {
                    if (!Regex.IsMatch(stage.Name,@"^OstraCNPreview\.update-[0-9a-f]{32}\z") ||
                        (stage.Attributes & FileAttributes.ReparsePoint)!=0) continue;
                    try {
                        foreach (var file in stage.EnumerateFiles()) {
                            if ((file.Attributes & FileAttributes.ReparsePoint)==0 &&
                                Regex.IsMatch(file.Name,@"^(?:commit\.json|0\.old|[0-9]+\.new)\z")) return true;
                        }
                    } catch(IOException) {} catch(UnauthorizedAccessException) {}
                }
            } catch(IOException) {} catch(UnauthorizedAccessException) {}
            return false;
        }

        void SelectGame(string root) {
            game=root;
            path.Text=root??"未找到唯一的游戏安装位置";
            tips.SetToolTip(path,path.Text);
            log=null;
            state.ForeColor=white;
            bool current=false;
            installed=repair=false;
            interrupted=game!=null && HasPendingOperation(game);
            if (interrupted) installed=repair=true;
            else if(game!=null) {
                string receipt=Path.Combine(game,"OstraCNPreview.install.json");
                installed=File.Exists(receipt);
                try {
                    current=installed && new FileInfo(receipt).Length<65536 &&
                        Regex.IsMatch(File.ReadAllText(receipt),"\"package\"\\s*:\\s*\""+Bundle.Manifest+"\"",RegexOptions.IgnoreCase);
                } catch(IOException) {} catch(UnauthorizedAccessException) {}
                if (!installed && HasTranslationFiles(game)) installed=repair=true;
            }
            ArrangeActions(false);
            action=game==null?"Choose":current?"Check":"Install";
            primary.Text=game==null?"选择游戏":current?"校验安装":repair?"修复汉化":installed?"更新汉化":"安装汉化";
            state.Text=game==null?"选择游戏位置":interrupted?"上次操作可能中断":current?"本版已安装":
                repair?"安装记录缺失":installed?"更新简体中文汉化":"安装简体中文汉化";
            hint.Text=game==null?"选择 Ostranauts.exe，或把游戏文件夹拖到此窗口。":
                interrupted?"请先退出游戏，再选择修复或卸载汉化。\n安装器会先核对文件和上次操作。":
                current?"如有文件缺失，请先校验安装。":
                repair?"检测到汉化文件，请先退出游戏。\n修复或卸载前会先核对文件归属。":
                installed?"请先退出游戏。更新会保留存档和原有配置。":"请先退出游戏。已包含字体插件和所需加载器，无需另行下载。";
        }

        async void Run(string op) {
            if (busy) return;
            bool repairing=op=="Install" && repair;
            busy=true;
            bar.Visible=true;
            details.Visible=false;
            primary.Enabled=remove.Enabled=choose.Enabled=false;
            state.ForeColor=white;
            state.Text=op=="Uninstall"?"正在卸载…":op=="Check"?"正在校验…":repairing?"正在校验并修复…":"正在校验并安装…";
            hint.Text="请稍候，完成后会在这里显示结果。";
            try {
                string message=await Task.Run(()=>Package.Execute(op,game));
                SelectGame(game);
                log=message;
                state.Text=op=="Uninstall"?"汉化已卸载":op=="Check"?"安装校验通过":
                    repairing || log.Contains("汉化已修复")?"汉化已修复":"汉化已就绪";
                state.ForeColor=teal;
                hint.Text=op=="Uninstall"?"已保留游戏存档和修改过的文件。":"现在可以关闭此窗口，从 Steam 启动游戏。";
                // Modified files may survive an uninstall. Do not present a
                // second uninstall action just because those files remain.
                if (op=="Uninstall") installed=false;
                string notice=ResultNotice();
                ArrangeActions(notice!=null);
                if (notice!=null) hint.Text=notice;
                primary.Text="完成";action="Close";
            } catch(Exception e) {
                SelectGame(game);
                log=e.Message;
                state.Text=op=="Check"?"校验未通过":op=="Uninstall"?"未能完成卸载":repairing?"未能完成修复":"未能完成安装";
                state.ForeColor=amber;
                hint.Text=FailureHint();
                if (op=="Check" && log.Contains("检测到未完成的汉化操作")) interrupted=installed=true;
                ArrangeActions(true);
                // Retrying an uninstall must still go through remove.Click's confirmation.
                action=op=="Uninstall"?"Close":op;
                primary.Text=action=="Close"?"关闭":"重试";
                if ((op=="Check" && installed && log.Contains("汉化文件缺失")) ||
                    (op!="Uninstall" && interrupted)) {
                    repair=true;
                    action="Install";
                    primary.Text="修复汉化";
                }
            } finally {
                busy=false;
                primary.Enabled=remove.Enabled=choose.Enabled=true;
                bar.Visible=false;
            }
        }
    }
}
