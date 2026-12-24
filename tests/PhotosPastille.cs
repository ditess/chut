// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

// La pastille image par image, prise à l'écran, et les visages de la mascotte.
using System; using System.Collections.Generic; using System.Drawing; using System.Runtime.InteropServices; using System.Threading; using System.Windows.Forms;
namespace Chut { static class PhotosPastille {
  [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out R r); struct R { public int G, H, D, B; } [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
  static void Attendre(int ms) { var s = System.Diagnostics.Stopwatch.StartNew(); while (s.ElapsedMilliseconds < ms) { Application.DoEvents(); Thread.Sleep(3); } }
  static Bitmap Prendre(Pastille p) { R r; GetWindowRect(p.Handle, out r); var b = new Bitmap(620, 74); using (var g = Graphics.FromImage(b)) { int m = (r.G + r.D) / 2; g.CopyFromScreen(m - 310, Math.Max(0, r.H), 0, 0, b.Size); } return b; }
  [STAThread] static void Main(string[] a) { SetProcessDPIAware(); Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); var v = new List<Bitmap>(); var p = new Pastille();
    p.Montrer("Discord coupé", "Google Chrome", Ton.Coupe, 0); foreach (int t in new[] { 90, 110, 150, 150, 500 }) { Attendre(t); v.Add(Prendre(p)); }
    p.Montrer("Discord rouvert", null, Ton.Ouvert, 1300); foreach (int t in new[] { 90, 150, 300 }) { Attendre(t); v.Add(Prendre(p)); } Attendre(1500);
    p.Montrer("Discord n'est pas coupé", "ferme ses paramètres", Ton.Alerte, 0); Attendre(700); v.Add(Prendre(p)); p.Cacher(); Attendre(400); p.Dispose();
    ToolStripMenuItem t1, t2; var menu = Icone.CreerMenu(delegate { }, delegate { }, delegate { }, out t1, out t2); menu.Show(-3000, 100); Attendre(200); menu.Items[2].Select(); Attendre(80); var vm = new Bitmap(menu.Width, menu.Height); menu.DrawToBitmap(vm, new Rectangle(Point.Empty, menu.Size)); menu.Close();
    using (var s = new Bitmap(1250, 74 * 5 + 170)) { using (var g = Graphics.FromImage(s)) { g.Clear(Color.FromArgb(60, 62, 70)); for (int i = 0; i < v.Count; i++) g.DrawImage(v[i], i / 5 * 625, i % 5 * 76, 620, 74); g.DrawImage(vm, 760, 330, vm.Width, vm.Height);
      int x = 10; for (int f = 0; f < 2; f++) { g.FillRectangle(f == 0 ? Brushes.Black : Brushes.White, x, 390, 350, 60); int y = x + 8; foreach (int t in new[] { 16, 24, 32 }) { foreach (var c in new[] { new { B = Theme.Lavande, T = Theme.Fond, M = false }, new { B = Theme.Magenta, T = Color.White, M = true }, new { B = Theme.Jaune, T = Theme.Fond, M = false } }) { g.DrawImage(Dessin.Visage(t, c.B, c.T, c.M), y, 400, t, t); y += t + 6; } y += 8; } x += 360; }
      x = 10; foreach (int t in new[] { 16, 24, 32, 48, 64 }) { g.DrawImage(Dessin.Logo(t), x, 462, t, t); x += t + 10; } } s.Save(a[0]); } } } }
