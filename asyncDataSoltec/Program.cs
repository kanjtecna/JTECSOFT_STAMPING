using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace asyncDataSoltec
{
    static class Program
    {
        private static readonly Mutex InstanceMutex = new Mutex(true, "GetDataDap");
        private static readonly string Machine = Environment.MachineName;

        [STAThread]
        static void Main()
        {
            Application.ThreadException += Application_ThreadException;

            if (!InstanceMutex.WaitOne(TimeSpan.Zero, true))
            {
                MessageBox.Show("Chương trình đang chạy!", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new Form1());
            }
            finally
            {
                try { InstanceMutex.ReleaseMutex(); }
                catch { }
            }
        }

        private static void Application_ThreadException(object sender, ThreadExceptionEventArgs e)
        {
            try
            {
                string logDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
                Directory.CreateDirectory(logDirectory);
                string message = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                    + " | Unhandled UI exception | Machine=" + Machine
                    + " | " + e.Exception + Environment.NewLine;
                File.AppendAllText(
                    Path.Combine(logDirectory, "application-errors.log"),
                    message,
                    Encoding.UTF8);
            }
            catch { }

            MessageBox.Show(
                "Ứng dụng gặp lỗi. Chi tiết đã được ghi vào Logs/application-errors.log.",
                "Soltec Data",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
