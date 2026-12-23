using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace DosPrinter
{
    internal enum PrintMode
    {
        Raw,
        GdiText
    }

    internal enum PageOrientationOption
    {
        Auto,
        Portrait,
        Landscape
    }

    internal sealed class PrinterDetails
    {
        public string PrinterName { get; set; }
        public string DriverName { get; set; }
        public string PortName { get; set; }

        public bool IsClassDriver
        {
            get
            {
                return !string.IsNullOrEmpty(DriverName) &&
                       DriverName.IndexOf("Class Driver", StringComparison.OrdinalIgnoreCase) >= 0;
            }
        }
    }

    internal sealed class ModernMenuColorTable : ProfessionalColorTable
    {
        public override Color MenuBorder { get { return Color.FromArgb(203, 213, 225); } }
        public override Color MenuItemBorder { get { return Color.FromArgb(147, 197, 253); } }
        public override Color MenuItemSelected { get { return Color.FromArgb(232, 240, 254); } }
        public override Color MenuItemSelectedGradientBegin { get { return Color.FromArgb(232, 240, 254); } }
        public override Color MenuItemSelectedGradientEnd { get { return Color.FromArgb(232, 240, 254); } }
        public override Color ToolStripDropDownBackground { get { return Color.White; } }
        public override Color ImageMarginGradientBegin { get { return Color.White; } }
        public override Color ImageMarginGradientMiddle { get { return Color.White; } }
        public override Color ImageMarginGradientEnd { get { return Color.White; } }
        public override Color SeparatorDark { get { return Color.FromArgb(226, 232, 240); } }
        public override Color SeparatorLight { get { return Color.White; } }
    }

    internal sealed class ModernTrayMenuRenderer : ToolStripProfessionalRenderer
    {
        private static readonly Font HeaderFont = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold);

        public ModernTrayMenuRenderer() : base(new ModernMenuColorTable())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (string.Equals(e.Item.Tag as string, "HEADER", StringComparison.Ordinal))
            {
                using (var brush = new SolidBrush(Color.FromArgb(15, 35, 95)))
                {
                    e.Graphics.FillRectangle(brush, new Rectangle(Point.Empty, e.Item.Size));
                }
                return;
            }

            base.OnRenderMenuItemBackground(e);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if (string.Equals(e.Item.Tag as string, "HEADER", StringComparison.Ordinal))
            {
                e.TextColor = Color.White;
                e.TextFont = HeaderFont;
                Rectangle rect = new Rectangle(12, 0, e.Item.Width - 16, e.Item.Height);
                TextRenderer.DrawText(e.Graphics, e.Text, HeaderFont, rect, Color.White, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                return;
            }

            if (!e.Item.Enabled)
            {
                e.TextColor = Color.FromArgb(148, 163, 184);
            }
            else if (e.Item.Selected)
            {
                e.TextColor = Color.FromArgb(15, 35, 95);
            }
            else
            {
                e.TextColor = Color.FromArgb(30, 41, 59);
            }

            base.OnRenderItemText(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            var rect = new Rectangle(e.ImageRectangle.X, e.ImageRectangle.Y, 16, 16);
            using (var bg = new SolidBrush(Color.FromArgb(30, 100, 200)))
            using (var pen = new Pen(Color.White, 1.8f))
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                e.Graphics.FillRectangle(bg, rect);
                e.Graphics.DrawLines(pen, new[]
                {
                    new Point(rect.X + 3, rect.Y + 8),
                    new Point(rect.X + 7, rect.Y + 12),
                    new Point(rect.X + 13, rect.Y + 4)
                });
            }
        }
    }

    internal static class TrayMenuIcons
    {
        public static Bitmap CreateReprintIcon()
        {
            var bmp = new Bitmap(16, 16);
            using (Graphics g = Graphics.FromImage(bmp))
            using (var pen = new Pen(Color.FromArgb(30, 100, 200), 1.8f))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.DrawArc(pen, 2, 2, 11, 11, 45, 270);
                g.DrawLine(pen, 11, 2, 13, 5);
                g.DrawLine(pen, 13, 5, 9, 5);
            }
            return bmp;
        }

        public static Bitmap CreateHistoryIcon()
        {
            var bmp = new Bitmap(16, 16);
            using (Graphics g = Graphics.FromImage(bmp))
            using (var pen = new Pen(Color.FromArgb(71, 85, 105), 1.6f))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.DrawEllipse(pen, 2, 2, 12, 12);
                g.DrawLine(pen, 8, 8, 8, 4);
                g.DrawLine(pen, 8, 8, 11, 10);
            }
            return bmp;
        }

        public static Bitmap CreateFileIcon()
        {
            var bmp = new Bitmap(16, 16);
            using (Graphics g = Graphics.FromImage(bmp))
            using (var pen = new Pen(Color.FromArgb(30, 100, 200), 1.5f))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.DrawRectangle(pen, 3, 2, 10, 12);
                g.DrawLine(pen, 5, 6, 11, 6);
                g.DrawLine(pen, 5, 9, 11, 9);
                g.DrawLine(pen, 5, 12, 9, 12);
            }
            return bmp;
        }

        public static Bitmap CreateSettingsIcon()
        {
            var bmp = new Bitmap(16, 16);
            using (Graphics g = Graphics.FromImage(bmp))
            using (var pen = new Pen(Color.FromArgb(71, 85, 105), 1.7f))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.DrawEllipse(pen, 5, 5, 6, 6);
                g.DrawLine(pen, 8, 1, 8, 3);
                g.DrawLine(pen, 8, 13, 8, 15);
                g.DrawLine(pen, 1, 8, 3, 8);
                g.DrawLine(pen, 13, 8, 15, 8);
                g.DrawLine(pen, 3, 3, 4, 4);
                g.DrawLine(pen, 12, 12, 13, 13);
                g.DrawLine(pen, 13, 3, 12, 4);
                g.DrawLine(pen, 4, 12, 3, 13);
            }
            return bmp;
        }

        public static Bitmap CreateExitIcon()
        {
            var bmp = new Bitmap(16, 16);
            using (Graphics g = Graphics.FromImage(bmp))
            using (var pen = new Pen(Color.FromArgb(185, 28, 28), 1.7f))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.DrawLine(pen, 4, 4, 12, 12);
                g.DrawLine(pen, 12, 4, 4, 12);
            }
            return bmp;
        }
    }

    internal sealed class PrintHistoryEntry
    {
        public string JobName { get; set; }
        public string Summary { get; set; }
        public DateTime Timestamp { get; set; }
        public byte[] Data { get; set; }
    }

    internal static class PrinterCache
    {
        private static readonly object SyncLock = new object();
        private static List<string> _cachedPrinters;
        private static string _defaultPrinter = string.Empty;
        private static DateTime _lastRefreshUtc = DateTime.MinValue;

        public static void WarmUpAsync()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                RefreshNow();
            });
        }

        public static List<string> GetPrinters(out string defaultPrinter, bool forceRefresh)
        {
            lock (SyncLock)
            {
                if (!forceRefresh && _cachedPrinters != null)
                {
                    // Refrescar en segundo plano si la caché tiene más de 20 segundos
                    if ((DateTime.UtcNow - _lastRefreshUtc).TotalSeconds > 20)
                    {
                        WarmUpAsync();
                    }
                    defaultPrinter = _defaultPrinter;
                    return new List<string>(_cachedPrinters);
                }
            }

            return RefreshNow(out defaultPrinter);
        }

        public static List<string> RefreshNow()
        {
            string unused;
            return RefreshNow(out unused);
        }

        public static List<string> RefreshNow(out string defaultPrinter)
        {
            var allInstalled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var orderedInstalled = new List<string>();

            foreach (string printer in PrinterSettings.InstalledPrinters)
            {
                if (string.Equals(printer, "DosPrinterLPT1", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (allInstalled.Add(printer))
                {
                    orderedInstalled.Add(printer);
                }
            }

            // Ocultar impresoras originales si ya existe su par "(RAW)"
            var filtered = new List<string>(orderedInstalled.Count);
            foreach (string printer in orderedInstalled)
            {
                string rawPair = WindowsPrinterAutomation.BuildRawQueueName(printer);
                if (!string.Equals(printer, rawPair, StringComparison.OrdinalIgnoreCase) &&
                    allInstalled.Contains(rawPair))
                {
                    continue;
                }
                filtered.Add(printer);
            }

            string def = string.Empty;
            try
            {
                var ps = new PrinterSettings();
                def = ps.PrinterName ?? string.Empty;
            }
            catch (Exception ex)
            {
                AppLog.Error("No se pudo leer la impresora predeterminada.", ex);
            }

            lock (SyncLock)
            {
                _cachedPrinters = filtered;
                _defaultPrinter = def;
                _lastRefreshUtc = DateTime.UtcNow;
                defaultPrinter = _defaultPrinter;
                return new List<string>(_cachedPrinters);
            }
        }
    }

    internal static class StartupManager
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppValueName = "DosPrinter";

        public static bool IsEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(AppValueName);
                    return val != null && !string.IsNullOrEmpty(val.ToString());
                }
            }
            catch
            {
                return false;
            }
        }

        public static void SetEnabled(bool enable)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
            {
                if (key == null) return;
                if (enable)
                {
                    key.SetValue(AppValueName, "\"" + Application.ExecutablePath + "\"");
                }
                else
                {
                    if (key.GetValue(AppValueName) != null)
                    {
                        key.DeleteValue(AppValueName, false);
                    }
                }
            }
        }
    }

    internal static class RawPrinterHelper
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private class DOCINFOW
        {
            [MarshalAs(UnmanagedType.LPWStr)]
            public string pDocName;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string pOutputFile;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string pDataType;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct PRINTER_INFO_2W
        {
            public IntPtr pServerName;
            public IntPtr pPrinterName;
            public IntPtr pShareName;
            public IntPtr pPortName;
            public IntPtr pDriverName;
            public IntPtr pComment;
            public IntPtr pLocation;
            public IntPtr pDevMode;
            public IntPtr pSepFile;
            public IntPtr pPrintProcessor;
            public IntPtr pDatatype;
            public IntPtr pParameters;
            public IntPtr pSecurityDescriptor;
            public uint Attributes;
            public uint Priority;
            public uint DefaultPriority;
            public uint StartTime;
            public uint UntilTime;
            public uint Status;
            public uint cJobs;
            public uint AveragePPM;
        }

        [DllImport("winspool.drv", EntryPoint = "OpenPrinterW", SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        private static extern bool OpenPrinter([MarshalAs(UnmanagedType.LPWStr)] string szPrinter, out IntPtr hPrinter, IntPtr pd);

        [DllImport("winspool.drv", EntryPoint = "ClosePrinter", SetLastError = true, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        private static extern bool ClosePrinter(IntPtr hPrinter);

        [DllImport("winspool.drv", EntryPoint = "GetPrinterW", SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        private static extern bool GetPrinter(IntPtr hPrinter, int dwLevel, IntPtr pPrinter, int cbBuf, out int pcbNeeded);

        [DllImport("winspool.drv", EntryPoint = "StartDocPrinterW", SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        private static extern bool StartDocPrinter(IntPtr hPrinter, int level, [In, MarshalAs(UnmanagedType.LPStruct)] DOCINFOW di);

        [DllImport("winspool.drv", EntryPoint = "EndDocPrinter", SetLastError = true, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        private static extern bool EndDocPrinter(IntPtr hPrinter);

        [DllImport("winspool.drv", EntryPoint = "StartPagePrinter", SetLastError = true, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        private static extern bool StartPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.drv", EntryPoint = "EndPagePrinter", SetLastError = true, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        private static extern bool EndPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.drv", EntryPoint = "WritePrinter", SetLastError = true, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        private static extern bool WritePrinter(IntPtr hPrinter, IntPtr pBytes, int dwCount, out int dwWritten);

        public static PrinterDetails GetPrinterDetails(string printerName)
        {
            var details = new PrinterDetails { PrinterName = printerName };
            IntPtr hPrinter = IntPtr.Zero;
            IntPtr buffer = IntPtr.Zero;

            try
            {
                if (string.IsNullOrEmpty(printerName) || !OpenPrinter(printerName, out hPrinter, IntPtr.Zero))
                {
                    return details;
                }

                int needed;
                GetPrinter(hPrinter, 2, IntPtr.Zero, 0, out needed);
                if (needed <= 0)
                {
                    return details;
                }

                buffer = Marshal.AllocHGlobal(needed);
                int bytesNeeded;
                if (GetPrinter(hPrinter, 2, buffer, needed, out bytesNeeded))
                {
                    var info = (PRINTER_INFO_2W)Marshal.PtrToStructure(buffer, typeof(PRINTER_INFO_2W));
                    details.DriverName = Marshal.PtrToStringUni(info.pDriverName) ?? string.Empty;
                    details.PortName = Marshal.PtrToStringUni(info.pPortName) ?? string.Empty;
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("No se pudieron obtener los detalles de la impresora: " + printerName, ex);
            }
            finally
            {
                if (buffer != IntPtr.Zero) Marshal.FreeHGlobal(buffer);
                if (hPrinter != IntPtr.Zero) ClosePrinter(hPrinter);
            }

            return details;
        }

        public static void SendBytesToPrinter(string printerName, byte[] bytes, string documentName)
        {
            if (bytes == null || bytes.Length == 0)
            {
                return;
            }

            IntPtr hPrinter = IntPtr.Zero;
            IntPtr pUnmanagedBytes = IntPtr.Zero;
            var docInfo = new DOCINFOW
            {
                pDocName = string.IsNullOrEmpty(documentName) ? "Clipper DOS Print" : documentName,
                pDataType = "RAW"
            };

            try
            {
                if (!OpenPrinter(printerName, out hPrinter, IntPtr.Zero))
                {
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "No se pudo abrir la impresora: " + printerName);
                }

                if (!StartDocPrinter(hPrinter, 1, docInfo))
                {
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "No se pudo iniciar el documento en la impresora.");
                }

                try
                {
                    if (!StartPagePrinter(hPrinter))
                    {
                        throw new Win32Exception(Marshal.GetLastWin32Error(), "No se pudo iniciar la página en la impresora.");
                    }

                    try
                    {
                        pUnmanagedBytes = Marshal.AllocCoTaskMem(bytes.Length);
                        Marshal.Copy(bytes, 0, pUnmanagedBytes, bytes.Length);

                        int dwWritten;
                        if (!WritePrinter(hPrinter, pUnmanagedBytes, bytes.Length, out dwWritten))
                        {
                            throw new Win32Exception(Marshal.GetLastWin32Error(), "Error al enviar los datos RAW a la impresora.");
                        }
                    }
                    finally
                    {
                        EndPagePrinter(hPrinter);
                    }
                }
                finally
                {
                    EndDocPrinter(hPrinter);
                }
            }
            finally
            {
                if (pUnmanagedBytes != IntPtr.Zero)
                {
                    Marshal.FreeCoTaskMem(pUnmanagedBytes);
                }
                if (hPrinter != IntPtr.Zero)
                {
                    ClosePrinter(hPrinter);
                }
            }
        }
    }

    internal static class WindowsPrinterAutomation
    {
        public const string CapturePrinterName = "DosPrinterLPT1";
        public const string CreatedByComment = "Creado por DosPrinter";
        private const string CaptureSharePath = @"\\127.0.0.1\DosPrinterLPT1";
        private const int RESOURCETYPE_PRINT = 2;
        private const int CONNECT_UPDATE_PROFILE = 1;
        private const uint DDD_RAW_TARGET_PATH = 0x00000001;
        private const uint DDD_REMOVE_DEFINITION = 0x00000002;

        public static string DirectLpt1FilePath
        {
            get
            {
                string spool = (AppConfig.SpoolFolder ?? AppConfig.DefaultSpoolFolder).TrimEnd('\\');
                string parent = Path.GetDirectoryName(spool);
                if (string.IsNullOrEmpty(parent))
                {
                    parent = @"C:\DosPrinter";
                }
                return Path.Combine(parent, "lpt1_direct.prn");
            }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private class NETRESOURCE
        {
            public int dwScope;
            public int dwType;
            public int dwDisplayType;
            public int dwUsage;
            public string lpLocalName;
            public string lpRemoteName;
            public string lpComment;
            public string lpProvider;
        }

        [DllImport("mpr.dll", EntryPoint = "WNetAddConnection2W", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int WNetAddConnection2(NETRESOURCE netResource, string password, string userName, int flags);

        [DllImport("mpr.dll", EntryPoint = "WNetCancelConnection2W", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int WNetCancelConnection2(string name, int flags, bool force);

        [DllImport("mpr.dll", EntryPoint = "WNetGetConnectionW", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int WNetGetConnection(string localName, StringBuilder remoteName, ref int length);

        [DllImport("kernel32.dll", EntryPoint = "DefineDosDeviceW", CharSet = CharSet.Unicode, SetLastError = true, ExactSpelling = true)]
        private static extern bool DefineDosDevice(uint dwFlags, string lpDeviceName, string lpTargetPath);

        [DllImport("kernel32.dll", EntryPoint = "QueryDosDeviceW", CharSet = CharSet.Unicode, SetLastError = true, ExactSpelling = true)]
        private static extern uint QueryDosDevice(string lpDeviceName, StringBuilder lpTargetPath, uint ucchMax);

        public static void EnsureDirectLpt1FileExists()
        {
            string filePath = DirectLpt1FilePath;
            try
            {
                string dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                if (!File.Exists(filePath))
                {
                    using (File.Create(filePath)) { }
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("No se pudo crear el archivo directo de LPT1: " + filePath, ex);
            }
        }

        public static bool IsLpt1MappedToDirectFile()
        {
            try
            {
                var target = new StringBuilder(1024);
                uint len = QueryDosDevice("LPT1", target, (uint)target.Capacity);
                if (len == 0)
                {
                    return false;
                }

                string expected = @"\??\" + DirectLpt1FilePath;
                return string.Equals(target.ToString().TrimEnd('\0'), expected, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                AppLog.Error("No se pudo consultar el destino de LPT1.", ex);
                return false;
            }
        }

        private static bool MapLpt1ToDirectFile()
        {
            try
            {
                EnsureDirectLpt1FileExists();

                // Desconectar cualquier mapeo "net use" previo en LPT1
                WNetCancelConnection2("LPT1", CONNECT_UPDATE_PROFILE, true);
                WNetCancelConnection2("LPT1", 0, true);

                // Quitar definiciones previas de DefineDosDevice en LPT1 (si existen)
                while (DefineDosDevice(DDD_REMOVE_DEFINITION, "LPT1", null)) { }

                string target = @"\??\" + DirectLpt1FilePath;
                bool ok = DefineDosDevice(DDD_RAW_TARGET_PATH, "LPT1", target);
                if (!ok)
                {
                    AppLog.Warn("DefineDosDevice falló para LPT1 -> " + target + " (código " + Marshal.GetLastWin32Error() + ")");
                }
                return ok && IsLpt1MappedToDirectFile();
            }
            catch (Exception ex)
            {
                AppLog.Error("Error al redirigir LPT1 al archivo directo.", ex);
                return false;
            }
        }

        public static bool PrinterExists(string printerName)
        {
            foreach (string p in PrinterSettings.InstalledPrinters)
            {
                if (string.Equals(p, printerName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public static string BuildRawQueueName(string basePrinterName)
        {
            string clean = basePrinterName.Replace("/", "-").Replace("\\", "-").Trim();
            if (clean.Length > 40)
            {
                clean = clean.Substring(0, 40).Trim();
            }
            return clean + " (RAW)";
        }

        public static bool CreateRawPrinterQueue(string rawPrinterName, string portName, out string errorMessage)
        {
            errorMessage = string.Empty;
            if (string.IsNullOrEmpty(portName))
            {
                errorMessage = "No se pudo detectar el puerto de la impresora.";
                return false;
            }

            string psScript = string.Format(
                "$ErrorActionPreference = 'Stop'; " +
                "if (-not (Get-PrinterDriver -Name 'Generic / Text Only' -ErrorAction SilentlyContinue)) {{ Add-PrinterDriver -Name 'Generic / Text Only' }}; " +
                "$ex = Get-Printer -Name '{0}' -ErrorAction SilentlyContinue; " +
                "if (-not $ex) {{ Add-Printer -Name '{0}' -DriverName 'Generic / Text Only' -PortName '{1}' -Comment '{2}' }} else {{ Set-Printer -Name '{0}' -PortName '{1}' -Comment '{2}' }}",
                rawPrinterName.Replace("'", "''"),
                portName.Replace("'", "''"),
                CreatedByComment);

            return RunElevatedPowerShell(psScript, out errorMessage);
        }

        /// <summary>
        /// Devuelve la carpeta real donde la impresora DosPrinterLPT1 deja los trabajos (según su puerto de archivo),
        /// o null si no se puede determinar.
        /// </summary>
        public static string GetCapturePortFolder()
        {
            PrinterDetails details = RawPrinterHelper.GetPrinterDetails(CapturePrinterName);
            string port = details.PortName;
            if (string.IsNullOrEmpty(port))
            {
                return null;
            }

            port = port.Split(',')[0].Trim();
            if (port.Length < 4 || port[1] != ':' || port[2] != '\\')
            {
                return null;
            }

            try
            {
                return Path.GetDirectoryName(port);
            }
            catch (Exception ex)
            {
                AppLog.Error("Puerto de DosPrinterLPT1 con ruta inválida: " + port, ex);
                return null;
            }
        }

        private static void SyncSpoolFolderWithCapturePort()
        {
            string portFolder = GetCapturePortFolder();
            if (string.IsNullOrEmpty(portFolder))
            {
                return;
            }

            string current = (AppConfig.SpoolFolder ?? string.Empty).TrimEnd('\\');
            if (!string.Equals(current, portFolder.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
            {
                AppLog.Warn("La carpeta de spool configurada (" + current + ") no coincide con el puerto de DosPrinterLPT1. Se usará " + portFolder);
                AppConfig.SpoolFolder = portFolder;
                AppConfig.Save();
            }
        }

        private static void EnsureFolderExists(string folder)
        {
            try
            {
                if (!Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("No se pudo crear la carpeta de spool: " + folder, ex);
            }
        }

        public static bool EnsureLpt1CaptureConfigured(bool showResultIfOk)
        {
            string spoolFolder = AppConfig.SpoolFolder;
            EnsureFolderExists(spoolFolder);
            EnsureDirectLpt1FileExists();

            // Modo compatible Clipper/Harbour: mapear LPT1 a un archivo real persistente.
            // Esto evita que ISPRINTER() en Harbour devuelva "Impresora debe estar [ON LINE]"
            // por ERROR_FILE_NOT_FOUND cuando Windows consulta LPT1 con OPEN_EXISTING.
            if (IsLpt1MappedToDirectFile() || MapLpt1ToDirectFile())
            {
                if (showResultIfOk)
                {
                    MessageBox.Show(
                        "LPT1 conectado correctamente en modo directo compatible Clipper/Harbour:\n" + DirectLpt1FilePath,
                        "DosPrinter",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                return true;
            }

            if (!PrinterExists(CapturePrinterName))
            {
                DialogResult res = MessageBox.Show(
                    "Esta PC aún no tiene configurada la impresora virtual 'DosPrinterLPT1' para capturar LPT1.\n\n" +
                    "¿Deseas configurarla automáticamente ahora? (Windows pedirá permiso de Administrador una sola vez).",
                    "DosPrinter - Configuración inicial",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (res != DialogResult.Yes)
                {
                    return false;
                }

                string portFile = Path.Combine(spoolFolder, "dos_spool.prn");
                string psScript = string.Format(
                    "$ErrorActionPreference = 'Stop'; " +
                    "$port = '{0}'; $name = 'DosPrinterLPT1'; " +
                    "if (-not (Get-PrinterPort -Name $port -ErrorAction SilentlyContinue)) {{ Add-PrinterPort -Name $port }}; " +
                    "if (-not (Get-PrinterDriver -Name 'Generic / Text Only' -ErrorAction SilentlyContinue)) {{ Add-PrinterDriver -Name 'Generic / Text Only' }}; " +
                    "$ex = Get-Printer -Name $name -ErrorAction SilentlyContinue; " +
                    "if (-not $ex) {{ Add-Printer -Name $name -DriverName 'Generic / Text Only' -PortName $port -Shared -ShareName $name -Comment '{1}' }} else {{ Set-Printer -Name $name -PortName $port -Shared $true -ShareName $name -Comment '{1}' }}; " +
                    "Start-Process 'rundll32.exe' -ArgumentList 'printui.dll,PrintUIEntry /Xs /n DosPrinterLPT1 Attributes -Queued' -Wait",
                    portFile.Replace("'", "''"),
                    CreatedByComment);

                string err;
                if (!RunElevatedPowerShell(psScript, out err))
                {
                    MessageBox.Show(
                        "No se pudo crear la impresora virtual DosPrinterLPT1:\n" + err,
                        "DosPrinter",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return false;
                }
            }

            // La carpeta vigilada siempre debe ser la del puerto real de la impresora virtual
            SyncSpoolFolderWithCapturePort();
            EnsureFolderExists(AppConfig.SpoolFolder);

            if (!IsLpt1MappedToDosPrinter())
            {
                int netCode = MapLpt1ToCapturePrinter();

                if (netCode != 0 || !IsLpt1MappedToDosPrinter())
                {
                    string netOut = netCode != 0
                        ? new Win32Exception(netCode).Message + " (código " + netCode + ")"
                        : string.Empty;
                    AppLog.Warn("No se pudo mapear LPT1 a " + CaptureSharePath + ". " + netOut);

                    bool hasPhysicalLpt1 = HasPhysicalLpt1Port();
                    var msg = new StringBuilder();
                    msg.AppendLine("No se pudo redirigir LPT1 hacia DosPrinterLPT1.");
                    if (!string.IsNullOrEmpty(netOut))
                    {
                        msg.AppendLine();
                        msg.AppendLine("Detalle de Windows:");
                        msg.AppendLine(netOut);
                    }
                    if (hasPhysicalLpt1)
                    {
                        msg.AppendLine();
                        msg.AppendLine("Se detectó un puerto paralelo físico LPT1 activo en este equipo (esto suele bloquear la captura o colgar Clipper).");
                        msg.AppendLine("Solución: Abre 'Administrador de dispositivos' > 'Puertos (COM y LPT)' > 'Puerto de impresora (LPT1)' y deshabilítalo (o cámbialo a LPT3). Luego haz clic derecho en el ícono DOS > Configuración > Re-verificar LPT1.");
                    }
                    else
                    {
                        msg.AppendLine();
                        msg.AppendLine("Verifica en Windows 11 que 'Compartir archivos e impresoras' esté activado en Configuración de uso compartido avanzado.");
                    }

                    MessageBox.Show(msg.ToString(), "DosPrinter - Error en LPT1", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
            }

            if (showResultIfOk)
            {
                MessageBox.Show(
                    "LPT1 conectado correctamente a \\\\127.0.0.1\\DosPrinterLPT1.",
                    "DosPrinter",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }

            return true;
        }

        private static bool HasPhysicalLpt1Port()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DEVICEMAP\PARALLEL PORTS", false))
                {
                    if (key == null) return false;
                    foreach (string name in key.GetValueNames())
                    {
                        object val = key.GetValue(name);
                        if (val != null && val.ToString().IndexOf("LPT1", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            return true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("No se pudo verificar si existe un puerto paralelo físico LPT1.", ex);
            }
            return false;
        }

        /// <summary>
        /// Consulta directa a Windows (sin ejecutar "net use" ni depender del idioma del sistema).
        /// </summary>
        private static bool IsLpt1MappedToDosPrinter()
        {
            try
            {
                var remote = new StringBuilder(512);
                int length = remote.Capacity;
                int rc = WNetGetConnection("LPT1", remote, ref length);
                if (rc != 0)
                {
                    // 2250 = sin mapeo; 1201 = recordado pero desconectado
                    return false;
                }

                string target = remote.ToString().TrimEnd('\\');
                return target.EndsWith("\\" + CapturePrinterName, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                AppLog.Error("No se pudo consultar el mapeo de LPT1.", ex);
                return false;
            }
        }

        /// <summary>
        /// Equivalente a "net use LPT1 \\127.0.0.1\DosPrinterLPT1 /persistent:yes". Devuelve 0 si tuvo éxito.
        /// </summary>
        private static int MapLpt1ToCapturePrinter()
        {
            try
            {
                WNetCancelConnection2("LPT1", CONNECT_UPDATE_PROFILE, true);

                var resource = new NETRESOURCE
                {
                    dwType = RESOURCETYPE_PRINT,
                    lpLocalName = "LPT1",
                    lpRemoteName = CaptureSharePath
                };
                return WNetAddConnection2(resource, null, null, CONNECT_UPDATE_PROFILE);
            }
            catch (Exception ex)
            {
                AppLog.Error("Error al mapear LPT1.", ex);
                return -1;
            }
        }

        private static bool RunElevatedPowerShell(string script, out string errorMessage)
        {
            errorMessage = string.Empty;
            try
            {
                string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
                var psi = new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -EncodedCommand " + encoded)
                {
                    UseShellExecute = true,
                    Verb = "runas",
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit();
                    if (p.ExitCode != 0)
                    {
                        errorMessage = "PowerShell finalizó con código " + p.ExitCode;
                        return false;
                    }
                    return true;
                }
            }
            catch (Win32Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }
    }

    internal static class DosTextDecoder
    {
        public static string DecodeAndClean(byte[] data, bool keepFormFeed)
        {
            if (data == null || data.Length == 0)
            {
                return string.Empty;
            }

            Encoding cp850;
            try
            {
                cp850 = Encoding.GetEncoding(850);
            }
            catch
            {
                cp850 = Encoding.ASCII;
            }

            string raw = cp850.GetString(data);
            var sb = new StringBuilder(raw.Length);

            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (c == '\r' || c == '\n' || c == '\t')
                {
                    sb.Append(c);
                }
                else if (c == '\f')
                {
                    if (keepFormFeed)
                    {
                        sb.Append(c);
                    }
                    else
                    {
                        sb.Append("\r\n--- [Salto de página] ---\r\n");
                    }
                }
                else if (c == '\x1B')
                {
                    if (i + 1 < raw.Length)
                    {
                        char next = raw[i + 1];
                        i++;
                        if ((next == '!' || next == '3' || next == 'J' || next == 'C' || next == 'l' || next == 'Q' || next == 'k' || next == 'a' || next == 'd') && i + 1 < raw.Length)
                        {
                            i++;
                        }
                    }
                }
                else if (!char.IsControl(c))
                {
                    sb.Append(c);
                }
            }

            return sb.ToString();
        }
    }

    internal static class GdiTextPrinter
    {
        public static void Print(string printerName, byte[] data, string documentName, PageOrientationOption orientation, int copies)
        {
            int count = Math.Max(1, copies);
            for (int i = 0; i < count; i++)
            {
                PrintInternal(printerName, data, documentName, orientation, null);
            }
        }

        public static void SaveToPdf(string pdfFilePath, byte[] data, string documentName, PageOrientationOption orientation)
        {
            PrintInternal("Microsoft Print to PDF", data, documentName, orientation, pdfFilePath);
        }

        private static void PrintInternal(string printerName, byte[] data, string documentName, PageOrientationOption orientation, string outputPdfPath)
        {
            string cleaned = DosTextDecoder.DecodeAndClean(data, true);
            if (string.IsNullOrEmpty(cleaned))
            {
                return;
            }

            string[] pages = cleaned.Split('\f');
            var pageLines = new List<List<string>>();
            int maxLineLength = 80;
            string longestLine = new string('M', 80);

            foreach (string page in pages)
            {
                if (string.IsNullOrWhiteSpace(page))
                {
                    continue;
                }

                string normalized = page.Replace("\r\n", "\n").Replace("\r", "\n");
                string[] lines = normalized.Split('\n');
                var list = new List<string>(lines);

                // Quitar líneas en blanco al final de la página para evitar hojas extra vacías
                while (list.Count > 0 && string.IsNullOrWhiteSpace(list[list.Count - 1]))
                {
                    list.RemoveAt(list.Count - 1);
                }

                if (list.Count == 0)
                {
                    continue;
                }

                foreach (string line in list)
                {
                    if (line.Length > maxLineLength)
                    {
                        maxLineLength = line.Length;
                        longestLine = line;
                    }
                }
                pageLines.Add(list);
            }

            if (pageLines.Count == 0)
            {
                return;
            }

            int currentSection = 0;
            int currentLine = 0;
            float computedFontSize = 0f;

            using (var doc = new PrintDocument())
            {
                doc.DocumentName = string.IsNullOrEmpty(documentName) ? "Clipper DOS Print" : documentName;
                doc.PrintController = new StandardPrintController();
                doc.PrinterSettings.PrinterName = printerName;
                if (!string.IsNullOrEmpty(outputPdfPath))
                {
                    doc.PrinterSettings.PrintToFile = true;
                    doc.PrinterSettings.PrintFileName = outputPdfPath;
                }
                doc.DefaultPageSettings.Margins = new Margins(35, 35, 35, 35);

                bool landscape;
                if (orientation == PageOrientationOption.Landscape)
                {
                    landscape = true;
                }
                else if (orientation == PageOrientationOption.Portrait)
                {
                    landscape = false;
                }
                else
                {
                    landscape = maxLineLength > 135;
                }

                doc.DefaultPageSettings.Landscape = landscape;

                float baseFontSize;
                if (landscape)
                {
                    baseFontSize = maxLineLength > 150 ? 7.5f : (maxLineLength > 115 ? 8.5f : 9.2f);
                }
                else
                {
                    baseFontSize = maxLineLength > 110 ? 7.5f : (maxLineLength > 85 ? 8.5f : 9.5f);
                }

                doc.PrintPage += delegate(object sender, PrintPageEventArgs e)
                {
                    if (computedFontSize <= 0f)
                    {
                        computedFontSize = FitFontSizeToWidth(e.Graphics, longestLine, baseFontSize, e.MarginBounds.Width);
                    }

                    using (var font = new Font("Consolas", computedFontSize, FontStyle.Regular))
                    {
                        float lineHeight = font.GetHeight(e.Graphics);
                        float y = e.MarginBounds.Top;
                        float x = e.MarginBounds.Left;
                        float bottom = e.MarginBounds.Bottom;
                        var pageBlock = new StringBuilder();

                        while (currentSection < pageLines.Count)
                        {
                            List<string> lines = pageLines[currentSection];
                            while (currentLine < lines.Count)
                            {
                                if (pageBlock.Length > 0 && y + lineHeight > bottom)
                                {
                                    e.Graphics.DrawString(pageBlock.ToString(), font, Brushes.Black, x, e.MarginBounds.Top);
                                    e.HasMorePages = true;
                                    return;
                                }

                                pageBlock.AppendLine(lines[currentLine]);
                                y += lineHeight;
                                currentLine++;
                            }

                            currentSection++;
                            currentLine = 0;

                            if (currentSection < pageLines.Count)
                            {
                                e.Graphics.DrawString(pageBlock.ToString(), font, Brushes.Black, x, e.MarginBounds.Top);
                                e.HasMorePages = true;
                                return;
                            }
                        }

                        if (pageBlock.Length > 0)
                        {
                            e.Graphics.DrawString(pageBlock.ToString(), font, Brushes.Black, x, e.MarginBounds.Top);
                        }
                        e.HasMorePages = false;
                    }
                };

                doc.Print();
            }
        }

        private static float FitFontSizeToWidth(Graphics g, string sampleLine, float initialSize, float maxWidth)
        {
            const float minSize = 5.5f;
            float size = initialSize;
            if (string.IsNullOrEmpty(sampleLine) || maxWidth <= 10f)
            {
                return size;
            }

            using (var probeFont = new Font("Consolas", initialSize, FontStyle.Regular))
            {
                float measured = g.MeasureString(sampleLine, probeFont, int.MaxValue, StringFormat.GenericDefault).Width;
                if (measured <= maxWidth)
                {
                    return initialSize;
                }

                size = (float)Math.Floor((initialSize * (maxWidth / measured) * 0.98f) * 10f) / 10f;
                if (size < minSize)
                {
                    size = minSize;
                }
            }

            // Ajuste fino para garantizar que quepa dentro del margen real
            while (size > minSize)
            {
                using (var testFont = new Font("Consolas", size, FontStyle.Regular))
                {
                    float w = g.MeasureString(sampleLine, testFont, int.MaxValue, StringFormat.GenericDefault).Width;
                    if (w <= maxWidth)
                    {
                        break;
                    }
                }
                size -= 0.2f;
            }

            return Math.Max(minSize, size);
        }
    }

    internal static class AppLog
    {
        private static readonly object LogLock = new object();
        private const long MaxLogBytes = 512 * 1024;

        private static string LogPath
        {
            get
            {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                string dir = Path.Combine(appData, "DosPrinter");
                return Path.Combine(dir, "dosprinter.log");
            }
        }

        public static void Info(string message)
        {
            Write("INFO", message);
        }

        public static void Warn(string message)
        {
            Write("WARN", message);
        }

        public static void Error(string message, Exception ex)
        {
            string full = ex == null ? message : (message + " | " + ex.GetType().Name + ": " + ex.Message);
            Write("ERROR", full);
        }

        private static void Write(string level, string message)
        {
            try
            {
                lock (LogLock)
                {
                    string path = LogPath;
                    string dir = Path.GetDirectoryName(path);
                    if (!Directory.Exists(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }

                    if (File.Exists(path))
                    {
                        var fi = new FileInfo(path);
                        if (fi.Length > MaxLogBytes)
                        {
                            string oldPath = path + ".old";
                            if (File.Exists(oldPath))
                            {
                                File.Delete(oldPath);
                            }
                            File.Move(path, oldPath);
                        }
                    }

                    string line = string.Format(
                        "{0:yyyy-MM-dd HH:mm:ss.fff} [{1}] {2}{3}",
                        DateTime.Now,
                        level,
                        message,
                        Environment.NewLine);
                    File.AppendAllText(path, line, Encoding.UTF8);
                }
            }
            catch
            {
                // El logging nunca debe interrumpir la aplicación
            }
        }
    }

    internal static class AppConfig
    {
        private static readonly Dictionary<string, PrintMode> PrinterModes = new Dictionary<string, PrintMode>(StringComparer.OrdinalIgnoreCase);
        private static string _resolvedConfigPath;

        private static string PrimaryConfigPath
        {
            get
            {
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                return Path.Combine(exeDir, "DosPrinter.ini");
            }
        }

        private static string FallbackConfigPath
        {
            get
            {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                return Path.Combine(Path.Combine(appData, "DosPrinter"), "DosPrinter.ini");
            }
        }

        private static string ConfigPath
        {
            get
            {
                if (!string.IsNullOrEmpty(_resolvedConfigPath))
                {
                    return _resolvedConfigPath;
                }

                string primary = PrimaryConfigPath;
                if (File.Exists(primary))
                {
                    _resolvedConfigPath = primary;
                    return _resolvedConfigPath;
                }

                string fallback = FallbackConfigPath;
                if (File.Exists(fallback))
                {
                    _resolvedConfigPath = fallback;
                    return _resolvedConfigPath;
                }

                _resolvedConfigPath = primary;
                return _resolvedConfigPath;
            }
        }

        public static string DefaultSpoolFolder
        {
            get { return @"C:\DosPrinter\Spool"; }
        }

        public static string SpoolFolder { get; set; }
        public static string LastPrinter { get; set; }
        public static string LastRawPrinter { get; set; }
        public static string LastGdiPrinter { get; set; }
        public static PageOrientationOption LastOrientation { get; set; }

        public static void Load()
        {
            SpoolFolder = DefaultSpoolFolder;
            LastPrinter = string.Empty;
            LastRawPrinter = string.Empty;
            LastGdiPrinter = string.Empty;
            LastOrientation = PageOrientationOption.Auto;
            PrinterModes.Clear();

            string path = ConfigPath;
            if (!File.Exists(path))
            {
                return;
            }

            try
            {
                foreach (string rawLine in File.ReadAllLines(path, Encoding.UTF8))
                {
                    string line = rawLine.Trim();
                    if (string.IsNullOrEmpty(line) || line.StartsWith("#") || line.StartsWith(";"))
                    {
                        continue;
                    }
                    int idx = line.IndexOf('=');
                    if (idx <= 0)
                    {
                        continue;
                    }
                    string key = line.Substring(0, idx).Trim();
                    string val = line.Substring(idx + 1).Trim();
                    if (string.Equals(key, "SpoolFolder", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(val))
                    {
                        SpoolFolder = val;
                    }
                    else if (string.Equals(key, "LastPrinter", StringComparison.OrdinalIgnoreCase))
                    {
                        LastPrinter = val;
                    }
                    else if (string.Equals(key, "LastRawPrinter", StringComparison.OrdinalIgnoreCase))
                    {
                        LastRawPrinter = val;
                    }
                    else if (string.Equals(key, "LastGdiPrinter", StringComparison.OrdinalIgnoreCase))
                    {
                        LastGdiPrinter = val;
                    }
                    else if (string.Equals(key, "LastOrientation", StringComparison.OrdinalIgnoreCase))
                    {
                        PageOrientationOption parsed;
                        if (Enum.TryParse(val, true, out parsed))
                        {
                            LastOrientation = parsed;
                        }
                    }
                    else if (key.StartsWith("Mode:", StringComparison.OrdinalIgnoreCase))
                    {
                        string printer = key.Substring(5).Trim();
                        if (!string.IsNullOrEmpty(printer))
                        {
                            PrintMode mode = string.Equals(val, "RAW", StringComparison.OrdinalIgnoreCase)
                                ? PrintMode.Raw
                                : PrintMode.GdiText;
                            PrinterModes[printer] = mode;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("Error al leer DosPrinter.ini desde " + path, ex);
            }
        }

        public static PrintMode GetRecommendedMode(string printerName)
        {
            if (string.IsNullOrEmpty(printerName))
            {
                return PrintMode.GdiText;
            }

            PrintMode saved;
            if (PrinterModes.TryGetValue(printerName, out saved))
            {
                return saved;
            }

            return GuessModeFromName(printerName);
        }

        private static readonly Regex NameTokenSplitter = new Regex(@"[^\p{L}\p{N}\-]+", RegexOptions.Compiled);
        private static readonly Regex RawModelToken = new Regex(@"^(ML|LX|FX|LQ|DFX|TSP)-?\d", RegexOptions.Compiled);

        private static readonly HashSet<string> GdiWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "POSTSCRIPT", "PS", "PCL", "PCL5", "PCL6", "XPS", "PDF", "LASER", "LASERJET", "INKJET", "DESKJET", "OFFICEJET"
        };

        private static readonly HashSet<string> RawWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "OKIDATA", "MICROLINE", "POS", "ZEBRA", "BIXOLON", "STAR", "MATRICIAL", "MATRIZ",
            "TERMICA", "TÉRMICA", "THERMAL", "RECEIPT", "TICKET", "9PIN", "24PIN", "DOTMATRIX"
        };

        /// <summary>
        /// Sugiere el modo según el nombre, comparando palabras completas (no fragmentos),
        /// para que "PostScript" no se confunda con "POS" ni una láser OKI con una matricial.
        /// </summary>
        private static PrintMode GuessModeFromName(string printerName)
        {
            string upper = printerName.ToUpperInvariant().Trim();
            if (upper.EndsWith("(RAW)") || upper.Contains("TEXT ONLY"))
            {
                return PrintMode.Raw;
            }

            string[] tokens = NameTokenSplitter.Split(upper);

            foreach (string token in tokens)
            {
                if (GdiWords.Contains(token) || AnyPartIn(token, GdiWords))
                {
                    return PrintMode.GdiText;
                }
            }

            foreach (string token in tokens)
            {
                if (token.Length == 0)
                {
                    continue;
                }
                if (RawWords.Contains(token) || AnyPartIn(token, RawWords) || token.StartsWith("TM-") || RawModelToken.IsMatch(token))
                {
                    return PrintMode.Raw;
                }
            }

            return PrintMode.GdiText;
        }

        private static bool AnyPartIn(string token, HashSet<string> words)
        {
            if (token.IndexOf('-') < 0)
            {
                return false;
            }
            foreach (string part in token.Split('-'))
            {
                if (part.Length > 0 && words.Contains(part))
                {
                    return true;
                }
            }
            return false;
        }

        public static void SetPrinterMode(string printerName, PrintMode mode)
        {
            if (!string.IsNullOrEmpty(printerName))
            {
                PrinterModes[printerName] = mode;
            }
        }

        public static void Save()
        {
            var sb = new StringBuilder();
            sb.AppendLine("SpoolFolder=" + SpoolFolder);
            sb.AppendLine("LastPrinter=" + (LastPrinter ?? string.Empty));
            sb.AppendLine("LastRawPrinter=" + (LastRawPrinter ?? string.Empty));
            sb.AppendLine("LastGdiPrinter=" + (LastGdiPrinter ?? string.Empty));
            sb.AppendLine("LastOrientation=" + LastOrientation);
            foreach (var kv in PrinterModes)
            {
                sb.AppendLine("Mode:" + kv.Key + "=" + (kv.Value == PrintMode.Raw ? "RAW" : "GDI"));
            }

            string content = sb.ToString();
            string target = ConfigPath;

            if (TryWriteAtomic(target, content))
            {
                return;
            }

            string fallback = FallbackConfigPath;
            if (!string.Equals(target, fallback, StringComparison.OrdinalIgnoreCase))
            {
                if (TryWriteAtomic(fallback, content))
                {
                    _resolvedConfigPath = fallback;
                    AppLog.Warn("DosPrinter.ini no se pudo escribir en la carpeta del ejecutable; se usará " + fallback);
                }
            }
        }

        private static bool TryWriteAtomic(string path, string content)
        {
            string tmpPath = path + ".tmp";
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                File.WriteAllText(tmpPath, content, Encoding.UTF8);
                if (File.Exists(path))
                {
                    File.Replace(tmpPath, path, null);
                }
                else
                {
                    File.Move(tmpPath, path);
                }
                return true;
            }
            catch (Exception ex)
            {
                AppLog.Error("No se pudo guardar DosPrinter.ini en " + path, ex);
                try
                {
                    if (File.Exists(tmpPath))
                    {
                        File.Delete(tmpPath);
                    }
                }
                catch
                {
                }
                return false;
            }
        }
    }

    internal sealed class PrinterSelectorForm : Form
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, [MarshalAs(UnmanagedType.LPWStr)] string lParam);
        private const int EM_SETCUEBANNER = 0x1501;

        private readonly List<string> _allPrinters = new List<string>();
        private readonly byte[] _rawData;
        private readonly TextBox _searchBox;
        private readonly Button _refreshPrintersButton;
        private readonly ListBox _printerList;
        private readonly RadioButton _rawRadio;
        private readonly RadioButton _gdiRadio;
        private readonly ComboBox _orientationCombo;
        private readonly Label _orientationLabel;
        private readonly NumericUpDown _copiesInput;
        private readonly TextBox _previewBox;
        private readonly Label _infoLabel;
        private readonly Button _saveTxtButton;
        private readonly Button _savePdfButton;
        private readonly Button _printButton;
        private readonly Button _cancelButton;

        public string SelectedPrinter
        {
            get { return _printerList.SelectedItem as string; }
        }

        public PrintMode SelectedMode
        {
            get { return _rawRadio.Checked ? PrintMode.Raw : PrintMode.GdiText; }
        }

        public int SelectedCopies
        {
            get { return (int)_copiesInput.Value; }
        }

        public PageOrientationOption SelectedOrientation
        {
            get
            {
                switch (_orientationCombo.SelectedIndex)
                {
                    case 1: return PageOrientationOption.Portrait;
                    case 2: return PageOrientationOption.Landscape;
                    default: return PageOrientationOption.Auto;
                }
            }
        }

        public PrinterSelectorForm(string jobName, byte[] data, string preferredPrinter)
        {
            _rawData = data;

            Text = "DosPrinter - Seleccionar Impresora";
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            Size = new Size(720, 620);
            MinimumSize = new Size(630, 560);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimizeBox = false;
            TopMost = true;
            ShowInTaskbar = true;
            KeyPreview = true;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(244, 246, 250);
            Font = new Font("Segoe UI", 9.5f);

            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 60,
                BackColor = Color.FromArgb(15, 35, 95)
            };

            headerPanel.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                var badgeRect = new Rectangle(18, 13, 38, 34);
                using (var bg = new SolidBrush(Color.FromArgb(24, 58, 138)))
                using (var border = new Pen(Color.FromArgb(56, 189, 248), 1.5f))
                using (var green = new SolidBrush(Color.FromArgb(74, 222, 128)))
                using (var dosFont = new Font("Segoe UI", 9.5f, FontStyle.Bold))
                {
                    e.Graphics.FillRectangle(bg, badgeRect);
                    e.Graphics.DrawRectangle(border, badgeRect);
                    TextRenderer.DrawText(
                        e.Graphics,
                        "DOS",
                        dosFont,
                        new Rectangle(badgeRect.X, badgeRect.Y + 1, badgeRect.Width, 24),
                        Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    e.Graphics.FillRectangle(green, badgeRect.X + 6, badgeRect.Bottom - 6, badgeRect.Width - 12, 2);
                }
            };

            var titleLabel = new Label
            {
                Location = new Point(66, 10),
                Size = new Size(620, 23),
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 11.5f, FontStyle.Bold),
                Text = "Seleccionar impresora de destino",
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            _infoLabel = new Label
            {
                Location = new Point(66, 33),
                Size = new Size(620, 18),
                ForeColor = Color.FromArgb(186, 210, 255),
                Font = new Font("Segoe UI", 8.8f),
                Text = string.Format("Trabajo: {0}  •  {1:N0} bytes", jobName, data.Length),
                AutoEllipsis = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            headerPanel.Controls.Add(titleLabel);
            headerPanel.Controls.Add(_infoLabel);

            var searchLabel = new Label
            {
                Location = new Point(18, 75),
                Size = new Size(60, 22),
                ForeColor = Color.FromArgb(51, 65, 85),
                Font = new Font("Segoe UI Semibold", 9.2f),
                Text = "Buscar:"
            };

            var searchBorder = new Panel
            {
                Location = new Point(80, 72),
                Size = new Size(522, 26),
                Padding = new Padding(1),
                BackColor = Color.FromArgb(203, 213, 225),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            _searchBox = new TextBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 9.8f)
            };
            searchBorder.Controls.Add(_searchBox);

            _searchBox.HandleCreated += delegate
            {
                SendMessage(_searchBox.Handle, EM_SETCUEBANNER, (IntPtr)1, "Escribe para filtrar impresoras...");
            };

            _refreshPrintersButton = new Button
            {
                Text = "Actualizar",
                Location = new Point(608, 72),
                Size = new Size(78, 26),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(51, 65, 85),
                Font = new Font("Segoe UI", 8.5f),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _refreshPrintersButton.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            _refreshPrintersButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(241, 245, 249);

            var listBorder = new Panel
            {
                Location = new Point(18, 104),
                Size = new Size(668, 148),
                Padding = new Padding(1),
                BackColor = Color.FromArgb(203, 213, 225),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            _printerList = new ListBox
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.8f),
                BorderStyle = BorderStyle.None,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 25,
                IntegralHeight = false
            };
            listBorder.Controls.Add(_printerList);

            _printerList.DrawItem += delegate(object sender, DrawItemEventArgs e)
            {
                if (e.Index < 0 || e.Index >= _printerList.Items.Count) return;
                bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
                Color bgColor = selected
                    ? Color.FromArgb(30, 100, 200)
                    : (e.Index % 2 == 0 ? Color.White : Color.FromArgb(249, 250, 252));
                Color textColor = selected ? Color.White : Color.FromArgb(30, 41, 59);

                using (var bgBrush = new SolidBrush(bgColor))
                {
                    e.Graphics.FillRectangle(bgBrush, e.Bounds);
                }

                string itemText = _printerList.Items[e.Index].ToString();
                PrintMode itemMode = AppConfig.GetRecommendedMode(itemText);
                bool isRaw = itemMode == PrintMode.Raw;

                // Dibujar etiqueta RAW / Windows a la derecha
                int badgeW = isRaw ? 44 : 64;
                var badgeRect = new Rectangle(e.Bounds.Right - badgeW - 8, e.Bounds.Y + 4, badgeW, e.Bounds.Height - 8);
                Color badgeBg = selected
                    ? (isRaw ? Color.FromArgb(59, 130, 246) : Color.FromArgb(71, 85, 105))
                    : (isRaw ? Color.FromArgb(219, 234, 254) : Color.FromArgb(241, 245, 249));
                Color badgeFg = selected
                    ? Color.White
                    : (isRaw ? Color.FromArgb(30, 64, 175) : Color.FromArgb(71, 85, 105));

                using (var badgeBrush = new SolidBrush(badgeBg))
                using (var badgeFont = new Font("Segoe UI Semibold", 7.8f, FontStyle.Bold))
                {
                    e.Graphics.FillRectangle(badgeBrush, badgeRect);
                    TextRenderer.DrawText(
                        e.Graphics,
                        isRaw ? "RAW" : "Windows",
                        badgeFont,
                        badgeRect,
                        badgeFg,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }

                TextRenderer.DrawText(
                    e.Graphics,
                    itemText,
                    e.Font,
                    new Rectangle(e.Bounds.X + 8, e.Bounds.Y + 2, e.Bounds.Width - badgeW - 22, e.Bounds.Height - 4),
                    textColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            };

            var modeCard = new Panel
            {
                Location = new Point(18, 260),
                Size = new Size(668, 84),
                BackColor = Color.White,
                BorderStyle = BorderStyle.None,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            modeCard.Resize += delegate { modeCard.Invalidate(); };
            modeCard.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var pen = new Pen(Color.FromArgb(203, 213, 225)))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, modeCard.Width - 1, modeCard.Height - 1);
                }
            };

            var modeTitle = new Label
            {
                Text = "Modo de impresión",
                Location = new Point(12, 7),
                AutoSize = true,
                ForeColor = Color.FromArgb(71, 85, 105),
                Font = new Font("Segoe UI Semibold", 8.8f)
            };

            _rawRadio = new RadioButton
            {
                Text = "RAW directo (Okidata / Matricial / Térmica)",
                Location = new Point(14, 29),
                AutoSize = true,
                ForeColor = Color.FromArgb(15, 23, 42)
            };

            _gdiRadio = new RadioButton
            {
                Text = "Texto Windows (Red / Láser / PDF)",
                Location = new Point(320, 29),
                AutoSize = true,
                ForeColor = Color.FromArgb(15, 23, 42)
            };

            _orientationLabel = new Label
            {
                Text = "Orientación (Texto Windows):",
                Location = new Point(14, 55),
                AutoSize = true,
                ForeColor = Color.FromArgb(71, 85, 105)
            };

            _orientationCombo = new ComboBox
            {
                Location = new Point(206, 52),
                Size = new Size(195, 24),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _orientationCombo.Items.Add("Automática (según ancho)");
            _orientationCombo.Items.Add("Vertical (Retrato)");
            _orientationCombo.Items.Add("Horizontal (Apaisado)");
            _orientationCombo.SelectedIndex = (int)AppConfig.LastOrientation;

            var copiesLabel = new Label
            {
                Text = "Copias:",
                Location = new Point(414, 55),
                AutoSize = true,
                ForeColor = Color.FromArgb(71, 85, 105)
            };

            _copiesInput = new NumericUpDown
            {
                Location = new Point(468, 52),
                Size = new Size(56, 24),
                Minimum = 1,
                Maximum = 99,
                Value = 1
            };

            modeCard.Controls.Add(modeTitle);
            modeCard.Controls.Add(_rawRadio);
            modeCard.Controls.Add(_gdiRadio);
            modeCard.Controls.Add(_orientationLabel);
            modeCard.Controls.Add(_orientationCombo);
            modeCard.Controls.Add(copiesLabel);
            modeCard.Controls.Add(_copiesInput);

            var previewLabel = new Label
            {
                Location = new Point(18, 350),
                AutoSize = true,
                ForeColor = Color.FromArgb(51, 65, 85),
                Font = new Font("Segoe UI Semibold", 9f),
                Text = "Vista previa del documento:"
            };

            int previewLen = Math.Min(data.Length, 24576);
            byte[] previewBytes = new byte[previewLen];
            Array.Copy(data, 0, previewBytes, 0, previewLen);

            var previewBorder = new Panel
            {
                Location = new Point(18, 372),
                Size = new Size(668, 152),
                Padding = new Padding(1),
                BackColor = Color.FromArgb(203, 213, 225),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            var previewInner = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(8, 6, 4, 4),
                BackColor = Color.FromArgb(252, 253, 255)
            };

            _previewBox = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Both,
                WordWrap = false,
                BorderStyle = BorderStyle.None,
                Font = new Font("Consolas", 9.5f),
                BackColor = Color.FromArgb(252, 253, 255),
                ForeColor = Color.FromArgb(15, 23, 42),
                Text = DosTextDecoder.DecodeAndClean(previewBytes, false)
            };
            previewInner.Controls.Add(_previewBox);
            previewBorder.Controls.Add(previewInner);

            _saveTxtButton = new Button
            {
                Text = "Guardar .TXT",
                Location = new Point(18, 534),
                Size = new Size(112, 34),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(51, 65, 85),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            _saveTxtButton.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            _saveTxtButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(241, 245, 249);

            _savePdfButton = new Button
            {
                Text = "Guardar .PDF",
                Location = new Point(138, 534),
                Size = new Size(114, 34),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(185, 28, 28),
                Font = new Font("Segoe UI Semibold", 9.2f),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            _savePdfButton.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            _savePdfButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(254, 242, 242);

            _printButton = new Button
            {
                Text = "Imprimir (Enter)",
                Location = new Point(432, 534),
                Size = new Size(140, 34),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(30, 100, 200),
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.OK,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right
            };
            _printButton.FlatAppearance.BorderSize = 0;
            _printButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(29, 78, 216);

            _cancelButton = new Button
            {
                Text = "Cancelar (Esc)",
                Location = new Point(580, 534),
                Size = new Size(106, 34),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(71, 85, 105),
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.Cancel,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right
            };
            _cancelButton.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            _cancelButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(241, 245, 249);

            AcceptButton = _printButton;
            CancelButton = _cancelButton;

            Controls.Add(headerPanel);
            Controls.Add(searchLabel);
            Controls.Add(searchBorder);
            Controls.Add(_refreshPrintersButton);
            Controls.Add(listBorder);
            Controls.Add(modeCard);
            Controls.Add(previewLabel);
            Controls.Add(previewBorder);
            Controls.Add(_saveTxtButton);
            Controls.Add(_savePdfButton);
            Controls.Add(_printButton);
            Controls.Add(_cancelButton);

            _searchBox.TextChanged += delegate
            {
                ApplyPrinterFilter(_searchBox.Text, null);
            };

            _searchBox.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Down && _printerList.Items.Count > 0)
                {
                    int next = Math.Min(_printerList.SelectedIndex + 1, _printerList.Items.Count - 1);
                    _printerList.SelectedIndex = next;
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.Up && _printerList.Items.Count > 0)
                {
                    int prev = Math.Max(_printerList.SelectedIndex - 1, 0);
                    _printerList.SelectedIndex = prev;
                    e.Handled = true;
                }
            };

            _printerList.SelectedIndexChanged += delegate
            {
                UpdateModeForSelectedPrinter();
            };

            _rawRadio.CheckedChanged += delegate
            {
                UpdateOrientationEnabled();
            };

            _gdiRadio.CheckedChanged += delegate
            {
                UpdateOrientationEnabled();
            };

            _saveTxtButton.Click += OnSaveTxtClick;
            _savePdfButton.Click += OnSavePdfClick;
            _refreshPrintersButton.Click += delegate
            {
                LoadAllPrinters(SelectedPrinter, true);
                ApplyPrinterFilter(_searchBox.Text, SelectedPrinter);
            };

            KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.F5)
                {
                    LoadAllPrinters(SelectedPrinter, true);
                    ApplyPrinterFilter(_searchBox.Text, SelectedPrinter);
                    e.Handled = true;
                }
            };

            LoadAllPrinters(preferredPrinter, false);

            _printerList.DoubleClick += delegate
            {
                if (_printerList.SelectedItem != null)
                {
                    DialogResult = DialogResult.OK;
                    Close();
                }
            };

            Shown += delegate
            {
                ApplyResponsiveVerticalLayout(listBorder, modeCard, previewLabel, previewBorder);
                Activate();
                _searchBox.Focus();
            };

            Resize += delegate
            {
                ApplyResponsiveVerticalLayout(listBorder, modeCard, previewLabel, previewBorder);
            };
        }

        private void ApplyResponsiveVerticalLayout(Panel listBorder, Panel modeCard, Label previewLabel, Panel previewBorder)
        {
            if (WindowState == FormWindowState.Minimized)
            {
                return;
            }

            const int listTop = 104;
            const int gapListToMode = 8;
            const int gapModeToPreviewLabel = 6;
            const int previewLabelHeight = 18;
            const int gapLabelToPreview = 4;
            const int gapPreviewToButtons = 10;

            int bottomLimit = _printButton.Top - gapPreviewToButtons;
            int middleBlockHeight = gapListToMode + modeCard.Height + gapModeToPreviewLabel + previewLabelHeight + gapLabelToPreview;
            int available = bottomLimit - listTop - middleBlockHeight;
            if (available < 200)
            {
                return;
            }

            // Al agrandar la ventana, ~40% del alto útil va a la lista de impresoras (tope 320px) y el resto a la vista previa.
            // En el tamaño inicial (~300px disponibles) mantiene la proporción original (~148px / ~152px).
            int listHeight = available <= 320
                ? (int)Math.Round(available * 0.49)
                : Math.Min(320, (int)Math.Round(available * 0.42));
            listHeight = Math.Max(110, listHeight);
            int previewHeight = Math.Max(90, available - listHeight);

            SuspendLayout();
            listBorder.Height = listHeight;
            modeCard.Top = listBorder.Bottom + gapListToMode;
            previewLabel.Top = modeCard.Bottom + gapModeToPreviewLabel;
            previewBorder.Top = previewLabel.Bottom + gapLabelToPreview;
            previewBorder.Height = previewHeight;
            ResumeLayout(true);
        }

        private void OnSaveTxtClick(object sender, EventArgs e)
        {
            using (var dlg = new SaveFileDialog())
            {
                dlg.Title = "Guardar impresión como archivo de texto";
                dlg.Filter = "Archivo de texto (*.txt)|*.txt|Todos los archivos (*.*)|*.*";
                dlg.FileName = "impresion_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".txt";
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    string cleanText = DosTextDecoder.DecodeAndClean(_rawData, false);
                    File.WriteAllText(dlg.FileName, cleanText, Encoding.UTF8);
                    MessageBox.Show("Archivo guardado correctamente:\n" + dlg.FileName, "DosPrinter", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private void OnSavePdfClick(object sender, EventArgs e)
        {
            if (!WindowsPrinterAutomation.PrinterExists("Microsoft Print to PDF"))
            {
                MessageBox.Show(
                    "No se encontró la impresora 'Microsoft Print to PDF' en este Windows.",
                    "DosPrinter",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            using (var dlg = new SaveFileDialog())
            {
                dlg.Title = "Guardar impresión como PDF";
                dlg.Filter = "Archivo PDF (*.pdf)|*.pdf";
                dlg.FileName = "impresion_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".pdf";
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        GdiTextPrinter.SaveToPdf(dlg.FileName, _rawData, Path.GetFileName(dlg.FileName), SelectedOrientation);
                        MessageBox.Show("PDF guardado correctamente:\n" + dlg.FileName, "DosPrinter", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error al generar el PDF:\n" + ex.Message, "DosPrinter", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void UpdateOrientationEnabled()
        {
            bool isGdi = _gdiRadio.Checked;
            _orientationLabel.Enabled = isGdi;
            _orientationCombo.Enabled = isGdi;
        }

        private void UpdateModeForSelectedPrinter()
        {
            string printer = SelectedPrinter;
            PrintMode mode = AppConfig.GetRecommendedMode(printer);
            if (mode == PrintMode.Raw)
            {
                _rawRadio.Checked = true;
            }
            else
            {
                _gdiRadio.Checked = true;
            }
            UpdateOrientationEnabled();
        }

        private void LoadAllPrinters(string preferredPrinter, bool forceRefresh)
        {
            string defaultPrinter;
            List<string> cached = PrinterCache.GetPrinters(out defaultPrinter, forceRefresh);

            _allPrinters.Clear();
            _allPrinters.AddRange(cached);

            string resolvedPreferred = preferredPrinter;
            if (!string.IsNullOrEmpty(resolvedPreferred))
            {
                string rawPair = WindowsPrinterAutomation.BuildRawQueueName(resolvedPreferred);
                if (_allPrinters.Contains(rawPair))
                {
                    resolvedPreferred = rawPair;
                }
            }

            string initialSelection = !string.IsNullOrEmpty(resolvedPreferred) ? resolvedPreferred : defaultPrinter;
            ApplyPrinterFilter(string.Empty, initialSelection);
        }

        private void ApplyPrinterFilter(string filter, string preferredSelection)
        {
            string previous = preferredSelection ?? SelectedPrinter;
            string term = (filter ?? string.Empty).Trim();

            _printerList.BeginUpdate();
            _printerList.Items.Clear();

            foreach (string printer in _allPrinters)
            {
                if (string.IsNullOrEmpty(term) || printer.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _printerList.Items.Add(printer);
                }
            }
            _printerList.EndUpdate();

            if (_printerList.Items.Count == 0)
            {
                _printButton.Enabled = false;
                return;
            }

            _printButton.Enabled = true;
            int idx = -1;
            if (!string.IsNullOrEmpty(previous))
            {
                idx = _printerList.FindStringExact(previous);
            }
            _printerList.SelectedIndex = idx >= 0 ? idx : 0;
            UpdateModeForSelectedPrinter();
        }
    }

    internal sealed class SpoolTrayApplication : ApplicationContext
    {
        private readonly NotifyIcon _trayIcon;
        private readonly ToolStripMenuItem _headerItem;
        private readonly ToolStripMenuItem _reprintItem;
        private readonly ToolStripMenuItem _historyMenuItem;
        private readonly ToolStripMenuItem _startupItem;
        private FileSystemWatcher _watcher;
        private FileSystemWatcher _directWatcher;
        private readonly object _queueLock = new object();
        private readonly HashSet<string> _queuedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Queue<string> _fileQueue = new Queue<string>();
        private bool _isProcessingQueue;
        private int _isProcessingDirectFile;
        private readonly HashSet<string> _warnedLockedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly System.Windows.Forms.Timer _sweepTimer;
        private readonly Control _uiInvoker;
        private static Control _sharedUiInvoker;

        private const int MaxHistoryCount = 10;
        private const int MaxHistoryEntryBytes = 2 * 1024 * 1024;
        private const int MaxHistoryTotalBytes = 10 * 1024 * 1024;
        private readonly List<PrintHistoryEntry> _history = new List<PrintHistoryEntry>();
        private static byte[] _lastJobData;
        private static string _lastJobName;

        public SpoolTrayApplication()
        {
            _uiInvoker = new Control();
            _uiInvoker.CreateControl();
            _sharedUiInvoker = _uiInvoker;

            bool lpt1Ready = WindowsPrinterAutomation.EnsureLpt1CaptureConfigured(false);
            PrinterCache.WarmUpAsync();

            var menu = new ContextMenuStrip
            {
                Renderer = new ModernTrayMenuRenderer(),
                Font = new Font("Segoe UI", 9.5f),
                ShowImageMargin = true,
                Padding = new Padding(0, 0, 0, 4)
            };

            _headerItem = new ToolStripMenuItem("DosPrinter  •  LPT1 Verificando...")
            {
                Enabled = false,
                Tag = "HEADER",
                AutoSize = false,
                Height = 32,
                Width = 260
            };
            menu.Items.Add(_headerItem);

            _reprintItem = new ToolStripMenuItem("Reimprimir último trabajo", TrayMenuIcons.CreateReprintIcon(), OnReprintLastJob)
            {
                Enabled = false,
                Padding = new Padding(0, 4, 0, 4)
            };
            _historyMenuItem = new ToolStripMenuItem("Historial reciente (Reimprimir)", TrayMenuIcons.CreateHistoryIcon())
            {
                Enabled = false,
                Padding = new Padding(0, 4, 0, 4)
            };
            var printManualItem = new ToolStripMenuItem("Imprimir archivo ahora...", TrayMenuIcons.CreateFileIcon(), OnPrintManualFile)
            {
                Padding = new Padding(0, 4, 0, 4)
            };

            menu.Items.Add(_reprintItem);
            menu.Items.Add(_historyMenuItem);
            menu.Items.Add(printManualItem);
            menu.Items.Add(new ToolStripSeparator());

            var configMenu = new ToolStripMenuItem("Configuración", TrayMenuIcons.CreateSettingsIcon())
            {
                Padding = new Padding(0, 4, 0, 4)
            };
            configMenu.DropDownItems.Add(new ToolStripMenuItem("Abrir carpeta de Spool", null, OnOpenSpoolFolder) { Padding = new Padding(0, 3, 0, 3) });
            configMenu.DropDownItems.Add(new ToolStripMenuItem("Re-verificar LPT1", null, OnReverifyLpt1) { Padding = new Padding(0, 3, 0, 3) });
            configMenu.DropDownItems.Add(new ToolStripSeparator());

            _startupItem = new ToolStripMenuItem("Iniciar automáticamente con Windows", null, OnToggleStartup)
            {
                Checked = StartupManager.IsEnabled(),
                Padding = new Padding(0, 3, 0, 3)
            };
            configMenu.DropDownItems.Add(_startupItem);
            menu.Items.Add(configMenu);

            menu.Items.Add(new ToolStripSeparator());
            var exitItem = new ToolStripMenuItem("Salir", TrayMenuIcons.CreateExitIcon(), OnExit)
            {
                Padding = new Padding(0, 4, 0, 4)
            };
            menu.Items.Add(exitItem);

            Icon appIcon = SystemIcons.Application;
            try
            {
                Icon extracted = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (extracted != null) appIcon = extracted;
            }
            catch (Exception ex)
            {
                AppLog.Error("No se pudo extraer el ícono del ejecutable.", ex);
            }

            _trayIcon = new NotifyIcon
            {
                Icon = appIcon,
                Text = "DosPrinter - Esperando impresiones de Clipper",
                ContextMenuStrip = menu,
                Visible = true
            };

            EnsureSpoolFolderAndStartWatcher();
            UpdateLpt1Status(lpt1Ready);

            // Barrido de respaldo: recoge trabajos que el vigilante no haya notificado o que estaban bloqueados
            _sweepTimer = new System.Windows.Forms.Timer { Interval = 10000 };
            _sweepTimer.Tick += delegate { SweepSpoolFolder(); };
            _sweepTimer.Start();

            _trayIcon.ShowBalloonTip(
                3000,
                lpt1Ready ? "DosPrinter activo" : "DosPrinter iniciado (LPT1 pendiente)",
                lpt1Ready
                    ? "Monitoreando LPT1 (" + AppConfig.SpoolFolder + ")"
                    : "LPT1 no está conectado aún. Haz clic derecho > Configuración > Re-verificar LPT1.",
                lpt1Ready ? ToolTipIcon.Info : ToolTipIcon.Warning);
        }

        private void UpdateLpt1Status(bool active)
        {
            if (_headerItem != null)
            {
                _headerItem.Text = active
                    ? "DosPrinter  •  LPT1 Activo"
                    : "DosPrinter  •  LPT1 Inactivo";
            }
            if (_trayIcon != null)
            {
                _trayIcon.Text = active
                    ? "DosPrinter - Esperando impresiones de Clipper"
                    : "DosPrinter - LPT1 sin conectar (revisar Configuración)";
            }
        }

        private void EnsureSpoolFolderAndStartWatcher()
        {
            if (!Directory.Exists(AppConfig.SpoolFolder))
            {
                Directory.CreateDirectory(AppConfig.SpoolFolder);
            }

            if (_watcher != null)
            {
                _watcher.EnableRaisingEvents = false;
                _watcher.Dispose();
                _watcher = null;
            }

            _watcher = new FileSystemWatcher(AppConfig.SpoolFolder)
            {
                Filter = "*.*",
                IncludeSubdirectories = false,
                InternalBufferSize = 64 * 1024,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size
            };

            _watcher.Created += OnSpoolFileEvent;
            _watcher.Changed += OnSpoolFileEvent;
            _watcher.Error += OnWatcherError;
            _watcher.EnableRaisingEvents = true;

            foreach (string existing in Directory.GetFiles(AppConfig.SpoolFolder))
            {
                ScheduleFileProcessing(existing);
            }

            StartDirectLpt1Watcher();
        }

        private void StartDirectLpt1Watcher()
        {
            try
            {
                WindowsPrinterAutomation.EnsureDirectLpt1FileExists();
                string directFile = WindowsPrinterAutomation.DirectLpt1FilePath;
                string directDir = Path.GetDirectoryName(directFile);
                string directName = Path.GetFileName(directFile);

                if (_directWatcher != null)
                {
                    _directWatcher.EnableRaisingEvents = false;
                    _directWatcher.Dispose();
                    _directWatcher = null;
                }

                if (string.IsNullOrEmpty(directDir) || !Directory.Exists(directDir))
                {
                    return;
                }

                _directWatcher = new FileSystemWatcher(directDir, directName)
                {
                    IncludeSubdirectories = false,
                    InternalBufferSize = 16 * 1024,
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName
                };
                _directWatcher.Changed += OnDirectLpt1FileEvent;
                _directWatcher.Created += OnDirectLpt1FileEvent;
                _directWatcher.EnableRaisingEvents = true;

                // Procesar inmediatamente si ya hay un trabajo pendiente en lpt1_direct.prn
                ScheduleDirectLpt1Processing();
            }
            catch (Exception ex)
            {
                AppLog.Error("No se pudo iniciar la vigilancia del archivo directo de LPT1.", ex);
            }
        }

        private void OnDirectLpt1FileEvent(object sender, FileSystemEventArgs e)
        {
            ScheduleDirectLpt1Processing();
        }

        private void ScheduleDirectLpt1Processing()
        {
            string directFile = WindowsPrinterAutomation.DirectLpt1FilePath;
            try
            {
                if (!File.Exists(directFile))
                {
                    return;
                }
                if (new FileInfo(directFile).Length == 0)
                {
                    return;
                }
            }
            catch
            {
                return;
            }

            if (Interlocked.CompareExchange(ref _isProcessingDirectFile, 1, 0) != 0)
            {
                return;
            }

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    ProcessDirectLpt1File(directFile);
                }
                finally
                {
                    Interlocked.Exchange(ref _isProcessingDirectFile, 0);
                }
            });
        }

        private void ProcessDirectLpt1File(string filePath)
        {
            try
            {
                bool timedOut;
                byte[] data = WaitReadAndTruncateFile(filePath, out timedOut);
                if (timedOut || data == null || data.Length == 0)
                {
                    return;
                }

                _uiInvoker.Invoke((MethodInvoker)delegate
                {
                    AddToHistory("LPT1", data);
                    PromptAndPrint("LPT1", data, true);
                });
            }
            catch (Exception ex)
            {
                AppLog.Error("Error al procesar el archivo directo de LPT1: " + filePath, ex);
                _uiInvoker.BeginInvoke((MethodInvoker)delegate
                {
                    MessageBox.Show(
                        "Error al procesar el trabajo de impresión de LPT1:\n" + ex.Message,
                        "DosPrinter",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                });
            }
        }

        private static byte[] WaitReadAndTruncateFile(string filePath, out bool timedOut)
        {
            timedOut = false;
            long lastSize = -1;
            int stableChecks = 0;

            for (int attempt = 0; attempt < 750; attempt++)
            {
                if (!File.Exists(filePath))
                {
                    return null;
                }

                try
                {
                    var fi = new FileInfo(filePath);
                    long currentSize = fi.Length;
                    if (currentSize == 0)
                    {
                        return null;
                    }

                    using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                    {
                        if (currentSize > 0 && currentSize == lastSize)
                        {
                            stableChecks++;
                            if (stableChecks >= 2)
                            {
                                byte[] buffer = new byte[fs.Length];
                                int offset = 0;
                                while (offset < buffer.Length)
                                {
                                    int read = fs.Read(buffer, offset, buffer.Length - offset);
                                    if (read <= 0) break;
                                    offset += read;
                                }
                                // Dejar el archivo en 0 bytes en lugar de borrarlo para que LPT1
                                // siga respondiendo "OK" a OPEN_EXISTING (ISPRINTER() en Harbour).
                                fs.SetLength(0);
                                fs.Flush();
                                return buffer;
                            }
                        }
                        else
                        {
                            stableChecks = 0;
                        }
                    }

                    lastSize = currentSize;
                }
                catch (IOException)
                {
                    stableChecks = 0;
                }

                Thread.Sleep(20);
            }

            timedOut = File.Exists(filePath);
            return null;
        }

        private void OnWatcherError(object sender, ErrorEventArgs e)
        {
            AppLog.Error("El vigilante de la carpeta de spool falló; se reiniciará.", e.GetException());
            try
            {
                _uiInvoker.BeginInvoke((MethodInvoker)RestartWatcherSafe);
            }
            catch (Exception ex)
            {
                AppLog.Error("No se pudo programar el reinicio del vigilante.", ex);
            }
        }

        private void RestartWatcherSafe()
        {
            try
            {
                EnsureSpoolFolderAndStartWatcher();
                AppLog.Info("Vigilancia de la carpeta de spool reiniciada: " + AppConfig.SpoolFolder);
            }
            catch (Exception ex)
            {
                AppLog.Error("No se pudo reiniciar la vigilancia de " + AppConfig.SpoolFolder + " (se reintentará).", ex);
            }
        }

        private void SweepSpoolFolder()
        {
            try
            {
                if (_watcher == null || !_watcher.EnableRaisingEvents || !Directory.Exists(AppConfig.SpoolFolder))
                {
                    AppLog.Warn("La vigilancia de spool no estaba activa o falta la carpeta; reiniciando.");
                    RestartWatcherSafe();
                    return;
                }

                foreach (string file in Directory.GetFiles(AppConfig.SpoolFolder))
                {
                    ScheduleFileProcessing(file);
                }

                ScheduleDirectLpt1Processing();
            }
            catch (Exception ex)
            {
                AppLog.Error("Error al revisar la carpeta de spool.", ex);
            }
        }

        private void OnSpoolFileEvent(object sender, FileSystemEventArgs e)
        {
            ScheduleFileProcessing(e.FullPath);
        }

        private void ScheduleFileProcessing(string filePath)
        {
            string ext = Path.GetExtension(filePath);
            if (string.Equals(ext, ".tmp", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            bool startWorker = false;
            lock (_queueLock)
            {
                if (_queuedFiles.Add(filePath))
                {
                    _fileQueue.Enqueue(filePath);
                }

                if (!_isProcessingQueue && _fileQueue.Count > 0)
                {
                    _isProcessingQueue = true;
                    startWorker = true;
                }
            }

            if (startWorker)
            {
                ThreadPool.QueueUserWorkItem(delegate
                {
                    ProcessQueueLoop();
                });
            }
        }

        private void ProcessQueueLoop()
        {
            while (true)
            {
                string filePath;
                lock (_queueLock)
                {
                    if (_fileQueue.Count == 0)
                    {
                        _isProcessingQueue = false;
                        return;
                    }
                    filePath = _fileQueue.Dequeue();
                }

                ProcessFileWhenReady(filePath);

                lock (_queueLock)
                {
                    _queuedFiles.Remove(filePath);
                }
            }
        }

        private void ProcessFileWhenReady(string filePath)
        {
            try
            {
                bool timedOut;
                byte[] data = WaitAndReadAndDeleteFile(filePath, out timedOut);
                if (timedOut)
                {
                    bool firstWarning;
                    lock (_queueLock)
                    {
                        firstWarning = _warnedLockedFiles.Add(filePath);
                    }

                    if (firstWarning)
                    {
                        AppLog.Warn("Tiempo de espera agotado leyendo archivo de spool (sigue bloqueado): " + filePath);
                        _uiInvoker.BeginInvoke((MethodInvoker)delegate
                        {
                            _trayIcon.ShowBalloonTip(
                                4000,
                                "DosPrinter - Archivo en espera",
                                "No se pudo leer '" + Path.GetFileName(filePath) + "' porque sigue en uso. Se reintentará automáticamente.",
                                ToolTipIcon.Warning);
                        });
                    }
                    return;
                }

                lock (_queueLock)
                {
                    _warnedLockedFiles.Remove(filePath);
                }

                if (data == null || data.Length == 0)
                {
                    return;
                }

                string fileName = Path.GetFileName(filePath);
                _uiInvoker.Invoke((MethodInvoker)delegate
                {
                    AddToHistory(fileName, data);
                    PromptAndPrint(fileName, data, true);
                });
            }
            catch (Exception ex)
            {
                AppLog.Error("Error al procesar archivo de spool: " + filePath, ex);
                _uiInvoker.BeginInvoke((MethodInvoker)delegate
                {
                    MessageBox.Show(
                        "Error al procesar el trabajo de impresión:\n" + ex.Message,
                        "DosPrinter",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                });
            }
        }

        private static byte[] WaitAndReadAndDeleteFile(string filePath, out bool timedOut)
        {
            timedOut = false;
            long lastSize = -1;
            int stableChecks = 0;

            for (int attempt = 0; attempt < 750; attempt++)
            {
                if (!File.Exists(filePath))
                {
                    return null;
                }

                try
                {
                    var fi = new FileInfo(filePath);
                    long currentSize = fi.Length;

                    using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                    {
                        if (currentSize > 0 && currentSize == lastSize)
                        {
                            stableChecks++;
                            if (stableChecks >= 2)
                            {
                                byte[] buffer = new byte[fs.Length];
                                int offset = 0;
                                while (offset < buffer.Length)
                                {
                                    int read = fs.Read(buffer, offset, buffer.Length - offset);
                                    if (read <= 0) break;
                                    offset += read;
                                }
                                fs.Close();
                                File.Delete(filePath);
                                return buffer;
                            }
                        }
                        else
                        {
                            stableChecks = 0;
                        }
                    }

                    lastSize = currentSize;
                }
                catch (IOException)
                {
                    stableChecks = 0;
                }

                Thread.Sleep(20);
            }

            if (!File.Exists(filePath))
            {
                return null;
            }

            // Un archivo vacío y sin bloqueo durante todo el intento es un residuo: se elimina sin avisar
            try
            {
                if (new FileInfo(filePath).Length == 0)
                {
                    File.Delete(filePath);
                    return null;
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }

            timedOut = File.Exists(filePath);
            return null;
        }

        private static bool IsLikelyCartolaOrReport(byte[] data)
        {
            if (data == null || data.Length == 0)
            {
                return false;
            }

            if (data.Length > 2500)
            {
                return true;
            }

            int len = Math.Min(data.Length, 4096);
            byte[] slice = new byte[len];
            Array.Copy(data, 0, slice, 0, len);
            string text = DosTextDecoder.DecodeAndClean(slice, false).ToUpperInvariant();

            if (text.Contains("ESTADO DE CUENTAS") ||
                text.Contains("CARTOLA") ||
                text.Contains("CUENTAS CORRIENTES") ||
                text.Contains("INFORME") ||
                text.Contains("LISTADO") ||
                text.Contains("BALANCE"))
            {
                return true;
            }

            int lineCount = 0;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '\n') lineCount++;
            }
            return lineCount > 30;
        }

        public static void PromptAndPrint(string jobName, byte[] data, bool asyncDispatch)
        {
            bool isReport = IsLikelyCartolaOrReport(data);
            string preferred = isReport ? AppConfig.LastGdiPrinter : AppConfig.LastRawPrinter;
            if (string.IsNullOrEmpty(preferred))
            {
                preferred = AppConfig.LastPrinter;
            }

            using (var form = new PrinterSelectorForm(jobName, data, preferred))
            {
                if (form.ShowDialog() != DialogResult.OK || string.IsNullOrEmpty(form.SelectedPrinter))
                {
                    return;
                }

                string printer = form.SelectedPrinter;
                PrintMode mode = form.SelectedMode;
                PageOrientationOption orientation = form.SelectedOrientation;
                int copies = form.SelectedCopies;

                if (mode == PrintMode.Raw)
                {
                    printer = EnsureRawCompatiblePrinter(printer);
                }

                AppConfig.LastPrinter = printer;
                if (mode == PrintMode.Raw)
                {
                    AppConfig.LastRawPrinter = printer;
                }
                else
                {
                    AppConfig.LastGdiPrinter = printer;
                }
                AppConfig.LastOrientation = orientation;
                AppConfig.SetPrinterMode(printer, mode);
                AppConfig.Save();

                if (asyncDispatch)
                {
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        try
                        {
                            DispatchPrint(printer, mode, orientation, copies, data, jobName);
                        }
                        catch (Exception ex)
                        {
                            AppLog.Error("Error al enviar impresión a '" + printer + "' (" + mode + ")", ex);
                            ShowErrorOnUiThread("Error al enviar la impresión a '" + printer + "':\n" + ex.Message);
                        }
                    });
                }
                else
                {
                    DispatchPrint(printer, mode, orientation, copies, data, jobName);
                }
            }
        }

        private static void ShowErrorOnUiThread(string message)
        {
            Control invoker = _sharedUiInvoker;
            if (invoker != null && invoker.IsHandleCreated && invoker.InvokeRequired)
            {
                invoker.BeginInvoke((MethodInvoker)delegate
                {
                    MessageBox.Show(message, "DosPrinter", MessageBoxButtons.OK, MessageBoxIcon.Error);
                });
            }
            else
            {
                MessageBox.Show(message, "DosPrinter", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void DispatchPrint(string printer, PrintMode mode, PageOrientationOption orientation, int copies, byte[] data, string jobName)
        {
            if (mode == PrintMode.Raw)
            {
                int count = Math.Max(1, copies);
                for (int i = 0; i < count; i++)
                {
                    RawPrinterHelper.SendBytesToPrinter(printer, data, jobName);
                }
            }
            else
            {
                GdiTextPrinter.Print(printer, data, jobName, orientation, copies);
            }
        }

        private static string EnsureRawCompatiblePrinter(string printer)
        {
            PrinterDetails details = RawPrinterHelper.GetPrinterDetails(printer);
            if (!details.IsClassDriver || string.IsNullOrEmpty(details.PortName))
            {
                return printer;
            }

            string rawQueueName = WindowsPrinterAutomation.BuildRawQueueName(printer);
            if (WindowsPrinterAutomation.PrinterExists(rawQueueName))
            {
                return rawQueueName;
            }

            DialogResult ans = MessageBox.Show(
                string.Format(
                    "La impresora \"{0}\" usa un controlador \"{1}\" de Windows 11 que bloquea el modo RAW (necesario para formato cheque/ticket).\n\n" +
                    "¿Deseas crear automáticamente la cola \"{2}\" en el puerto {3} e imprimir ahí ahora mismo?",
                    printer, details.DriverName, rawQueueName, details.PortName),
                "DosPrinter - Modo RAW automático",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Information);

            if (ans != DialogResult.Yes)
            {
                return printer;
            }

            string err;
            if (WindowsPrinterAutomation.CreateRawPrinterQueue(rawQueueName, details.PortName, out err))
            {
                PrinterCache.WarmUpAsync();
                return rawQueueName;
            }

            MessageBox.Show(
                "No se pudo crear la cola RAW automática:\n" + err + "\n\nSe intentará imprimir en la impresora original.",
                "DosPrinter",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            return printer;
        }

        private void OnReprintLastJob(object sender, EventArgs e)
        {
            if (_lastJobData == null || _lastJobData.Length == 0)
            {
                MessageBox.Show("Todavía no hay ningún trabajo reciente para reimprimir.", "DosPrinter", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            PromptAndPrint(_lastJobName ?? "Reimpresión", _lastJobData, true);
        }

        private void OnPrintManualFile(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "Seleccionar archivo de impresión DOS / Clipper";
                dlg.Filter = "Archivos de impresión (*.prn;*.txt)|*.prn;*.txt|Todos los archivos (*.*)|*.*";
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    byte[] data = File.ReadAllBytes(dlg.FileName);
                    string name = Path.GetFileName(dlg.FileName);
                    AddToHistory(name, data);
                    PromptAndPrint(name, data, true);
                }
            }
        }

        private void AddToHistory(string jobName, byte[] data)
        {
            if (data == null || data.Length == 0)
            {
                return;
            }

            _lastJobData = data;
            _lastJobName = jobName;
            _reprintItem.Enabled = true;
            _reprintItem.Text = "Reimprimir último (" + jobName + ")";

            if (data.Length > MaxHistoryEntryBytes)
            {
                // Trabajos gigantes (> 2 MB) no se acumulan en el historial múltiple, pero sí quedan como "último"
                AppLog.Info("Trabajo grande (" + data.Length + " B) guardado solo como último trabajo: " + jobName);
                return;
            }

            string summary = ExtractJobSummary(data);
            var entry = new PrintHistoryEntry
            {
                JobName = jobName,
                Summary = summary,
                Timestamp = DateTime.Now,
                Data = data
            };

            _history.Insert(0, entry);

            long totalBytes = 0;
            for (int i = 0; i < _history.Count; i++)
            {
                totalBytes += _history[i].Data.Length;
            }

            while (_history.Count > 1 && (_history.Count > MaxHistoryCount || totalBytes > MaxHistoryTotalBytes))
            {
                totalBytes -= _history[_history.Count - 1].Data.Length;
                _history.RemoveAt(_history.Count - 1);
            }

            if (!string.IsNullOrEmpty(summary))
            {
                _reprintItem.Text = "Reimprimir último (" + summary + ")";
            }

            RefreshHistoryMenu();
        }

        private void ClearHistory()
        {
            _history.Clear();
            _lastJobData = null;
            _lastJobName = null;
            _reprintItem.Enabled = false;
            _reprintItem.Text = "Reimprimir último trabajo";
            RefreshHistoryMenu();
        }

        private void RefreshHistoryMenu()
        {
            _historyMenuItem.DropDownItems.Clear();
            _historyMenuItem.Enabled = _history.Count > 0;

            foreach (PrintHistoryEntry entry in _history)
            {
                PrintHistoryEntry captured = entry;
                string label = string.Format(
                    "[{0:HH:mm:ss}] {1} ({2:N0} B)",
                    captured.Timestamp,
                    string.IsNullOrEmpty(captured.Summary) ? captured.JobName : captured.Summary,
                    captured.Data.Length);

                var item = new ToolStripMenuItem(label, null, delegate
                {
                    PromptAndPrint(captured.JobName, captured.Data, true);
                });
                _historyMenuItem.DropDownItems.Add(item);
            }

            if (_history.Count > 0)
            {
                _historyMenuItem.DropDownItems.Add(new ToolStripSeparator());
                _historyMenuItem.DropDownItems.Add(new ToolStripMenuItem("Limpiar historial ahora", null, delegate
                {
                    ClearHistory();
                }));
            }
        }

        private static string ExtractJobSummary(byte[] data)
        {
            int len = Math.Min(data.Length, 4096);
            byte[] slice = new byte[len];
            Array.Copy(data, 0, slice, 0, len);
            string text = DosTextDecoder.DecodeAndClean(slice, false);
            string upperText = text.ToUpperInvariant();

            bool isCartola = upperText.Contains("ESTADO DE CUENTAS") ||
                             upperText.Contains("CARTOLA") ||
                             upperText.Contains("CUENTAS CORRIENTES");

            string[] lines = text.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');

            // 1. Buscar etiquetas explícitas (ej. CLIENTE:, NOMBRE:, PAGUESE A:, BENEFICIARIO:)
            string[] labels = new[]
            {
                "PAGUESE A LA ORDEN DE", "A LA ORDEN DE", "PAGUESE A", "BENEFICIARIO",
                "RAZON SOCIAL", "CLIENTE", "NOMBRE", "SEÑORES", "SENORES", "PROVEEDOR"
            };

            foreach (string rawLine in lines)
            {
                string trimmed = CollapseSpaces(rawLine);
                if (trimmed.Length < 4) continue;
                string upper = trimmed.ToUpperInvariant();

                foreach (string lbl in labels)
                {
                    int idx = upper.IndexOf(lbl, StringComparison.Ordinal);
                    if (idx >= 0)
                    {
                        string after = trimmed.Substring(idx + lbl.Length).TrimStart(' ', ':', '.', '-', '=');
                        if (HasLetters(after) && after.Length >= 3)
                        {
                            return FormatSummary(isCartola ? "Cartola: " : string.Empty, after);
                        }
                    }
                }
            }

            // 2. Si no hay etiqueta explícita, omitir encabezados fijos, líneas separadoras, fechas y montos
            foreach (string rawLine in lines)
            {
                string trimmed = CollapseSpaces(rawLine);
                if (trimmed.Length < 4 || !HasLetters(trimmed)) continue;

                string upper = trimmed.ToUpperInvariant();
                if (upper.Contains("CONTABILIDAD") ||
                    upper.Contains("ESTADO DE CUENTAS") ||
                    upper.Contains("CUENTAS CORRIENTES") ||
                    upper.Contains("FECHA TD NUMERO") ||
                    upper.Contains("DEBE HABER SALDO") ||
                    upper.StartsWith("PAGINA") ||
                    upper.StartsWith("FECHA ") ||
                    upper.StartsWith("HORA ") ||
                    upper.StartsWith("TIPO CTA") ||
                    upper.Contains("***"))
                {
                    continue;
                }

                // Omitir fechas de cheque tipo "15 DE DICIEMBRE DE 2026"
                if (upper.Contains(" DE 202") || upper.Contains(" DE 203"))
                {
                    continue;
                }

                // Si es una línea tipo "09006-0  EMPRESA X", tomar desde el nombre si viene tras RUT/código
                return FormatSummary(isCartola ? "Cartola: " : "Cheque: ", trimmed);
            }

            return string.Empty;
        }

        private static string CollapseSpaces(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            var sb = new StringBuilder(s.Length);
            bool prevSpace = false;
            foreach (char c in s.Trim())
            {
                if (char.IsWhiteSpace(c))
                {
                    if (!prevSpace)
                    {
                        sb.Append(' ');
                        prevSpace = true;
                    }
                }
                else
                {
                    sb.Append(c);
                    prevSpace = false;
                }
            }
            return sb.ToString();
        }

        private static bool HasLetters(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            int letters = 0;
            foreach (char c in s)
            {
                if (char.IsLetter(c)) letters++;
            }
            return letters >= 3;
        }

        private static string FormatSummary(string prefix, string value)
        {
            string full = prefix + value;
            return full.Length > 46 ? full.Substring(0, 46) + "..." : full;
        }

        private void OnToggleStartup(object sender, EventArgs e)
        {
            bool next = !_startupItem.Checked;
            StartupManager.SetEnabled(next);
            _startupItem.Checked = StartupManager.IsEnabled();
        }

        private void OnOpenSpoolFolder(object sender, EventArgs e)
        {
            try
            {
                Process.Start("explorer.exe", AppConfig.SpoolFolder);
            }
            catch (Exception ex)
            {
                AppLog.Error("No se pudo abrir la carpeta de spool: " + AppConfig.SpoolFolder, ex);
            }
        }

        private void OnReverifyLpt1(object sender, EventArgs e)
        {
            PrinterCache.WarmUpAsync();
            string folderBefore = AppConfig.SpoolFolder;
            bool active = WindowsPrinterAutomation.EnsureLpt1CaptureConfigured(true);
            if (!string.Equals(folderBefore, AppConfig.SpoolFolder, StringComparison.OrdinalIgnoreCase))
            {
                RestartWatcherSafe();
            }
            UpdateLpt1Status(active);
        }

        private void OnExit(object sender, EventArgs e)
        {
            _sweepTimer.Stop();
            _sweepTimer.Dispose();
            if (_watcher != null)
            {
                _watcher.EnableRaisingEvents = false;
                _watcher.Dispose();
            }
            if (_directWatcher != null)
            {
                _directWatcher.EnableRaisingEvents = false;
                _directWatcher.Dispose();
            }
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            ExitThread();
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            AppConfig.Load();

            if (args.Length > 0 && !string.Equals(args[0], "--watch", StringComparison.OrdinalIgnoreCase))
            {
                string filePath = args[0];
                if (!File.Exists(filePath))
                {
                    MessageBox.Show("No se encontró el archivo:\n" + filePath, "DosPrinter", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                byte[] data = File.ReadAllBytes(filePath);
                SpoolTrayApplication.PromptAndPrint(Path.GetFileName(filePath), data, false);
                return;
            }

            bool createdNew;
            using (var mutex = new Mutex(true, "Local\\DosPrinterClipperSpoolerMutex", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show("DosPrinter ya se está ejecutando en la bandeja del sistema.", "DosPrinter", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                Application.Run(new SpoolTrayApplication());
            }
        }
    }
}
