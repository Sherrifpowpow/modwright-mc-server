using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Web.Script.Serialization;

namespace Modwright
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            string[] args = Environment.GetCommandLineArgs();
            if (args.Length > 1 && args[1] == "--add-firewall-rule")
            {
                ProcessStartInfo remove = new ProcessStartInfo("netsh.exe", "advfirewall firewall delete rule name=\"Modwright MC Minecraft Java Server\"") { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden };
                using (Process cleanup = Process.Start(remove)) cleanup.WaitForExit();
                ProcessStartInfo add = new ProcessStartInfo("netsh.exe", "advfirewall firewall add rule name=\"Modwright MC Minecraft Java Server\" dir=in action=allow protocol=TCP localport=25565 profile=private,domain") { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden };
                using (Process process = Process.Start(add)) { process.WaitForExit(); Environment.Exit(process.ExitCode); }
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainWindow());
        }
    }

    internal sealed class MainWindow : Form
    {
        private const string ManifestUrl = "https://piston-meta.mojang.com/mc/game/version_manifest_v2.json";
        private readonly TextBox folderBox = new TextBox();
        private readonly TextBox nameBox = new TextBox();
        private readonly ComboBox modeBox = new ComboBox();
        private readonly ComboBox difficultyBox = new ComboBox();
        private readonly ComboBox memoryBox = new ComboBox();
        private readonly NumericUpDown playersBox = new NumericUpDown();
        private readonly NumericUpDown viewDistanceBox = new NumericUpDown();
        private readonly NumericUpDown simulationBox = new NumericUpDown();
        private readonly CheckBox pvpBox = new CheckBox();
        private readonly CheckBox whitelistBox = new CheckBox();
        private readonly CheckBox eulaBox = new CheckBox();
        private readonly CheckBox firewallBox = new CheckBox();
        private readonly Button setupButton = new Button();
        private readonly Button startButton = new Button();
        private readonly Button stopButton = new Button();
        private readonly Button copyAddressButton = new Button();
        private readonly Label status = new Label();
        private readonly Label serverStatus = new Label();
        private readonly Label addressLabel = new Label();
        private readonly RichTextBox logBox = new RichTextBox();
        private readonly TextBox commandBox = new TextBox();
        private readonly Button sendCommandButton = new Button();
        private readonly BackgroundWorker worker = new BackgroundWorker();
        private readonly Timer closeTimer = new Timer();
        private TabControl tabs;
        private TabPage serverPage;
        private Process serverProcess;
        private string configuredFolder;
        private string bundledJava;
        private bool closingAfterStop;
        private bool allowClose;

        public MainWindow()
        {
            Text = "Modwright MC — Minecraft Server Setup";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(670, 560);
            MinimumSize = new Size(670, 560);
            MaximumSize = new Size(670, 560);
            Font = new Font("Segoe UI", 9F);
            BackColor = Color.FromArgb(248, 249, 247);

            Label title = new Label { Text = "Set up a Minecraft server", Left = 24, Top = 13, Width = 500, Height = 32, Font = new Font("Segoe UI Semibold", 17F), ForeColor = Color.FromArgb(33, 48, 39) };
            Label intro = new Label { Text = "Choose a folder, tune a few settings, then set up and run your Java Edition server.", Left = 26, Top = 50, Width = 600, Height = 21, ForeColor = Color.FromArgb(80, 88, 82) };
            tabs = new TabControl { Left = 26, Top = 78, Width = 614, Height = 468, Font = new Font("Segoe UI", 9F) };
            TabPage setupPage = new TabPage("Setup") { BackColor = Color.FromArgb(248, 249, 247) };
            serverPage = new TabPage("Server") { BackColor = Color.FromArgb(248, 249, 247) };
            tabs.TabPages.AddRange(new TabPage[] { setupPage, serverPage });

            Label folderLabel = new Label { Text = "SERVER FOLDER", Left = 0, Top = 8, Width = 150, Height = 18, Font = new Font("Segoe UI Semibold", 8.5F), ForeColor = Color.FromArgb(92, 102, 95) };
            folderBox.SetBounds(0, 28, 500, 29);
            folderBox.ReadOnly = true;
            folderBox.BackColor = Color.White;
            folderBox.BorderStyle = BorderStyle.FixedSingle;
            Button browse = new Button { Text = "Browse…", Left = 510, Top = 27, Width = 80, Height = 31, FlatStyle = FlatStyle.Flat, BackColor = Color.White };
            browse.FlatAppearance.BorderColor = Color.FromArgb(207, 214, 208);
            browse.Click += delegate { ChooseFolder(); };

            GroupBox settings = new GroupBox { Text = "Quick settings", Left = 0, Top = 62, Width = 590, Height = 160, ForeColor = Color.FromArgb(48, 58, 51), Font = new Font("Segoe UI Semibold", 9F) };
            AddField(settings, "Server name", nameBox, 14, 26, 205, 205);
            ConfigureCombo(modeBox, new string[] { "Survival", "Creative", "Adventure", "Spectator" }, "Survival");
            AddField(settings, "Game mode", modeBox, 232, 26, 164, 164);
            ConfigureCombo(difficultyBox, new string[] { "Peaceful", "Easy", "Normal", "Hard" }, "Easy");
            AddField(settings, "Difficulty", difficultyBox, 410, 26, 180, 180);

            ConfigureNumeric(playersBox, 1, 1000, 20);
            AddField(settings, "Max players", playersBox, 14, 82, 118, 118);
            ConfigureCombo(memoryBox, new string[] { "2 GB", "3 GB", "4 GB", "6 GB", "8 GB", "12 GB", "16 GB", "24 GB", "32 GB" }, "4 GB");
            AddField(settings, "Memory", memoryBox, 145, 82, 132, 132);
            ConfigureNumeric(viewDistanceBox, 2, 32, 8);
            AddField(settings, "View distance", viewDistanceBox, 290, 82, 130, 130);
            ConfigureNumeric(simulationBox, 2, 32, 6);
            AddField(settings, "Simulation distance", simulationBox, 433, 82, 157, 157);

            pvpBox.Text = "PvP";
            pvpBox.Checked = true;
            pvpBox.SetBounds(16, 137, 90, 22);
            whitelistBox.Text = "Whitelist";
            whitelistBox.SetBounds(124, 137, 120, 22);
            settings.Controls.Add(pvpBox);
            settings.Controls.Add(whitelistBox);
            nameBox.MaxLength = 59;
            ToolTip tips = new ToolTip();
            tips.SetToolTip(memoryBox, "Choose how much memory Java may use. Leave enough for Windows and other apps.");
            tips.SetToolTip(viewDistanceBox, "Lower view distance can reduce server memory and CPU use.");
            tips.SetToolTip(simulationBox, "Lower simulation distance reduces how many chunks are actively processed.");
            tips.SetToolTip(whitelistBox, "When enabled, add allowed players with the command: whitelist add <name>.");

            eulaBox.SetBounds(0, 228, 450, 23);
            eulaBox.Text = "I have read and agree to the Minecraft EULA";
            eulaBox.ForeColor = Color.FromArgb(48, 58, 51);
            eulaBox.CheckedChanged += delegate { UpdateButtons(); };
            LinkLabel eulaLink = new LinkLabel { Text = "Read the EULA", Left = 20, Top = 250, Width = 120, Height = 19, LinkColor = Color.FromArgb(44, 119, 75), ActiveLinkColor = Color.FromArgb(44, 119, 75) };
            eulaLink.LinkClicked += delegate { OpenUrl("https://www.minecraft.net/eula"); };
            firewallBox.SetBounds(0, 274, 590, 23);
            firewallBox.Text = "Allow TCP 25565 on private networks (Windows will ask permission)";
            firewallBox.ForeColor = Color.FromArgb(48, 58, 51);

            setupButton.SetBounds(0, 306, 125, 34);
            setupButton.Text = "Setup and Start";
            setupButton.Enabled = false;
            StylePrimary(setupButton);
            setupButton.Click += delegate { StartSetup(); };
            startButton.SetBounds(0, 10, 105, 34);
            startButton.Text = "Start";
            startButton.Enabled = false;
            StyleSecondary(startButton);
            startButton.Click += delegate { StartServer(); };
            stopButton.SetBounds(116, 10, 105, 34);
            stopButton.Text = "Stop";
            stopButton.Enabled = false;
            StyleSecondary(stopButton);
            stopButton.Click += delegate { StopServer(); };
            status.SetBounds(140, 306, 450, 38);
            status.ForeColor = Color.FromArgb(92, 102, 95);
            status.Text = "Choose a folder and accept the EULA to begin.";
            serverStatus.SetBounds(244, 10, 345, 34);
            serverStatus.ForeColor = Color.FromArgb(92, 102, 95);
            serverStatus.Text = "Server is not running.";

            GroupBox connection = new GroupBox { Text = "Connection info", Left = 0, Top = 53, Width = 590, Height = 68, ForeColor = Color.FromArgb(48, 58, 51), Font = new Font("Segoe UI Semibold", 9F) };
            addressLabel.SetBounds(14, 21, 470, 21);
            addressLabel.Text = "LAN address: choose a folder and set up the server";
            addressLabel.Font = new Font("Segoe UI", 9F);
            addressLabel.ForeColor = Color.FromArgb(75, 85, 78);
            copyAddressButton.SetBounds(474, 18, 102, 28);
            copyAddressButton.Text = "Copy address";
            copyAddressButton.Enabled = false;
            copyAddressButton.FlatStyle = FlatStyle.Flat;
            copyAddressButton.Click += delegate { CopyAddress(); };
            Label routerHint = new Label { Text = "For friends outside your home network, router port forwarding may also be needed.", Left = 14, Top = 45, Width = 560, Height = 17, ForeColor = Color.FromArgb(110, 116, 111), Font = new Font("Segoe UI", 8F) };
            connection.Controls.AddRange(new Control[] { addressLabel, copyAddressButton, routerHint });

            Label logLabel = new Label { Text = "SERVER LOG", Left = 2, Top = 128, Width = 150, Height = 18, Font = new Font("Segoe UI Semibold", 8.5F), ForeColor = Color.FromArgb(92, 102, 95) };
            logBox.SetBounds(0, 147, 590, 220);
            logBox.ReadOnly = true;
            logBox.BackColor = Color.FromArgb(31, 37, 33);
            logBox.ForeColor = Color.FromArgb(224, 232, 225);
            logBox.BorderStyle = BorderStyle.FixedSingle;
            logBox.Font = new Font("Consolas", 8.5F);
            commandBox.SetBounds(0, 377, 480, 27);
            commandBox.BorderStyle = BorderStyle.FixedSingle;
            commandBox.Enabled = false;
            commandBox.AccessibleName = "Server command";
            commandBox.AccessibleDescription = "Enter a server command, for example whitelist add PlayerName.";
            commandBox.KeyDown += CommandKeyDown;
            sendCommandButton.SetBounds(490, 375, 100, 29);
            sendCommandButton.Text = "Send command";
            sendCommandButton.Enabled = false;
            StyleSecondary(sendCommandButton);
            sendCommandButton.Click += delegate { SendCommand(); };
            tips.SetToolTip(commandBox, "Enter commands here, such as whitelist add PlayerName.");

            worker.DoWork += DoSetup;
            worker.ProgressChanged += delegate(object sender, ProgressChangedEventArgs e) { SetStatus((string)e.UserState, false); };
            worker.RunWorkerCompleted += SetupCompleted;
            worker.WorkerReportsProgress = true;
            closeTimer.Interval = 500;
            closeTimer.Tick += CheckCloseAfterStop;
            FormClosing += OnFormClosing;

            setupPage.Controls.AddRange(new Control[] { folderLabel, folderBox, browse, settings, eulaBox, eulaLink, firewallBox, setupButton, status });
            serverPage.Controls.AddRange(new Control[] { startButton, stopButton, serverStatus, connection, logLabel, logBox, commandBox, sendCommandButton });
            Controls.AddRange(new Control[] { title, intro, tabs });
        }

        private static void AddField(Control parent, string label, Control input, int left, int top, int labelWidth, int inputWidth)
        {
            Label caption = new Label { Text = label, Left = left, Top = top, Width = labelWidth, Height = 17, Font = new Font("Segoe UI", 8F), ForeColor = Color.FromArgb(92, 102, 95) };
            input.SetBounds(left, top + 19, inputWidth, 27);
            if (input is TextBox) { ((TextBox)input).BorderStyle = BorderStyle.FixedSingle; ((TextBox)input).Text = "A Minecraft Server"; }
            parent.Controls.Add(caption);
            parent.Controls.Add(input);
        }

        private static void ConfigureCombo(ComboBox box, string[] options, string selected)
        {
            box.DropDownStyle = ComboBoxStyle.DropDownList;
            box.Items.AddRange(options);
            box.SelectedItem = selected;
            box.BackColor = Color.White;
        }

        private static void ConfigureNumeric(NumericUpDown input, decimal min, decimal max, decimal value)
        {
            input.Minimum = min;
            input.Maximum = max;
            input.Value = value;
            input.TextAlign = HorizontalAlignment.Left;
        }

        private static void StylePrimary(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = Color.FromArgb(55, 126, 78);
            button.ForeColor = Color.White;
            button.Font = new Font("Segoe UI Semibold", 9.5F);
        }

        private static void StyleSecondary(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = Color.White;
            button.FlatAppearance.BorderColor = Color.FromArgb(207, 214, 208);
            button.ForeColor = Color.FromArgb(42, 57, 47);
            button.Font = new Font("Segoe UI Semibold", 9F);
        }

        private void ChooseFolder()
        {
            if (ServerIsRunning()) return;
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Choose or create your Minecraft server folder";
                dialog.ShowNewFolderButton = true;
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    folderBox.Text = dialog.SelectedPath;
                    if (!String.Equals(configuredFolder, dialog.SelectedPath, StringComparison.OrdinalIgnoreCase))
                    {
                        configuredFolder = null;
                        bundledJava = null;
                        addressLabel.Text = "LAN address: press Setup & Start first";
                        copyAddressButton.Enabled = false;
                        SetStatus("Folder selected. Press Setup & Start when ready.", false);
                    }
                }
            }
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            bool ready = !worker.IsBusy && folderBox.Text.Length > 0 && eulaBox.Checked;
            setupButton.Enabled = ready && !ServerIsRunning();
            startButton.Enabled = !worker.IsBusy && !ServerIsRunning() && configuredFolder != null && String.Equals(configuredFolder, folderBox.Text, StringComparison.OrdinalIgnoreCase);
            stopButton.Enabled = ServerIsRunning();
            commandBox.Enabled = ServerIsRunning();
            sendCommandButton.Enabled = ServerIsRunning();
        }

        private void StartSetup()
        {
            try
            {
                Directory.CreateDirectory(folderBox.Text);
                worker.RunWorkerAsync(new SetupArgs { Folder = folderBox.Text, AddFirewall = firewallBox.Checked, Settings = ReadSettings() });
                UpdateButtons();
                SetStatus("Checking server files…", false);
                AppendLog("Preparing server in " + folderBox.Text);
            }
            catch (Exception ex)
            {
                SetStatus(ex.Message, true);
                MessageBox.Show(this, ex.Message, "Setup failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DoSetup(object sender, DoWorkEventArgs e)
        {
            SetupArgs args = (SetupArgs)e.Argument;
            string folder = args.Folder;
            string jarPath = FindServerJar(folder);
            int requiredJava = 21;
            if (jarPath == null)
            {
                worker.ReportProgress(0, "Finding the latest official server…");
                jarPath = DownloadLatestServer(folder, out requiredJava);
            }
            int installedJava;
            string runtimePath = null;
            if (!JavaIsAvailable(out installedJava) || installedJava < requiredJava)
            {
                runtimePath = FindBundledJava(folder);
                if (runtimePath == null)
                {
                    worker.ReportProgress(0, "Adding Java " + requiredJava + " to the server folder…");
                    runtimePath = InstallPortableJava(folder, requiredJava);
                }
            }
            worker.ReportProgress(0, "Saving server settings…");
            ApplySettings(folder, jarPath, args.Settings, runtimePath);

            bool firewallSkipped = false;
            if (args.AddFirewall)
            {
                worker.ReportProgress(0, "Requesting Windows permission for the firewall rule…");
                try
                {
                    Process elevated = Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--add-firewall-rule") { UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden });
                    if (elevated == null) throw new InvalidOperationException("Windows could not request firewall permission.");
                    elevated.WaitForExit();
                    if (elevated.ExitCode != 0) throw new InvalidOperationException("Windows could not add the firewall rule.");
                }
                catch (Win32Exception ex)
                {
                    if (ex.NativeErrorCode == 1223) firewallSkipped = true;
                    else throw;
                }
            }
            e.Result = new SetupResult { Folder = folder, JarPath = jarPath, JavaPath = runtimePath, FirewallSkipped = firewallSkipped, FirewallAdded = args.AddFirewall && !firewallSkipped };
        }

        private void SetupCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            if (e.Error != null)
            {
                string message = e.Error.GetBaseException().Message;
                SetStatus(message, true);
                AppendLog("Setup error: " + message);
                MessageBox.Show(this, message, "Server setup failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            else
            {
                SetupResult result = (SetupResult)e.Result;
                configuredFolder = result.Folder;
                bundledJava = result.JavaPath;
                RefreshConnectionInfo();
                string message = result.FirewallSkipped ? "Firewall permission declined; starting server." : (result.FirewallAdded ? "Firewall rule added; starting server." : "Setup complete; starting server.");
                tabs.SelectedTab = serverPage;
                SetStatus(message, false);
                AppendLog(message);
                try { StartServer(result.JarPath); }
                catch (Exception ex)
                {
                    SetStatus("Could not start server: " + ex.Message, true);
                    AppendLog("Start error: " + ex.Message);
                }
            }
            UpdateButtons();
        }

        private ServerSettings ReadSettings()
        {
            return new ServerSettings
            {
                Name = String.IsNullOrWhiteSpace(nameBox.Text) ? "A Minecraft Server" : nameBox.Text.Trim(),
                GameMode = ((string)modeBox.SelectedItem).ToLowerInvariant(),
                Difficulty = ((string)difficultyBox.SelectedItem).ToLowerInvariant(),
                MaxPlayers = (int)playersBox.Value,
                MemoryGb = Int32.Parse(((string)memoryBox.SelectedItem).Split(' ')[0]),
                ViewDistance = (int)viewDistanceBox.Value,
                SimulationDistance = (int)simulationBox.Value,
                Pvp = pvpBox.Checked,
                Whitelist = whitelistBox.Checked
            };
        }

        private static void ApplySettings(string folder, string jarPath, ServerSettings settings, string runtimePath)
        {
            Dictionary<string, string> updates = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "motd", CleanProperty(settings.Name) },
                { "gamemode", settings.GameMode },
                { "difficulty", settings.Difficulty },
                { "max-players", settings.MaxPlayers.ToString() },
                { "view-distance", settings.ViewDistance.ToString() },
                { "simulation-distance", settings.SimulationDistance.ToString() },
                { "pvp", settings.Pvp ? "true" : "false" },
                { "white-list", settings.Whitelist ? "true" : "false" },
                { "server-port", "25565" }
            };
            string properties = Path.Combine(folder, "server.properties");
            List<string> lines = File.Exists(properties) ? new List<string>(File.ReadAllLines(properties, Encoding.UTF8)) : new List<string>();
            HashSet<string> found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < lines.Count; i++)
            {
                string line = lines[i];
                int split = line.IndexOf('=');
                if (split <= 0 || line.TrimStart().StartsWith("#")) continue;
                string key = line.Substring(0, split).Trim();
                if (updates.ContainsKey(key))
                {
                    lines[i] = key + "=" + updates[key];
                    found.Add(key);
                }
            }
            foreach (KeyValuePair<string, string> item in updates)
                if (!found.Contains(item.Key)) lines.Add(item.Key + "=" + item.Value);
            File.WriteAllLines(properties, lines.ToArray(), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(folder, "eula.txt"), "eula=true\r\n", Encoding.ASCII);

            string jarName = Path.GetFileName(jarPath);
            string javaCommand = runtimePath == null ? "java" : "\"%~dp0" + runtimePath.Substring(folder.TrimEnd(Path.DirectorySeparatorChar).Length + 1) + "\"";
            string batch = "@echo off\r\ncd /d \"%~dp0\"\r\necho Starting Minecraft server...\r\n" + javaCommand + " -Xms" + settings.MemoryGb + "G -Xmx" + settings.MemoryGb + "G -jar \"" + jarName + "\" nogui\r\necho.\r\necho Server stopped. Press any key to close.\r\npause >nul\r\n";
            File.WriteAllText(Path.Combine(folder, "start-server.bat"), batch, Encoding.ASCII);
        }

        private static string CleanProperty(string value)
        {
            return value.Replace("\r", " ").Replace("\n", " ");
        }

        private void StartServer() { StartServer(FindServerJar(folderBox.Text)); }

        private void StartServer(string jarPath)
        {
            if (ServerIsRunning()) return;
            if (String.IsNullOrEmpty(jarPath) || !File.Exists(jarPath)) throw new InvalidOperationException("The server jar is missing. Press Setup & Start again.");
            string folder = Path.GetDirectoryName(jarPath);
            if (String.IsNullOrEmpty(folder)) folder = folderBox.Text;
            if (configuredFolder == null || !String.Equals(configuredFolder, folder, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Set up this folder before starting the server.");

            ApplySettings(folder, jarPath, ReadSettings(), bundledJava);
            string java = bundledJava ?? "java";
            ProcessStartInfo info = new ProcessStartInfo(java, "-Xms" + Int32.Parse(((string)memoryBox.SelectedItem).Split(' ')[0]) + "G -Xmx" + Int32.Parse(((string)memoryBox.SelectedItem).Split(' ')[0]) + "G -jar \"" + Path.GetFileName(jarPath) + "\" nogui")
            {
                WorkingDirectory = folder,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            serverProcess = new Process { StartInfo = info, EnableRaisingEvents = true };
            serverProcess.OutputDataReceived += ServerOutput;
            serverProcess.ErrorDataReceived += ServerOutput;
            serverProcess.Exited += ServerExited;
            if (!serverProcess.Start()) throw new InvalidOperationException("Windows could not start Java.");
            serverProcess.BeginOutputReadLine();
            serverProcess.BeginErrorReadLine();
            commandBox.Enabled = true;
            sendCommandButton.Enabled = true;
            AppendLog("Launching " + Path.GetFileName(jarPath) + " with " + memoryBox.SelectedItem + " RAM.");
            SetStatus("Starting server…", false);
            UpdateButtons();
            RefreshConnectionInfo();
        }

        private void StopServer()
        {
            if (!ServerIsRunning()) return;
            try
            {
                serverProcess.StandardInput.WriteLine("stop");
                serverProcess.StandardInput.Flush();
                stopButton.Enabled = false;
                SetStatus("Saving world and stopping…", false);
                AppendLog("Sent stop command; waiting for the world to save.");
            }
            catch (Exception ex) { SetStatus("Could not stop server: " + ex.Message, true); }
        }

        private void CommandKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                SendCommand();
            }
        }

        private void SendCommand()
        {
            string command = commandBox.Text.Trim();
            if (command.Length == 0 || !ServerIsRunning()) return;
            try
            {
                serverProcess.StandardInput.WriteLine(command);
                serverProcess.StandardInput.Flush();
                AppendLog("> " + command);
                commandBox.Clear();
            }
            catch (Exception ex) { SetStatus("Could not send command: " + ex.Message, true); }
        }

        private bool ServerIsRunning()
        {
            try { return serverProcess != null && !serverProcess.HasExited; }
            catch { return false; }
        }

        private void ServerOutput(object sender, DataReceivedEventArgs e)
        {
            if (e.Data == null || IsDisposed) return;
            try { BeginInvoke((MethodInvoker)delegate { AppendLog(e.Data); }); }
            catch { }
        }

        private void ServerExited(object sender, EventArgs e)
        {
            if (IsDisposed) return;
            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    SetStatus("Server stopped.", false);
                    AppendLog("Server process exited.");
                    UpdateButtons();
                    if (closingAfterStop)
                    {
                        allowClose = true;
                        closeTimer.Stop();
                        Close();
                    }
                });
            }
            catch { }
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (allowClose) return;
            if (worker.IsBusy)
            {
                e.Cancel = true;
                MessageBox.Show(this, "Setup is still running. Please wait for it to finish.", "Setup in progress", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (ServerIsRunning())
            {
                e.Cancel = true;
                if (closingAfterStop) return;
                DialogResult result = MessageBox.Show(this, "The server is running. Stop it, save the world, and close Modwright MC?", "Server is running", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result == DialogResult.Yes)
                {
                    closingAfterStop = true;
                    StopServer();
                    closeTimer.Start();
                }
            }
        }

        private void CheckCloseAfterStop(object sender, EventArgs e)
        {
            if (!ServerIsRunning())
            {
                closeTimer.Stop();
                allowClose = true;
                Close();
            }
        }

        private void AppendLog(string line)
        {
            if (logBox.IsDisposed) return;
            logBox.AppendText(line + Environment.NewLine);
            if (logBox.TextLength > 45000)
            {
                logBox.Select(0, logBox.TextLength - 30000);
                logBox.SelectedText = "[Earlier log lines trimmed]\r\n";
            }
            logBox.SelectionStart = logBox.TextLength;
            logBox.ScrollToCaret();
        }

        private void RefreshConnectionInfo()
        {
            List<string> addresses = new List<string>();
            try
            {
                foreach (IPAddress ip in Dns.GetHostAddresses(Dns.GetHostName()))
                    if (ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip) && !ip.ToString().StartsWith("169.254.")) addresses.Add(ip.ToString());
            }
            catch { }
            if (addresses.Count == 0) addressLabel.Text = "LAN address unavailable — check your network connection";
            else addressLabel.Text = "LAN: " + addresses[0] + ":25565" + (addresses.Count > 1 ? "   (" + addresses.Count + " network addresses)" : "");
            copyAddressButton.Enabled = addresses.Count > 0;
        }

        private void CopyAddress()
        {
            string text = addressLabel.Text;
            Match match = Regex.Match(text, @"(\d{1,3}(?:\.\d{1,3}){3}:25565)");
            if (match.Success)
            {
                Clipboard.SetText(match.Groups[1].Value);
                SetStatus("LAN address copied.", false);
            }
        }

        private static string FindServerJar(string folder)
        {
            if (String.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return null;
            string canonical = Path.Combine(folder, "server.jar");
            if (File.Exists(canonical)) return canonical;
            string[] named = Directory.GetFiles(folder, "minecraft_server*.jar", SearchOption.TopDirectoryOnly);
            return named.Length == 1 ? named[0] : null;
        }

        private static string FindBundledJava(string folder)
        {
            string root = Path.Combine(folder, "runtime", "unpacked");
            if (!Directory.Exists(root)) return null;
            string[] candidates = Directory.GetFiles(root, "java.exe", SearchOption.AllDirectories);
            foreach (string path in candidates)
                if (Path.GetFileName(Path.GetDirectoryName(path)).Equals("bin", StringComparison.OrdinalIgnoreCase)) return path;
            return null;
        }

        private static string DownloadLatestServer(string folder, out int requiredJava)
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
            using (WebClient client = new WebClient())
            {
                client.Headers[HttpRequestHeader.UserAgent] = "ModwrightMC/1.0";
                JavaScriptSerializer json = new JavaScriptSerializer();
                Dictionary<string, object> manifest = json.Deserialize<Dictionary<string, object>>(client.DownloadString(ManifestUrl));
                string latestId = (string)((Dictionary<string, object>)manifest["latest"])["release"];
                ArrayList versions = (ArrayList)manifest["versions"];
                Dictionary<string, object> version = null;
                foreach (object item in versions)
                {
                    Dictionary<string, object> candidate = (Dictionary<string, object>)item;
                    if ((string)candidate["id"] == latestId) { version = candidate; break; }
                }
                if (version == null) throw new InvalidOperationException("Could not find the latest Minecraft release details.");
                Dictionary<string, object> details = json.Deserialize<Dictionary<string, object>>(client.DownloadString((string)version["url"]));
                Dictionary<string, object> javaVersion = (Dictionary<string, object>)details["javaVersion"];
                requiredJava = Convert.ToInt32(javaVersion["majorVersion"]);
                Dictionary<string, object> downloads = (Dictionary<string, object>)details["downloads"];
                string jarUrl = (string)((Dictionary<string, object>)downloads["server"])["url"];
                string target = Path.Combine(folder, "server.jar");
                client.DownloadFile(jarUrl, target);
                return target;
            }
        }

        private static string InstallPortableJava(string folder, int major)
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
            string runtimeRoot = Path.Combine(folder, "runtime");
            Directory.CreateDirectory(runtimeRoot);
            string zip = Path.Combine(runtimeRoot, "temurin-jre.zip");
            using (WebClient client = new WebClient())
                client.DownloadFile("https://api.adoptium.net/v3/binary/latest/" + major + "/ga/windows/x64/jre/hotspot/normal/eclipse", zip);
            string unpack = Path.Combine(runtimeRoot, "unpacked");
            if (Directory.Exists(unpack)) Directory.Delete(unpack, true);
            Directory.CreateDirectory(unpack);
            string script = Path.Combine(runtimeRoot, "extract-java.ps1");
            File.WriteAllText(script, "param([string]$Zip,[string]$Destination)\r\n$ErrorActionPreference='Stop'\r\nExpand-Archive -LiteralPath $Zip -DestinationPath $Destination -Force\r\n", Encoding.ASCII);
            ProcessStartInfo extract = new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"" + script + "\" -Zip \"" + zip + "\" -Destination \"" + unpack + "\"") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true };
            using (Process process = Process.Start(extract))
            {
                string err = process.StandardError.ReadToEnd();
                process.WaitForExit();
                if (process.ExitCode != 0) throw new InvalidOperationException("Could not extract the Java runtime. " + err);
            }
            File.Delete(zip);
            File.Delete(script);
            string java = FindBundledJava(folder);
            if (java == null) throw new InvalidOperationException("The downloaded Java runtime did not contain java.exe.");
            return java;
        }

        private static bool JavaIsAvailable(out int majorVersion)
        {
            majorVersion = 0;
            try
            {
                ProcessStartInfo info = new ProcessStartInfo("java", "-version") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true };
                using (Process process = Process.Start(info))
                {
                    string output = process.StandardError.ReadToEnd() + process.StandardOutput.ReadToEnd();
                    process.WaitForExit();
                    Match match = Regex.Match(output, "version \"([^\"]+)\"");
                    if (process.ExitCode != 0 || !match.Success) return false;
                    string[] pieces = match.Groups[1].Value.Split('.');
                    majorVersion = pieces[0] == "1" && pieces.Length > 1 ? Int32.Parse(pieces[1]) : Int32.Parse(pieces[0]);
                    return true;
                }
            }
            catch { return false; }
        }

        private void SetStatus(string message, bool error)
        {
            status.Text = message;
            status.ForeColor = error ? Color.FromArgb(170, 55, 48) : Color.FromArgb(92, 102, 95);
            serverStatus.Text = message;
            serverStatus.ForeColor = status.ForeColor;
        }

        private static void OpenUrl(string url) { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }

        private sealed class SetupArgs { public string Folder; public bool AddFirewall; public ServerSettings Settings; }
        private sealed class ServerSettings
        {
            public string Name; public string GameMode; public string Difficulty; public int MaxPlayers; public int MemoryGb; public int ViewDistance; public int SimulationDistance; public bool Pvp; public bool Whitelist;
        }
        private sealed class SetupResult { public string Folder; public string JarPath; public string JavaPath; public bool FirewallSkipped; public bool FirewallAdded; }
    }
}
