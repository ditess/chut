// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

// Lecture seule : quels sons de Discord Windows voit-il, et sont-ils coupés ?
using System; using System.IO;
namespace Chut { static class LireSon { [MTAThread] static void Main() { var en = (IMMDeviceEnumerator)new MMDeviceEnumerator(); IMMDeviceCollection l; int n, vus = 0; en.EnumAudioEndpoints(0, 1, out l); l.GetCount(out n);
  for (int i = 0; i < n; i++) { IMMDevice d; object o; l.Item(i, out d); var iid = typeof(IAudioSessionManager2).GUID; if (d.Activate(ref iid, 23, IntPtr.Zero, out o) != 0) continue; IAudioSessionEnumerator s; int m; ((IAudioSessionManager2)o).GetSessionEnumerator(out s); s.GetCount(out m);
    for (int k = 0; k < m; k++) { object x; uint pid; int e; bool b; s.GetSession(k, out x); var c = (IAudioSessionControl2)x; if (c.GetProcessId(out pid) < 0) continue; string nom = Path.GetFileNameWithoutExtension(SurveillantMicro.CheminDuProcessus(pid)); if (!nom.StartsWith("discord", StringComparison.OrdinalIgnoreCase)) continue; c.GetState(out e); ((ISimpleAudioVolume)x).GetMute(out b); vus++; Console.WriteLine("sortie {0} : {1}, etat {2}, coupe {3}", i, nom, e == 1 ? "joue" : e == 0 ? "en attente" : "finie", b); } }
  Console.WriteLine(vus + " son(s) de Discord, " + n + " sortie(s)"); } } }
