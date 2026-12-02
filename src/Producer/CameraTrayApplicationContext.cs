using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PS3EyeVirtualCamera;

internal sealed class CameraTrayApplicationContext : ApplicationContext
{
    private readonly Func<bool> isReceivingFrames;
    private readonly Func<bool> shouldStop;
    private readonly NotifyIcon notifyIcon;
    private readonly ContextMenuStrip contextMenu;
    private readonly ToolStripMenuItem statusItem;
    private readonly System.Windows.Forms.Timer statusTimer;
    private readonly Icon activeIcon;
    private readonly Icon inactiveIcon;
    private readonly IntPtr activeIconHandle;
    private readonly IntPtr inactiveIconHandle;
    private bool exiting;

    public CameraTrayApplicationContext(
        Func<bool> isReceivingFrames,
        Func<bool> shouldStop)
    {
        this.isReceivingFrames = isReceivingFrames;
        this.shouldStop = shouldStop;

        activeIcon = CreateCameraIcon(Color.LimeGreen, out activeIconHandle);
        inactiveIcon = CreateCameraIcon(Color.IndianRed, out inactiveIconHandle);

        statusItem = new ToolStripMenuItem { Enabled = false };
        var exitItem = new ToolStripMenuItem("Salir");
        exitItem.Click += (_, _) => ExitThread();

        contextMenu = new ContextMenuStrip();
        contextMenu.Items.Add(statusItem);
        contextMenu.Items.Add(new ToolStripSeparator());
        contextMenu.Items.Add(exitItem);

        notifyIcon = new NotifyIcon
        {
            ContextMenuStrip = contextMenu,
            Icon = inactiveIcon,
            Visible = true
        };

        statusTimer = new System.Windows.Forms.Timer { Interval = 500 };
        statusTimer.Tick += (_, _) =>
        {
            if (this.shouldStop())
            {
                ExitThread();
                return;
            }

            UpdateStatus();
        };
        statusTimer.Start();
        UpdateStatus();
    }

    protected override void ExitThreadCore()
    {
        if (exiting)
            return;
        exiting = true;

        statusTimer.Stop();
        statusTimer.Dispose();
        notifyIcon.Visible = false;
        notifyIcon.Dispose();
        contextMenu.Dispose();
        activeIcon.Dispose();
        inactiveIcon.Dispose();
        DestroyIcon(activeIconHandle);
        DestroyIcon(inactiveIconHandle);

        base.ExitThreadCore();
    }

    private void UpdateStatus()
    {
        var active = isReceivingFrames();
        statusItem.Text = active
            ? "Estado: capturando desde PS3 Eye"
            : "Estado: sin señal de PS3 Eye";
        notifyIcon.Icon = active ? activeIcon : inactiveIcon;
        notifyIcon.Text = active
            ? "PS3 Eye Virtual Camera: capturando"
            : "PS3 Eye Virtual Camera: sin señal";
    }

    private static Icon CreateCameraIcon(Color statusColor, out IntPtr iconHandle)
    {
        using var bitmap = new Bitmap(32, 32);
        using (var graphics = Graphics.FromImage(bitmap))
        using (var body = new SolidBrush(Color.FromArgb(35, 40, 48)))
        using (var lens = new SolidBrush(Color.White))
        using (var status = new SolidBrush(statusColor))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Color.Transparent);
            graphics.FillRectangle(body, 3, 10, 23, 16);
            graphics.FillRectangle(body, 8, 6, 8, 5);
            graphics.FillPolygon(body, [new Point(25, 13), new Point(30, 10), new Point(30, 26), new Point(25, 23)]);
            graphics.FillEllipse(lens, 8, 12, 12, 12);
            graphics.FillEllipse(status, 12, 16, 5, 5);
            graphics.FillEllipse(status, 24, 5, 6, 6);
        }

        iconHandle = bitmap.GetHicon();
        return Icon.FromHandle(iconHandle);
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr icon);
}
