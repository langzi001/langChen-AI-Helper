using System.Drawing;
using AIHelper.Common;
using AIHelper.Pages;
using AIHelper.Pet;
using AIHelper.Services;

namespace AIHelper;

/// <summary>
/// 系统托盘常驻上下文：程序启动后只显示托盘图标，主页面等由右键菜单按需打开。
/// 右键菜单：打开主页 / 打开(关闭)桌宠 / 打开(关闭)工作钟 / 退出。
/// </summary>
public sealed class TrayAppContext : ApplicationContext
{
    private readonly NotifyIcon trayIcon;
    private readonly Icon? trayIconRes;
    private readonly ContextMenuStrip menu;
    private readonly ToolStripMenuItem mPet;
    private readonly ToolStripMenuItem mClock;
    private readonly HotkeyHost hotkey;

    private MainForm? mainForm;
    private bool exiting;

    public TrayAppContext()
    {
        // 初始化路径 + 迁移旧配置（与 MainForm 构造器保持一致）
        AppPaths.EnsureDirs();
        AppPaths.MigrateLegacyConfigOnce();

        var mOpen = new ToolStripMenuItem("打开主页");
        mPet = new ToolStripMenuItem("打开桌宠");
        mClock = new ToolStripMenuItem("打开工作钟");
        var mExit = new ToolStripMenuItem("退出");

        mOpen.Click += (s, e) => ShowMainForm();
        mPet.Click += (s, e) => TogglePet();
        mClock.Click += (s, e) => ToggleClock();
        mExit.Click += (s, e) => ExitApplication();

        menu = new ContextMenuStrip();
        menu.Items.Add(mOpen);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(mPet);
        menu.Items.Add(mClock);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(mExit);

        trayIconRes = LoadIcon();
        trayIcon = new NotifyIcon
        {
            Text = "AI 助手",
            ContextMenuStrip = menu,
            Icon = trayIconRes ?? SystemIcons.Application,
            Visible = true
        };
        trayIcon.DoubleClick += (s, e) => ShowMainForm();

        hotkey = new HotkeyHost();
        hotkey.Pressed += ShowToolList;
        if (!hotkey.Registered)
        {
            try
            {
                trayIcon.ShowBalloonTip(4000, "AI 助手",
                    "Ctrl+Shift+Q 已被其它程序占用，快捷键未生效。", ToolTipIcon.Warning);
            }
            catch { }
        }
        else
        {
            trayIcon.Text = "AI 助手（Ctrl+Shift+Q 打开工具）";
        }
    }

    /// <summary>托盘图标：优先 exe 内嵌图标（单文件发布下仍生效），失败回退系统图标。</summary>
    private static Icon? LoadIcon()
    {
        try
        {
            return Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>全局热键：显示主窗并切到工具列表。</summary>
    private void ShowToolList()
    {
        ShowMainForm();
        try { mainForm?.ShowToolList(); } catch { }
    }

    /// <summary>打开（或重新显示）主页面。</summary>
    private void ShowMainForm()
    {
        if (mainForm == null || mainForm.IsDisposed)
        {
            mainForm = new MainForm();
            mainForm.FormClosing += OnMainFormClosing;
            mainForm.Show();
        }
        else
        {
            if (mainForm.WindowState == FormWindowState.Minimized)
                mainForm.WindowState = FormWindowState.Normal;
            mainForm.Show();
            mainForm.Activate();
            mainForm.BringToFront();
        }
    }

    /// <summary>关闭主页面窗口时隐藏到托盘（退出走「退出」菜单项）。</summary>
    private void OnMainFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (exiting) return;
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            mainForm?.Hide();
        }
    }

    /// <summary>打开 / 关闭桌宠（按已保存的宠物配置召唤）。</summary>
    private void TogglePet()
    {
        if (PetManager.Current != null && !PetManager.Current.IsDisposed)
        {
            PetManager.Stop();
            mPet.Text = "打开桌宠";
            return;
        }

        var cfg = ConfigService.LoadPetConfig();
        if (cfg == null || string.IsNullOrWhiteSpace(cfg.type))
        {
            MessageBox.Show("尚未配置宠物。\n请先打开主页，进入「生活 → 桌宠」配置并召唤一次。", "未配置宠物");
            return;
        }
        var scene = string.IsNullOrWhiteSpace(cfg.scene) ? "normal" : cfg.scene;
        int size = cfg.size >= 30 ? cfg.size : 100;
        PetManager.Summon(cfg.type, scene, size);
        mPet.Text = "关闭桌宠";
    }

    /// <summary>打开 / 关闭工作钟（按已保存的工作钟配置开启悬浮球）。</summary>
    private void ToggleClock()
    {
        if (ClockPage.IsRunning)
        {
            ClockPage.StopClock();
            mClock.Text = "打开工作钟";
            return;
        }

        if (ConfigService.LoadClockConfig() == null)
        {
            MessageBox.Show("尚未配置工作钟。\n请先打开主页，进入「生活 → 工作钟」配置。", "未配置工作钟");
            return;
        }
        ClockPage.StartClock();
        mClock.Text = "关闭工作钟";
    }

    /// <summary>退出应用：关闭桌宠、工作钟与主页面，移除托盘图标并结束消息循环。</summary>
    private void ExitApplication()
    {
        exiting = true;
        try { PetManager.Stop(); } catch { }
        try { ClockPage.StopClock(); } catch { }
        try { mainForm?.Close(); } catch { }
        try { hotkey.Pressed -= ShowToolList; hotkey.Dispose(); } catch { }
        trayIcon.Visible = false;
        trayIcon.Dispose();
        trayIconRes?.Dispose();
        menu.Dispose();
        ExitThread();
    }
}
