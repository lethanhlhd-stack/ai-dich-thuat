using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("AI dịch thuật")]
[assembly: System.Reflection.AssemblyDescription("Dịch văn bản và sách chuyên ngành")]
[assembly: System.Reflection.AssemblyProduct("AI dịch thuật")]
[assembly: System.Reflection.AssemblyVersion("1.26.0.0")]

namespace TramMa
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new TranslationWindow());
        }
    }
}
