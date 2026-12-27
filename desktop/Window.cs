using System;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace OstraCNSetup {
    public sealed class Window : Form {
        readonly Color white=Color.FromArgb(243,244,238), pale=Color.FromArgb(178,201,213);
        readonly Color teal=Color.FromArgb(142,222,216), amber=Color.FromArgb(255,142,59);
        readonly Label state, hint, path;
        readonly Button choose, primary, remove, details;
        readonly ProgressBar bar;
        readonly ToolTip tips = new ToolTip();
        readonly PictureBox art;
        string game, log, action;
        bool busy;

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
            Text="OstraCN  ·  简体中文汉化";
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
            Caption("OstraCN   /   "+Bundle.Version+"      ·      游戏  1.1.0.13",362,19,328,26,14,teal,true);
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
                    "\n\n游戏存档和手动修改过的文件将保留。","卸载汉化",MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question, MessageBoxDefaultButton.Button2)==DialogResult.Yes) Run("Uninstall");
            };
            details.Click+=delegate { MessageBox.Show(this,log,"操作详情"); };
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

        void SelectGame(string root) {
            game=root;
            path.Text=root??"未找到唯一的游戏安装位置";
            tips.SetToolTip(path,path.Text);
            log=null;
            details.Visible=false;
            state.ForeColor=white;
            bool installed=false, current=false;
            if(game!=null) {
                string receipt=Path.Combine(game,"OstraCNPreview.install.json");
                installed=File.Exists(receipt);
                try {
                    current=installed && new FileInfo(receipt).Length<65536 &&
                        Regex.IsMatch(File.ReadAllText(receipt),"\"package\"\\s*:\\s*\""+Bundle.Manifest+"\"",RegexOptions.IgnoreCase);
                } catch(IOException) {} catch(UnauthorizedAccessException) {}
            }
            remove.Visible=installed;
            primary.Width=installed ? remove.Left-primary.Left-(choose.Height*16/35) : choose.Right-primary.Left;
            action=game==null?"Choose":current?"Check":"Install";
            primary.Text=game==null?"选择游戏":current?"校验安装":installed?"更新汉化":"安装汉化";
            state.Text=game==null?"选择游戏位置":current?"本版已安装":installed?"更新简体中文汉化":"安装简体中文汉化";
            hint.Text=game==null?"选择 Ostranauts.exe，或把游戏文件夹拖到此窗口。":
                current?"无需重复安装。请从 Steam 启动游戏。":
                installed?"请先退出游戏。更新会保留存档和原有配置。":"请先退出游戏。已包含字体插件和所需加载器，无需另行下载。";
        }

        async void Run(string op) {
            if (busy) return;
            busy=true;
            bar.Visible=true;
            details.Visible=false;
            primary.Enabled=remove.Enabled=choose.Enabled=false;
            state.ForeColor=white;
            state.Text=op=="Uninstall"?"正在卸载…":op=="Check"?"正在校验…":"正在校验并安装…";
            hint.Text="请稍候，完成后会在这里显示结果。";
            try {
                string message=await Task.Run(()=>Package.Execute(op,game));
                SelectGame(game);
                log=message;
                state.Text=op=="Uninstall"?"汉化已卸载":op=="Check"?"安装校验通过":"汉化已就绪";
                state.ForeColor=teal;
                hint.Text=op=="Uninstall"?"已保留游戏存档和修改过的文件。":"现在可以关闭此窗口，从 Steam 启动游戏。";
                if (op=="Uninstall" && (log.Contains("保留已修改") || log.Contains("加载顺序已变动"))) {
                    details.Visible=true;
                    primary.Width=details.Left-primary.Left-(choose.Height*16/35);
                    hint.Text="部分文件或加载顺序已修改并保留，请查看详情。";
                }
                primary.Text="完成";action="Close";
            } catch(Exception e) {
                SelectGame(game);
                log=e.Message;
                state.Text=op=="Check"?"校验未通过":op=="Uninstall"?"未能完成卸载":"未能完成安装";
                state.ForeColor=amber;
                hint.Text=log.Contains("请先退出")?"请先退出游戏，然后重试。":
                    log.Contains("版本校验")?"文件或版本不匹配。请检查游戏版本和模组。":
                    log.Contains("仅支持干净安装")?"发现已有加载器或模组。请先检查游戏目录。":
                    log.Contains("系统字体")?"请先安装系统字体微软雅黑。":"请查看详情，确认游戏目录和文件状态。";
                details.Visible=true;
                remove.Visible=false;
                primary.Width=details.Left-primary.Left-(choose.Height*16/35);
                primary.Text="重试";
                action=op=="Uninstall"?"Close":op;
                if (action=="Close") primary.Text="关闭";
            } finally {
                busy=false;
                primary.Enabled=remove.Enabled=choose.Enabled=true;
                bar.Visible=false;
            }
        }
    }
}
