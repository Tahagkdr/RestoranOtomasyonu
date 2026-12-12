using DevExpress.LookAndFeel;
using Microsoft.EntityFrameworkCore;
using RestoranOtomasyonu.Forms;
using RestoranOtomasyonu.Data;

namespace RestoranOtomasyonu
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();

            using (var db = new AppDbContext())
            {
                db.Database.Migrate();
                VeriTohumlama.Calistir(db);
            }

            UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI);

            Application.Run(new MainForm());
        }
    }
}