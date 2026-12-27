// Technoscope NTP Server
// by Kamil Özgen · Technoscope — MIT License
// Ağdaki cihazlar için basit NTP (saat) sunucusu (Windows, .NET Framework 4.x)
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: AssemblyTitle("Technoscope NTP Server")]
[assembly: AssemblyProduct("Technoscope NTP Server")]
[assembly: AssemblyCompany("Kamil Özgen · Technoscope")]
[assembly: AssemblyCopyright("© 2026 Kamil Özgen · Technoscope")]
[assembly: AssemblyDescription("Kamera, intercom ve yayın cihazları için NTP sunucusu")]
[assembly: AssemblyVersion("3.0.0.0")]
[assembly: AssemblyFileVersion("3.0.0.0")]

namespace Technoscope
{
    static class Dil
    {
        public static int K;
        public static readonly string[] Kodlar = { "tr", "en", "de" };
        public static readonly string[] Adlar = { "Türkçe", "English", "Deutsch" };
        public static string T(string tr, string en, string de) { return K == 1 ? en : K == 2 ? de : tr; }
        public static System.Globalization.CultureInfo Kultur { get { return new System.Globalization.CultureInfo(K == 1 ? "en-US" : K == 2 ? "de-DE" : "tr-TR"); } }

        // Kayıtlı dil; yoksa Windows'un dili
        public static void Yukle(string dosya)
        {
            string w = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            K = w == "tr" ? 0 : w == "de" ? 2 : 1;
            try
            {
                if (File.Exists(dosya))
                    foreach (var s in File.ReadAllLines(dosya, Encoding.UTF8))
                        if (s.StartsWith("AYAR|dil|")) { int i = Array.IndexOf(Kodlar, s.Substring(9)); if (i >= 0) K = i; }
            }
            catch { }
        }
    }


    // Koyu / açık tema. İlk açılışta Windows'un temasına uyar, sonra seçim hatırlanır.
    static class Tema
    {
        public static bool Koyu;

        public static Color Zemin { get { return Koyu ? Color.FromArgb(28, 30, 34) : Color.FromArgb(244, 247, 251); } }
        public static Color Yuzey { get { return Koyu ? Color.FromArgb(38, 41, 46) : Color.White; } }
        public static Color Giris { get { return Koyu ? Color.FromArgb(22, 24, 28) : Color.White; } }
        public static Color Dugme { get { return Koyu ? Color.FromArgb(54, 58, 66) : SystemColors.Control; } }
        public static Color Kenar { get { return Koyu ? Color.FromArgb(78, 84, 94) : Color.FromArgb(200, 205, 212); } }
        public static Color Metin { get { return Koyu ? Color.FromArgb(228, 232, 238) : Color.FromArgb(40, 50, 65); } }
        public static Color Ikincil { get { return Koyu ? Color.FromArgb(160, 170, 185) : Color.FromArgb(60, 70, 85); } }
        public static Color Yesil { get { return Koyu ? Color.FromArgb(95, 210, 135) : Color.FromArgb(20, 130, 70); } }
        public static Color Kirmizi { get { return Koyu ? Color.FromArgb(255, 120, 120) : Color.FromArgb(200, 40, 40); } }
        public static Color SatirDolu { get { return Koyu ? Color.FromArgb(82, 40, 42) : Color.FromArgb(253, 228, 225); } }
        public static Color SatirBos { get { return Koyu ? Color.FromArgb(30, 66, 46) : Color.FromArgb(226, 245, 233); } }
        public static readonly Color Mavi = Color.FromArgb(30, 144, 255);
        public static readonly Color Baslik = Color.FromArgb(8, 16, 32);

        // Kayıtlı tema; yoksa Windows'un "uygulama modu"
        public static void Yukle(string dosya)
        {
            Koyu = false;
            try
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    var v = k == null ? null : k.GetValue("AppsUseLightTheme");
                    if (v is int) Koyu = (int)v == 0;
                }
            }
            catch { }
            try
            {
                if (File.Exists(dosya))
                    foreach (var s in File.ReadAllLines(dosya, Encoding.UTF8))
                        if (s.StartsWith("AYAR|tema|")) Koyu = s.Substring(10) == "koyu";
            }
            catch { }
        }

        public static string AyarSatiri() { return "AYAR|tema|" + (Koyu ? "koyu" : "acik"); }

        // Başlıktaki ☾ / ☀ düğmesi
        public static Button Dugmesi(Point konum, Action degisti)
        {
            var b = new Button
            {
                Text = Koyu ? "☀" : "☾", Location = konum, Size = new Size(30, 24), Tag = "sabit",
                FlatStyle = FlatStyle.Flat, BackColor = Baslik, ForeColor = Color.White, Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Symbol", 10f), TabStop = false
            };
            b.FlatAppearance.BorderColor = Color.FromArgb(70, 90, 120);
            new ToolTip().SetToolTip(b, Koyu ? Dil.T("Açık tema", "Light theme", "Helles Design") : Dil.T("Koyu tema", "Dark theme", "Dunkles Design"));
            b.Click += (o, e) => { Koyu = !Koyu; degisti(); };
            return b;
        }

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string app, string id);

        static void TutamactaCalistir(Control c, Action<Control> is_)
        {
            if (c.IsHandleCreated) { try { is_(c); } catch { } }
            else c.HandleCreated += (o, e) => { try { is_(c); } catch { } };
        }

        // Pencereyi ve içindeki her şeyi seçili temaya boya
        public static void Uygula(Form f)
        {
            f.BackColor = Zemin; f.ForeColor = Metin;
            if (Koyu)
                TutamactaCalistir(f, c =>
                {
                    int v = 1;
                    if (DwmSetWindowAttribute(c.Handle, 20, ref v, 4) != 0) DwmSetWindowAttribute(c.Handle, 19, ref v, 4);
                });
            foreach (Control c in f.Controls) Boya(c);
        }

        static void KoyuKaydirma(Control c)
        {
            if (Koyu) TutamactaCalistir(c, k => SetWindowTheme(k.Handle, "DarkMode_Explorer", null));
        }

        static void Boya(Control c)
        {
            if ("baslik".Equals(c.Tag) || "sabit".Equals(c.Tag)) return;
            if (c is Button)
            {
                var b = (Button)c;
                if (Koyu) { b.FlatStyle = FlatStyle.Flat; b.BackColor = Dugme; b.ForeColor = Metin; b.FlatAppearance.BorderColor = Kenar; }
            }
            else if (c is TextBox)
            {
                c.BackColor = Giris; c.ForeColor = Metin;
                if (Koyu) ((TextBox)c).BorderStyle = BorderStyle.FixedSingle;
                KoyuKaydirma(c);
            }
            else if (c is ComboBox)
            {
                c.BackColor = Giris; c.ForeColor = Metin;
                if (Koyu) ((ComboBox)c).FlatStyle = FlatStyle.Flat;
            }
            else if (c is ListBox) { c.BackColor = Giris; c.ForeColor = Metin; if (Koyu) ((ListBox)c).BorderStyle = BorderStyle.FixedSingle; KoyuKaydirma(c); }
            else if (c is ListView) { c.BackColor = Giris; c.ForeColor = Metin; ListeBasligi((ListView)c); KoyuKaydirma(c); }
            else if (c is GroupBox) { c.ForeColor = Metin; if (Koyu) ((GroupBox)c).FlatStyle = FlatStyle.Flat; }
            else if (c is CheckBox || c is RadioButton) c.ForeColor = Metin;
            else if (c is LinkLabel) { }
            else if (c is Label) c.ForeColor = c.ForeColor.ToArgb() == Color.FromArgb(60, 70, 85).ToArgb() ? Ikincil : Metin;
            else if (c is NumericUpDown) { c.BackColor = Giris; c.ForeColor = Metin; if (Koyu) ((NumericUpDown)c).BorderStyle = BorderStyle.FixedSingle; }
            else if (c is UserControl || c is Panel) c.BackColor = Yuzey;
            foreach (Control k in c.Controls) Boya(k);
        }

        // Koyu temada liste başlıklarını da koyu çiz
        static void ListeBasligi(ListView lv)
        {
            if (!Koyu) return;
            lv.OwnerDraw = true;
            lv.DrawColumnHeader += (o, e) =>
            {
                using (var b = new SolidBrush(Dugme)) e.Graphics.FillRectangle(b, e.Bounds);
                using (var p = new Pen(Kenar)) e.Graphics.DrawLine(p, e.Bounds.Right - 1, e.Bounds.Top + 3, e.Bounds.Right - 1, e.Bounds.Bottom - 4);
                TextRenderer.DrawText(e.Graphics, e.Header.Text, lv.Font, new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height), Metin,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            };
            lv.DrawItem += (o, e) => e.DrawDefault = true;
            lv.DrawSubItem += (o, e) => e.DrawDefault = true;
        }
    }

    // Basit .xlsx yazıcı (ek kütüphane gerektirmez)
    static class Excel
    {
        static string Xml(string s)
        {
            return System.Security.SecurityElement.Escape(s ?? "");
        }

        public static void XlsxYaz(string yol, List<string[]> satirlar, List<int[]> stiller, double[] genislik, int baslikSatiri, string sayfa)
        {
            string harf = "ABCDEFGHIJ";
            string son = harf[genislik.Length - 1].ToString();
            var sh = new StringBuilder();
            sh.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sh.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">");
            sh.Append("<sheetViews><sheetView workbookViewId=\"0\"><pane ySplit=\"" + baslikSatiri + "\" topLeftCell=\"A" + (baslikSatiri + 1) + "\" activePane=\"bottomLeft\" state=\"frozen\"/></sheetView></sheetViews>");
            sh.Append("<cols>");
            for (int i = 0; i < genislik.Length; i++)
                sh.Append("<col min=\"" + (i + 1) + "\" max=\"" + (i + 1) + "\" width=\"" + genislik[i].ToString(System.Globalization.CultureInfo.InvariantCulture) + "\" customWidth=\"1\"/>");
            sh.Append("</cols><sheetData>");
            for (int r = 0; r < satirlar.Count; r++)
            {
                sh.Append("<row r=\"" + (r + 1) + "\"" + (r == 0 ? " ht=\"22\" customHeight=\"1\"" : "") + ">");
                for (int c = 0; c < satirlar[r].Length; c++)
                {
                    string adr = harf[c].ToString() + (r + 1);
                    sh.Append("<c r=\"" + adr + "\" s=\"" + stiller[r][c] + "\" t=\"inlineStr\"><is><t xml:space=\"preserve\">" + Xml(satirlar[r][c]) + "</t></is></c>");
                }
                sh.Append("</row>");
            }
            sh.Append("</sheetData>");
            sh.Append("<autoFilter ref=\"A" + baslikSatiri + ":" + son + satirlar.Count + "\"/>");
            sh.Append("<pageMargins left=\"0.5\" right=\"0.5\" top=\"0.6\" bottom=\"0.6\" header=\"0.3\" footer=\"0.3\"/>");
            sh.Append("<pageSetup orientation=\"landscape\" fitToWidth=\"1\" fitToHeight=\"0\"/>");
            sh.Append("</worksheet>");

            string stil =
"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
"<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
"<fonts count=\"4\">" +
"<font><sz val=\"11\"/><name val=\"Calibri\"/><family val=\"2\"/></font>" +
"<font><b/><sz val=\"14\"/><color rgb=\"FF1F4E79\"/><name val=\"Calibri\"/><family val=\"2\"/></font>" +
"<font><b/><sz val=\"11\"/><color rgb=\"FFFFFFFF\"/><name val=\"Calibri\"/><family val=\"2\"/></font>" +
"<font><b/><sz val=\"11\"/><name val=\"Calibri\"/><family val=\"2\"/></font>" +
"</fonts>" +
"<fills count=\"6\">" +
"<fill><patternFill patternType=\"none\"/></fill>" +
"<fill><patternFill patternType=\"gray125\"/></fill>" +
"<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FF1F4E79\"/><bgColor indexed=\"64\"/></patternFill></fill>" +
"<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FFFADBD8\"/><bgColor indexed=\"64\"/></patternFill></fill>" +
"<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FFE2F0D9\"/><bgColor indexed=\"64\"/></patternFill></fill>" +
"<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FFDDEBF7\"/><bgColor indexed=\"64\"/></patternFill></fill>" +
"</fills>" +
"<borders count=\"2\"><border><left/><right/><top/><bottom/><diagonal/></border>" +
"<border><left style=\"thin\"><color rgb=\"FFD0D0D0\"/></left><right style=\"thin\"><color rgb=\"FFD0D0D0\"/></right><top style=\"thin\"><color rgb=\"FFD0D0D0\"/></top><bottom style=\"thin\"><color rgb=\"FFD0D0D0\"/></bottom><diagonal/></border></borders>" +
"<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
"<cellXfs count=\"7\">" +
"<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" +
"<xf numFmtId=\"0\" fontId=\"1\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\"/>" +
"<xf numFmtId=\"0\" fontId=\"2\" fillId=\"2\" borderId=\"1\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\" applyBorder=\"1\"/>" +
"<xf numFmtId=\"0\" fontId=\"0\" fillId=\"3\" borderId=\"1\" xfId=\"0\" applyFill=\"1\" applyBorder=\"1\"/>" +
"<xf numFmtId=\"0\" fontId=\"0\" fillId=\"4\" borderId=\"1\" xfId=\"0\" applyFill=\"1\" applyBorder=\"1\"/>" +
"<xf numFmtId=\"0\" fontId=\"3\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\"/>" +
"<xf numFmtId=\"0\" fontId=\"0\" fillId=\"5\" borderId=\"1\" xfId=\"0\" applyFill=\"1\" applyBorder=\"1\"/>" +
"</cellXfs>" +
"<cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles>" +
"</styleSheet>";

            string tipler =
"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
"<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
"<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
"<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
"<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
"<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
"<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>" +
"</Types>";
            string kokRels =
"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
"<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
"<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
"</Relationships>";
            string kitap =
"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
"<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
"<sheets><sheet name=\"" + Xml(sayfa) + "\" sheetId=\"1\" r:id=\"rId1\"/></sheets>" +
"<definedNames><definedName name=\"_xlnm._FilterDatabase\" localSheetId=\"0\" hidden=\"1\">'" + Xml(sayfa) + "'!$A$" + baslikSatiri + ":$" + son + "$" + satirlar.Count + "</definedName></definedNames>" +
"</workbook>";
            string kitapRels =
"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
"<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
"<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
"<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>" +
"</Relationships>";

            if (File.Exists(yol)) File.Delete(yol);
            using (var fs = new FileStream(yol, FileMode.Create))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                Action<string, string> ekle = (ad, icerik) =>
                {
                    var e = zip.CreateEntry(ad, CompressionLevel.Optimal);
                    using (var w = new StreamWriter(e.Open(), new UTF8Encoding(false))) w.Write(icerik);
                };
                ekle("[Content_Types].xml", tipler);
                ekle("_rels/.rels", kokRels);
                ekle("xl/workbook.xml", kitap);
                ekle("xl/_rels/workbook.xml.rels", kitapRels);
                ekle("xl/styles.xml", stil);
                ekle("xl/worksheets/sheet1.xml", sh.ToString());
            }
        }

    }

    static class CihazBilgi
    {
        static Dictionary<string, string> oui;
        static readonly object kilit = new object();

        public static string Uretici(string mac)
        {
            if (string.IsNullOrEmpty(mac) || mac.Length < 8) return "";
            lock (kilit)
            {
                if (oui == null)
                {
                    oui = new Dictionary<string, string>();
                    try
                    {
                        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("oui.gz"))
                        using (var g = new GZipStream(s, CompressionMode.Decompress))
                        using (var r = new StreamReader(g, Encoding.UTF8))
                        {
                            string l;
                            while ((l = r.ReadLine()) != null)
                            {
                                int i = l.IndexOf('\t');
                                if (i == 6) oui[l.Substring(0, 6)] = l.Substring(7);
                            }
                        }
                    }
                    catch { }
                }
            }
            string k = mac.Replace(":", "").Replace("-", "").ToUpperInvariant();
            if (k.Length < 6) return "";
            string v;
            if (oui.TryGetValue(k.Substring(0, 6), out v)) return v;
            // İlk baytın 2. biti açıksa adres uydurmadır (iPhone/Android "özel Wi-Fi adresi")
            int ilk;
            if (int.TryParse(k.Substring(0, 2), System.Globalization.NumberStyles.HexNumber, null, out ilk) && (ilk & 0x02) != 0)
                return Dil.T("Gizli MAC (telefon/tablet)", "Private MAC (phone/tablet)", "Private MAC (Handy/Tablet)");
            return "";
        }

        public static string Ad(IPAddress ip)
        {
            string n = Mdns(ip);
            if (string.IsNullOrEmpty(n)) n = NetBios(ip);
            if (string.IsNullOrEmpty(n)) n = Dns(ip);
            return n ?? "";
        }

        static byte[] Gonder(IPAddress ip, int port, byte[] istek, int bekleMs)
        {
            try
            {
                using (var u = new UdpClient(0))
                {
                    u.Client.ReceiveTimeout = bekleMs;
                    u.Send(istek, istek.Length, new IPEndPoint(ip, port));
                    var uc = new IPEndPoint(IPAddress.Any, 0);
                    return u.Receive(ref uc);
                }
            }
            catch { return null; }
        }

        // Dante cihazları ve Apple/Linux cihazları mDNS ile cevap verir
        static string Mdns(IPAddress ip)
        {
            var b = ip.GetAddressBytes();
            var q = new List<byte> { 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0 };
            foreach (var lbl in new[] { b[3].ToString(), b[2].ToString(), b[1].ToString(), b[0].ToString(), "in-addr", "arpa" })
            {
                q.Add((byte)lbl.Length); q.AddRange(Encoding.ASCII.GetBytes(lbl));
            }
            q.AddRange(new byte[] { 0, 0, 12, 0x80, 1 });
            var c = Gonder(ip, 5353, q.ToArray(), 700);
            if (c == null || c.Length < 12) return null;
            try
            {
                int qd = (c[4] << 8) | c[5], an = (c[6] << 8) | c[7];
                int o = 12;
                for (int i = 0; i < qd; i++) { AdOku(c, ref o); o += 4; }
                for (int i = 0; i < an; i++)
                {
                    AdOku(c, ref o);
                    int tip = (c[o] << 8) | c[o + 1];
                    int len = (c[o + 8] << 8) | c[o + 9];
                    int veri = o + 10;
                    if (tip == 12) { int v = veri; var ad = AdOku(c, ref v); return Temizle(ad); }
                    o = veri + len;
                }
            }
            catch { }
            return null;
        }

        static string AdOku(byte[] c, ref int o)
        {
            var parca = new List<string>();
            int pos = o; bool atladi = false; int sayac = 0;
            while (pos < c.Length && sayac++ < 64)
            {
                int l = c[pos];
                if (l == 0) { pos++; break; }
                if ((l & 0xC0) == 0xC0)
                {
                    int hedef = ((l & 0x3F) << 8) | c[pos + 1];
                    if (!atladi) o = pos + 2;
                    atladi = true; pos = hedef; continue;
                }
                parca.Add(Encoding.UTF8.GetString(c, pos + 1, l));
                pos += l + 1;
            }
            if (!atladi) o = pos;
            return string.Join(".", parca);
        }

        static string Temizle(string ad)
        {
            if (string.IsNullOrEmpty(ad)) return null;
            ad = ad.TrimEnd(new[] { '.' });
            if (ad.EndsWith(".local", StringComparison.OrdinalIgnoreCase)) ad = ad.Substring(0, ad.Length - 6);
            return ad;
        }

        // Windows bilgisayarları NetBIOS ile adını söyler
        static string NetBios(IPAddress ip)
        {
            var q = new List<byte> { 0x13, 0x37, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0x20, (byte)'C', (byte)'K' };
            for (int i = 0; i < 30; i++) q.Add((byte)'A');
            q.AddRange(new byte[] { 0, 0, 0x21, 0, 1 });
            var c = Gonder(ip, 137, q.ToArray(), 700);
            if (c == null || c.Length < 57) return null;
            try
            {
                int adet = c[56];
                for (int i = 0; i < adet; i++)
                {
                    int o = 57 + i * 18;
                    if (o + 18 > c.Length) break;
                    int flag = (c[o + 16] << 8) | c[o + 17];
                    if (c[o + 15] == 0 && (flag & 0x8000) == 0)
                        return Encoding.ASCII.GetString(c, o, 15).Trim();
                }
            }
            catch { }
            return null;
        }

        static string Dns(IPAddress ip)
        {
            try
            {
                var t = System.Net.Dns.GetHostEntryAsync(ip);
                if (t.Wait(1200)) { var h = t.Result.HostName; return h != ip.ToString() ? Temizle(h.Split(new[] { '.' })[0]) : null; }
            }
            catch { }
            return null;
        }
    }


    // Windows yardımcıları: ARP sorgusu ve komut çalıştırma
    static class Ag
    {
        [DllImport("iphlpapi.dll", ExactSpelling = true)]
        static extern int SendARP(uint destIp, uint srcIp, byte[] macAddr, ref int physicalAddrLen);

        public static string Sorgula(IPAddress hedef)
        {
            try
            {
                var mac = new byte[6]; int len = 6;
                uint dst = BitConverter.ToUInt32(hedef.GetAddressBytes(), 0);
                if (SendARP(dst, 0, mac, ref len) == 0 && len > 0)
                    return string.Join(":", mac.Take(len).Select(x => x.ToString("X2")));
            }
            catch { }
            return null;
        }

        public static int Calistir(string exe, string args, StringBuilder sb)
        {
            try
            {
                var psi = new ProcessStartInfo(exe, args)
                {
                    UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardOutput = true, RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.GetEncoding(857)
                };
                using (var p = Process.Start(psi))
                {
                    string o = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
                    p.WaitForExit(30000);
                    if (sb != null) sb.AppendLine(o.Trim());
                    return p.ExitCode;
                }
            }
            catch (Exception ex) { if (sb != null) sb.AppendLine(ex.Message); return -1; }
        }

        public static uint Say(IPAddress a) { var b = a.GetAddressBytes(); return ((uint)b[0] << 24) | ((uint)b[1] << 16) | ((uint)b[2] << 8) | b[3]; }
        public static IPAddress Adr(uint v) { return new IPAddress(new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v }); }

        public static bool V4(string s, out IPAddress a)
        {
            a = null;
            s = (s ?? "").Trim();
            if (s.Split(new[] { '.' }).Length != 4) return false;
            return IPAddress.TryParse(s, out a) && a.AddressFamily == AddressFamily.InterNetwork;
        }
    }

    // ================= Hassas saat =================
    // Windows 8 ve sonrasında 100 ns çözünürlüklü sistem saati; yoksa DateTime.UtcNow
    static class Saat
    {
        [DllImport("kernel32.dll")] static extern void GetSystemTimePreciseAsFileTime(out long ft);
        static bool hassas = true;
        static long ofsetTik; // üst sunucuya göre düzeltme (100 ns)

        public static DateTime Ham()
        {
            if (hassas)
            {
                try { long ft; GetSystemTimePreciseAsFileTime(out ft); return DateTime.FromFileTimeUtc(ft); }
                catch { hassas = false; }
            }
            return DateTime.UtcNow;
        }

        // Dağıtılan saat = bilgisayarın saati + düzeltme
        public static DateTime Simdi() { return Ham().AddTicks(Interlocked.Read(ref ofsetTik)); }
        public static double OfsetMs { get { return Interlocked.Read(ref ofsetTik) / 10000.0; } set { Interlocked.Exchange(ref ofsetTik, (long)(value * 10000.0)); } }

        static readonly DateTime Devir0 = new DateTime(1900, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        static readonly DateTime Devir1 = Devir0.AddSeconds(4294967296.0); // 7 Şubat 2036

        public static ulong Ntp(DateTime utc)
        {
            long tik = (utc - Devir0).Ticks;
            ulong sn = (ulong)(tik / TimeSpan.TicksPerSecond) & 0xFFFFFFFFUL;
            ulong kesir = (ulong)((tik % TimeSpan.TicksPerSecond) * 4294967296L / TimeSpan.TicksPerSecond);
            return (sn << 32) | kesir;
        }

        public static DateTime Tarih(ulong v)
        {
            ulong sn = v >> 32, kesir = v & 0xFFFFFFFFUL;
            var taban = (sn & 0x80000000UL) != 0 ? Devir0 : Devir1; // 2036 sonrası ikinci devir
            return taban.AddTicks((long)sn * TimeSpan.TicksPerSecond + (long)(kesir * TimeSpan.TicksPerSecond / 4294967296UL));
        }

        public static ulong Oku64(byte[] b, int o) { ulong v = 0; for (int i = 0; i < 8; i++) v = (v << 8) | b[o + i]; return v; }
        public static void Yaz64(byte[] b, int o, ulong v) { for (int i = 7; i >= 0; i--) { b[o + i] = (byte)v; v >>= 8; } }
        public static uint Oku32(byte[] b, int o) { return ((uint)b[o] << 24) | ((uint)b[o + 1] << 16) | ((uint)b[o + 2] << 8) | b[o + 3]; }
        public static void Yaz32(byte[] b, int o, uint v) { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; }
        // NTP'nin 16.16 sabit noktalı saniye biçimi
        public static uint Sabit(double sn) { return (uint)Math.Max(0, Math.Min(65535.99, sn) * 65536.0); }
        public static double Sabit(uint v) { return v / 65536.0; }
    }

    // ================= NTP istemcisi (üst sunucuya soru) =================
    class SntpSonuc
    {
        public double OfsetMs, GecikmeMs, KokGecikme, KokDagilma; public int Stratum; public IPAddress Adres; public string Hata;
    }

    static class Sntp
    {
        public static SntpSonuc Sor(string sunucu, int port, int beklemeMs)
        {
            var s = new SntpSonuc();
            try
            {
                IPAddress ip;
                if (!IPAddress.TryParse(sunucu.Trim(), out ip))
                {
                    var t = System.Net.Dns.GetHostAddressesAsync(sunucu.Trim());
                    if (!t.Wait(3000)) { s.Hata = Dil.T("adres çözülemedi", "name not resolved", "Name nicht aufgelöst"); return s; }
                    ip = t.Result.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork);
                    if (ip == null) { s.Hata = Dil.T("adres çözülemedi", "name not resolved", "Name nicht aufgelöst"); return s; }
                }
                s.Adres = ip;
                using (var u = new UdpClient(AddressFamily.InterNetwork))
                {
                    u.Client.ReceiveTimeout = beklemeMs;
                    var q = new byte[48];
                    q[0] = (0 << 6) | (4 << 3) | 3; // LI 0, sürüm 4, istemci
                    var t1 = Saat.Ham();
                    ulong t1n = Saat.Ntp(t1);
                    Saat.Yaz64(q, 40, t1n);
                    u.Send(q, q.Length, new IPEndPoint(ip, port));
                    var uc = new IPEndPoint(IPAddress.Any, 0);
                    byte[] r;
                    while (true)
                    {
                        r = u.Receive(ref uc);
                        if (r.Length >= 48 && Saat.Oku64(r, 24) == t1n) break; // başka pakete cevap değilse
                    }
                    var t4 = Saat.Ham();
                    int li = r[0] >> 6, mod = r[0] & 7;
                    s.Stratum = r[1];
                    if (mod != 4 && mod != 5) { s.Hata = Dil.T("geçersiz cevap", "invalid reply", "ungültige Antwort"); return s; }
                    if (li == 3 || s.Stratum == 0 || s.Stratum > 15) { s.Hata = Dil.T("sunucunun saati eşitli değil", "server is not synchronised", "Server ist nicht synchronisiert"); return s; }
                    double T1 = 0, T2 = (Saat.Tarih(Saat.Oku64(r, 32)) - t1).TotalMilliseconds, T3 = (Saat.Tarih(Saat.Oku64(r, 40)) - t1).TotalMilliseconds, T4 = (t4 - t1).TotalMilliseconds;
                    s.OfsetMs = ((T2 - T1) + (T3 - T4)) / 2.0;
                    s.GecikmeMs = Math.Max(0, (T4 - T1) - (T3 - T2));
                    s.KokGecikme = Saat.Sabit(Saat.Oku32(r, 4));
                    s.KokDagilma = Saat.Sabit(Saat.Oku32(r, 8));
                }
            }
            catch (SocketException) { s.Hata = Dil.T("cevap yok", "no reply", "keine Antwort"); }
            catch (Exception ex) { s.Hata = ex.Message; }
            return s;
        }
    }

    // ================= NTP sunucusu =================
    class Istemci
    {
        public IPAddress Ip; public string Mac = "", Ad = ""; public int Sayac, Surum; public DateTime Ilk, Son; public double? FarkMs;
    }

    class NtpSunucu
    {
        public IPAddress Adres = IPAddress.Any;
        public int Port = 123;
        public bool UstKaynak;          // false: bu bilgisayarın saati, true: başka NTP sunucusu
        public string UstSunucu = "pool.ntp.org";
        public int YerelStratum = 10;
        public event Action<string> Log;
        public event Action Degisti;
        public event Action SaatDurumu;

        // Cevaplarda kullanılan durum
        public volatile bool Senkron;
        public int Stratum = 16;
        public byte[] RefId = Encoding.ASCII.GetBytes("INIT");
        public double KokGecikme, KokDagilma;
        public DateTime RefZaman;
        public string UstDurum = "";
        public long Cevap;

        readonly object kilit = new object();
        readonly Dictionary<string, Istemci> istemciler = new Dictionary<string, Istemci>();
        UdpClient sock;
        volatile bool calisiyor;
        readonly ManualResetEvent dur = new ManualResetEvent(false);

        void Yaz(string s) { var h = Log; if (h != null) h(s); }
        void Bildir() { var h = Degisti; if (h != null) h(); }

        public List<Istemci> Istemciler()
        {
            lock (kilit)
                return istemciler.Values.Select(i => new Istemci { Ip = i.Ip, Mac = i.Mac, Ad = i.Ad, Sayac = i.Sayac, Surum = i.Surum, Ilk = i.Ilk, Son = i.Son, FarkMs = i.FarkMs })
                    .OrderBy(i => Ag.Say(i.Ip)).ToList();
        }

        public void Baslat()
        {
            sock = new UdpClient(AddressFamily.InterNetwork);
            try { sock.Client.IOControl(-1744830452, new byte[] { 0 }, null); } catch { } // Windows: ICMP hatası okumayı bozmasın
            try { sock.Client.ExclusiveAddressUse = true; } catch { }
            sock.Client.Bind(new IPEndPoint(Adres, Port));
            calisiyor = true; dur.Reset();
            if (UstKaynak)
            {
                Senkron = false; Stratum = 16; RefId = Encoding.ASCII.GetBytes("INIT");
                UstDurum = Dil.T("Üst sunucuya bağlanılıyor…", "Connecting to upstream server…", "Verbinde mit übergeordnetem Server…");
                new Thread(UstDongu) { IsBackground = true }.Start();
            }
            else
            {
                Saat.OfsetMs = 0;
                Senkron = true; Stratum = Math.Max(1, Math.Min(15, YerelStratum)); RefId = Encoding.ASCII.GetBytes("LOCL");
                KokGecikme = 0; KokDagilma = 0.010; RefZaman = Saat.Simdi();
                UstDurum = "";
            }
            // İlk cevap gecikmesin diye cevap kodunu önceden derlet (JIT)
            try { var isin = new byte[48]; isin[0] = (4 << 3) | 3; Isle(isin, Saat.Simdi()); Saat.Ntp(Saat.Simdi()); } catch { }
            new Thread(Dongu) { IsBackground = true, Priority = ThreadPriority.AboveNormal }.Start();
            Yaz(Dil.T("Sunucu başladı: ", "Server started: ", "Server gestartet: ") + (Adres.Equals(IPAddress.Any) ? Dil.T("tüm kartlar", "all cards", "alle Karten") : Adres.ToString()) + ":" + Port);
        }

        public void Durdur()
        {
            calisiyor = false; dur.Set();
            try { if (sock != null) sock.Close(); } catch { }
            Saat.OfsetMs = 0;
        }

        void Dongu()
        {
            while (calisiyor)
            {
                var uc = new IPEndPoint(IPAddress.Any, 0);
                byte[] p;
                try { p = sock.Receive(ref uc); } catch { if (!calisiyor) break; continue; }
                var alis = Saat.Simdi();
                try
                {
                    var r = Isle(p, alis);
                    if (r == null) continue;
                    Saat.Yaz64(r, 40, Saat.Ntp(Saat.Simdi())); // gönderim zamanı en son anda
                    sock.Send(r, r.Length, uc);
                    Interlocked.Increment(ref Cevap);
                    Kaydet(uc.Address, p, alis);
                }
                catch (Exception ex) { Yaz(Dil.T("Hata: ", "Error: ", "Fehler: ") + ex.Message); }
            }
        }

        // Gelen isteğe NTP cevabı (gönderim zamanı hariç)
        public byte[] Isle(byte[] q, DateTime alis)
        {
            if (q == null || q.Length < 48) return null;
            int mod = q[0] & 7, surum = (q[0] >> 3) & 7;
            if (mod != 3 || surum < 1 || surum > 4) return null;
            var r = new byte[48];
            bool sen = Senkron;
            int li = sen ? 0 : 3;
            r[0] = (byte)((li << 6) | (surum << 3) | 4);
            r[1] = (byte)(sen ? Stratum : 16);
            r[2] = q[2];
            r[3] = unchecked((byte)(sbyte)-20); // ~1 µs
            Saat.Yaz32(r, 4, Saat.Sabit(KokGecikme));
            Saat.Yaz32(r, 8, Saat.Sabit(KokDagilma));
            Array.Copy(RefId, 0, r, 12, 4);
            Saat.Yaz64(r, 16, sen ? Saat.Ntp(RefZaman) : 0);
            Array.Copy(q, 40, r, 24, 8);                    // origin = istemcinin gönderim zamanı
            Saat.Yaz64(r, 32, Saat.Ntp(alis));              // alış
            Saat.Yaz64(r, 40, Saat.Ntp(Saat.Simdi()));      // gönderim
            return r;
        }

        void Kaydet(IPAddress ip, byte[] q, DateTime alis)
        {
            bool yeni = false; Istemci k;
            double? fark = null;
            ulong tx = Saat.Oku64(q, 40);
            if (tx != 0)
            {
                double f = (Saat.Tarih(tx) - alis).TotalMilliseconds;
                if (Math.Abs(f) < 86400000.0 * 366) fark = f;  // bazı cihazlar bu alana rastgele değer yazar
            }
            lock (kilit)
            {
                string a = ip.ToString();
                if (!istemciler.TryGetValue(a, out k)) { k = new Istemci { Ip = ip, Ilk = DateTime.Now }; istemciler[a] = k; yeni = true; }
                k.Sayac++; k.Son = DateTime.Now; k.Surum = (q[0] >> 3) & 7; k.FarkMs = fark;
            }
            if (yeni)
            {
                Yaz(ip + Dil.T(" saat istedi (NTPv", " requested the time (NTPv", " hat die Zeit angefragt (NTPv") + k.Surum + ")");
                Task.Run(() =>
                {
                    string mac = Ag.Sorgula(ip) ?? "";
                    string ad = CihazBilgi.Ad(ip);
                    lock (kilit) { k.Mac = mac; k.Ad = ad ?? ""; }
                    Bildir();
                });
            }
            Bildir();
        }

        // Üst sunucudan düzenli olarak saat al (64 sn'de bir, 4 ölçümden en kısa gecikmeli olan)
        void UstDongu()
        {
            DateTime sonHataLog = DateTime.MinValue;
            bool ilk = true;
            while (calisiyor)
            {
                SntpSonuc en = null; string hata = null;
                for (int i = 0; i < 4 && calisiyor; i++)
                {
                    string host = UstSunucu; int port = 123;
                    int ik = host.LastIndexOf(':');
                    if (ik > 0 && host.IndexOf(':') == ik) { int pp; if (int.TryParse(host.Substring(ik + 1), out pp) && pp > 0 && pp < 65536) { port = pp; host = host.Substring(0, ik); } }
                    var s = Sntp.Sor(host, port, 1500);
                    if (s.Hata == null) { if (en == null || s.GecikmeMs < en.GecikmeMs) en = s; }
                    else hata = s.Hata;
                    if (dur.WaitOne(300)) break;
                }
                if (!calisiyor) break;
                if (en != null)
                {
                    double eski = Saat.OfsetMs;
                    Saat.OfsetMs = en.OfsetMs; // ölçüm düzeltmesiz (Ham) saatle yapıldı

                    Stratum = Math.Min(15, en.Stratum + 1);
                    RefId = en.Adres.GetAddressBytes();
                    KokGecikme = en.KokGecikme + en.GecikmeMs / 1000.0;
                    KokDagilma = en.KokDagilma + en.GecikmeMs / 2000.0 + 0.001;
                    RefZaman = Saat.Simdi();
                    bool once = Senkron;
                    Senkron = true;
                    UstDurum = UstSunucu + " (" + en.Adres + ")  ·  stratum " + en.Stratum + "  ·  " + Dil.T("gecikme ", "delay ", "Verzögerung ") + en.GecikmeMs.ToString("0.0") + " ms";
                    if (!once || ilk) Yaz(Dil.T("Üst sunucuyla eşitlendi: ", "Synchronised with upstream: ", "Mit übergeordnetem Server synchronisiert: ") + UstSunucu + Dil.T(", fark ", ", offset ", ", Abweichung ") + FarkYazi(en.OfsetMs));
                    else if (Math.Abs(en.OfsetMs - eski) > 100) Yaz(Dil.T("Saat düzeltmesi değişti: ", "Clock correction changed: ", "Zeitkorrektur geändert: ") + FarkYazi(en.OfsetMs));
                    ilk = false;
                }
                else
                {
                    UstDurum = UstSunucu + ": " + (hata ?? "?");
                    if (DateTime.Now - sonHataLog > TimeSpan.FromMinutes(10))
                    {
                        Yaz(Dil.T("Üst sunucuya ulaşılamadı (", "Upstream server not reachable (", "Übergeordneter Server nicht erreichbar (") + UstSunucu + ": " + hata + ")" +
                            (Senkron ? Dil.T(". Son düzeltmeyle devam ediliyor.", ". Continuing with the last correction.", ". Letzte Korrektur wird weiter verwendet.") : Dil.T(". Cihazlara \"eşitli değil\" bildiriliyor.", ". Devices are told \"not synchronised\".", ". Geräte erhalten \"nicht synchronisiert\".")));
                        sonHataLog = DateTime.Now;
                    }
                }
                var h = SaatDurumu; if (h != null) h();
                if (dur.WaitOne(en != null ? 64000 : 15000)) break;
            }
        }

        public static string FarkYazi(double ms)
        {
            string i = ms >= 0 ? "+" : "−"; double a = Math.Abs(ms);
            if (a >= 86400000) return i + (a / 86400000).ToString("0.#", Dil.Kultur) + Dil.T(" gün", " days", " Tage");
            if (a >= 3600000) return i + (a / 3600000).ToString("0.#", Dil.Kultur) + Dil.T(" sa", " h", " Std.");
            if (a >= 1000) return i + (a / 1000).ToString(a >= 60000 ? "0" : "0.00", Dil.Kultur) + " s";
            return i + a.ToString("0.0", Dil.Kultur) + " ms";
        }
    }

    // ================= Kılavuz (exe içine gömülü Markdown → HTML) =================
    static class Kilavuz
    {
        public static string Md(string kod)
        {
            try
            {
                var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("kilavuz-" + kod + ".md");
                if (s == null) return null;
                using (var r = new StreamReader(s, Encoding.UTF8)) return r.ReadToEnd();
            }
            catch { return null; }
        }

        static string Esc(string s) { return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;"); }

        static string Satir(string s)
        {
            s = Esc(s);
            s = Regex.Replace(s, @"`([^`]+)`", "<code>$1</code>");
            s = Regex.Replace(s, @"\*\*(.+?)\*\*", "<b>$1</b>");
            s = Regex.Replace(s, @"\[([^\]]+)\]\(([^)\s]+)\)", "<a href=\"$2\">$1</a>");
            return s;
        }

        // Kılavuzda kullanılan kadar Markdown: başlık {#id}, paragraf, liste, tablo, kod, alıntı. Resimler programda gösterilmez.
        public static string Html(string md)
        {
            var sb = new StringBuilder();
            var para = new List<string>(); string liste = null; List<string[]> tablo = null; bool kod = false;
            Action kapat = () =>
            {
                if (para.Count > 0) { sb.Append("<p>").Append(string.Join(" ", para)).Append("</p>\n"); para.Clear(); }
                if (liste != null) { sb.Append("</").Append(liste).Append(">\n"); liste = null; }
                if (tablo != null)
                {
                    sb.Append("<table>");
                    for (int i = 0; i < tablo.Count; i++)
                    {
                        sb.Append("<tr>");
                        foreach (var c in tablo[i]) sb.Append(i == 0 ? "<th>" : "<td>").Append(Satir(c)).Append(i == 0 ? "</th>" : "</td>");
                        sb.Append("</tr>");
                    }
                    sb.Append("</table>\n"); tablo = null;
                }
            };
            foreach (var ham in (md ?? "").Replace("\r", "").Split('\n'))
            {
                if (kod) { if (ham.StartsWith("```")) { sb.Append("</pre>\n"); kod = false; } else sb.Append(Esc(ham)).Append("\n"); continue; }
                if (ham.StartsWith("```")) { kapat(); sb.Append("<pre>"); kod = true; continue; }
                string t = ham.Trim();
                if (t == "") { kapat(); continue; }
                var m = Regex.Match(t, @"^(#{1,3})\s+(.*?)(?:\s+\{#([\w-]+)\})?$");
                if (m.Success)
                {
                    kapat(); int n = m.Groups[1].Length;
                    sb.Append("<h").Append(n).Append(m.Groups[3].Success ? " id=\"" + m.Groups[3].Value + "\"" : "").Append(">").Append(Satir(m.Groups[2].Value)).Append("</h").Append(n).Append(">\n");
                    continue;
                }
                if (t.StartsWith("|"))
                {
                    if (tablo == null) { kapat(); tablo = new List<string[]>(); }
                    var h = t.Trim('|').Split('|').Select(x => x.Trim()).ToArray();
                    if (!h.All(x => Regex.IsMatch(x, @"^:?-+:?$"))) tablo.Add(h);
                    continue;
                }
                if (Regex.IsMatch(t, @"^!\[[^\]]*\]\([^)]+\)$")) { kapat(); continue; }
                m = Regex.Match(t, @"^([-*]|\d+\.)\s+(.*)$");
                if (m.Success)
                {
                    string tur = char.IsDigit(m.Groups[1].Value[0]) ? "ol" : "ul";
                    if (liste != tur) { kapat(); sb.Append("<").Append(tur).Append(">\n"); liste = tur; }
                    sb.Append("<li>").Append(Satir(m.Groups[2].Value)).Append("</li>\n");
                    continue;
                }
                if (t.StartsWith(">")) { kapat(); sb.Append("<blockquote>").Append(Satir(t.TrimStart('>').Trim())).Append("</blockquote>\n"); continue; }
                if (liste != null || tablo != null) kapat();
                para.Add(Satir(t));
            }
            kapat();
            if (kod) sb.Append("</pre>\n");
            return sb.ToString();
        }

        public static string Sayfa(string md, bool koyu)
        {
            string z = koyu ? "#1c1e22" : "#f4f7fb", y = koyu ? "#26292e" : "#ffffff", m = koyu ? "#e4e8ee" : "#283241", k = koyu ? "#4e545e" : "#c8cdd4", a = koyu ? "#9fd0ff" : "#1565c0", kz = koyu ? "#16181c" : "#eef2f7";
            return "<!DOCTYPE html><html><head><meta charset=\"utf-8\"><meta http-equiv=\"X-UA-Compatible\" content=\"IE=edge\"><style>" +
                "body{margin:0;background:" + z + ";color:" + m + ";font:15px/1.55 'Segoe UI',sans-serif}" +
                ".s{max-width:760px;margin:0 auto;padding:18px 26px 40px;background:" + y + ";min-height:100%}" +
                "h1{font:600 24px 'Segoe UI Semibold','Segoe UI',sans-serif;margin:6px 0 4px;color:#1e90ff}" +
                "h2{font:600 19px 'Segoe UI Semibold','Segoe UI',sans-serif;margin:28px 0 8px;padding-top:12px;border-top:1px solid " + k + "}" +
                "h3{font:600 16px 'Segoe UI Semibold','Segoe UI',sans-serif;margin:18px 0 6px}" +
                "a{color:" + a + "}code{font:13px Consolas,monospace;background:" + kz + ";padding:1px 4px;border-radius:3px}" +
                "pre{font:13px/1.45 Consolas,monospace;background:" + kz + ";border:1px solid " + k + ";padding:10px 12px;overflow:auto}" +
                "table{border-collapse:collapse;width:100%;margin:8px 0}th,td{border:1px solid " + k + ";padding:6px 8px;text-align:left;vertical-align:top}th{background:" + kz + "}" +
                "blockquote{margin:12px 0;padding:8px 12px;border-left:4px solid #1e90ff;background:" + kz + "}li{margin:3px 0}" +
                "</style></head><body><div class=\"s\">" + Html(md) + "</div></body></html>";
        }
    }

    class KilavuzForm : Form
    {
        static KilavuzForm acik;
        readonly WebBrowser wb;
        string bekleyen;

        public static void Goster(string bolum)
        {
            if (acik == null || acik.IsDisposed) { acik = new KilavuzForm(); acik.Show(); }
            else { if (acik.WindowState == FormWindowState.Minimized) acik.WindowState = FormWindowState.Normal; acik.Activate(); }
            acik.Git(bolum);
        }

        KilavuzForm()
        {
            Text = Dil.T("Kılavuz", "Manual", "Handbuch") + " · " + AnaForm.KisaAd;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(860, Math.Min(820, Screen.PrimaryScreen.WorkingArea.Height - 40));
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            wb = new WebBrowser { Dock = DockStyle.Fill, IsWebBrowserContextMenuEnabled = false, AllowWebBrowserDrop = false, ScriptErrorsSuppressed = true };
            wb.Navigating += (o, e) =>
            {
                string u = e.Url.ToString();
                if (u.StartsWith("http") || u.StartsWith("mailto:")) { e.Cancel = true; AnaForm.Ac(u); }
            };
            wb.DocumentCompleted += (o, e) => { if (bekleyen != null) { Kaydir(bekleyen); bekleyen = null; } };
            Controls.Add(wb);
            Tema.Uygula(this);
            string md = Kilavuz.Md(Dil.Kodlar[Dil.K]) ?? Kilavuz.Md("tr") ?? "# " + AnaForm.Baslik;
            wb.DocumentText = Kilavuz.Sayfa(md, Tema.Koyu);
        }

        void Git(string b)
        {
            if (string.IsNullOrEmpty(b)) return;
            if (wb.ReadyState == WebBrowserReadyState.Complete && wb.Document != null) Kaydir(b); else bekleyen = b;
        }

        void Kaydir(string b) { try { var el = wb.Document.GetElementById(b); if (el != null) el.ScrollIntoView(true); } catch { } }
    }

    // ================= Windows ile başlat =================
    // Program yönetici izni istediği için kayıt defteri (Run) yerine zamanlanmış görev: her açılışta izin sorulmaz
    static class WindowsBaslat
    {
        public static string Gorev = "Technoscope NTP Server";
        public const string Arg = "--acilis";   // programı Windows'un açtığını belli eder

        static int Calistir(string arg, StringBuilder cikti)
        {
            var bilgi = new ProcessStartInfo("schtasks.exe", arg) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
            if (cikti != null) bilgi.StandardOutputEncoding = Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
            using (var p = Process.Start(bilgi))
            {
                p.ErrorDataReceived += (o, e) => { };
                p.BeginErrorReadLine();
                string c = p.StandardOutput.ReadToEnd();
                p.WaitForExit();
                if (cikti != null) cikti.Append(c);
                return p.ExitCode;
            }
        }

        // Görevdeki program yolu; görev yoksa null
        public static string Kayitli()
        {
            try
            {
                var sb = new StringBuilder();
                if (Calistir("/query /tn \"" + Gorev + "\" /xml", sb) != 0) return null;
                var m = Regex.Match(sb.ToString(), "<Command>(.*?)</Command>");
                return m.Success ? WebUtility.HtmlDecode(m.Groups[1].Value).Trim('"') : null;
            }
            catch { return null; }
        }

        public static string Xml(string exe, string kullanici)
        {
            Func<string, string> k = System.Security.SecurityElement.Escape;
            return "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">" +
                "<RegistrationInfo><Author>Technoscope</Author><Description>Technoscope NTP Server</Description></RegistrationInfo>" +
                "<Triggers><LogonTrigger><Enabled>true</Enabled><UserId>" + k(kullanici) + "</UserId></LogonTrigger></Triggers>" +
                "<Principals><Principal id=\"Author\"><UserId>" + k(kullanici) + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>" +
                "<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>" +
                "<AllowHardTerminate>true</AllowHardTerminate><Enabled>true</Enabled><ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Priority>5</Priority></Settings>" +
                "<Actions Context=\"Author\"><Exec><Command>" + k(exe) + "</Command><Arguments>" + Arg + "</Arguments><WorkingDirectory>" + k(Path.GetDirectoryName(exe)) + "</WorkingDirectory></Exec></Actions></Task>";
        }

        public static void Ayarla(bool ac)
        {
            if (!ac)
            {
                if (Kayitli() != null && Calistir("/delete /f /tn \"" + Gorev + "\"", null) != 0) throw new Exception("schtasks /delete");
                return;
            }
            string xml = Path.Combine(Path.GetTempPath(), "technoscope-ntp-gorev.xml");
            File.WriteAllText(xml, Xml(Application.ExecutablePath, WindowsIdentity.GetCurrent().Name), Encoding.Unicode);
            try { if (Calistir("/create /f /tn \"" + Gorev + "\" /xml \"" + xml + "\"", null) != 0) throw new Exception("schtasks /create"); }
            finally { try { File.Delete(xml); } catch { } }
        }

        // Güncelleme exe'nin adını değiştirir: görev eski ya da artık olmayan dosyayı gösteriyorsa bu exe'ye çevrilir
        public static void Duzelt(string eski)
        {
            try
            {
                var yol = Kayitli(); if (yol == null) return;
                if (!File.Exists(yol) || eski != null && string.Equals(yol, eski, StringComparison.OrdinalIgnoreCase)) Ayarla(true);
            }
            catch { }
        }
    }

    // ================= Güncelleme (soran) =================
    // Açılışta GitHub'daki son sürüme bir kez bakar. Yeni sürüm varsa başlıkta sarı bir bağlantı gösterir.
    // Asla kendiliğinden kurmaz: kullanıcı "Güncelle"ye basıp onaylarsa zip'i indirir, yeni exe'yi aynı klasöre koyar,
    // yeni programı açar ve eski exe'yi sildirir. Ayarlar (%APPDATA%) olduğu gibi kalır.
    static class Guncelleme
    {
        const string Repo = "Technoscope-Tv/ntp-server";
        static readonly object kilit = new object();
        static bool soruldu, indiriliyor;
        static string yeniSurum, zipAdres, sayfaAdres;
        static Action bulundu;
        static LinkLabel baglanti;

        static bool TestModu()
        {
            foreach (var a in Environment.GetCommandLineArgs()) if (a == "--selftest" || a == "--ekran") return true;
            return false;
        }

        // Yeni sürüm açılınca eskisini siler (eski program kapanana kadar birkaç saniye dener)
        public static void EskiyiSil()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "--eskisini-sil");
            if (!TestModu())
            {
                KisayolAdlandir();
                WindowsBaslat.Duzelt(i >= 0 && i + 1 < args.Length ? args[i + 1] : null);
            }
            if (i < 0 || i + 1 >= args.Length) return;
            string eski = args[i + 1];
            if (string.Equals(Path.GetFullPath(eski), Path.GetFullPath(Application.ExecutablePath), StringComparison.OrdinalIgnoreCase)) return;
            new Thread(() =>
            {
                KisayollariDuzelt(eski, Application.ExecutablePath, Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory));
                for (int k = 0; k < 60; k++)
                {
                    try { if (!File.Exists(eski)) return; File.Delete(eski); return; }
                    catch { Thread.Sleep(500); }
                }
            }) { IsBackground = true }.Start();
        }

        // Güncellemeden sonra masaüstündeki kısayollar yeni exe'yi göstersin: hedefi eski exe olan ya da
        // aynı klasörde artık bulunmayan eski bir sürümü gösteren kısayollar çevrilir.
        public static void KisayollariDuzelt(string eski, string yeni, params string[] klasorler)
        {
            try
            {
                var t = Type.GetTypeFromProgID("WScript.Shell");
                if (t == null) return;
                string yeniTam = Path.GetFullPath(yeni), eskiTam = Path.GetFullPath(eski), klasor = Path.GetDirectoryName(yeniTam);
                Func<string, string> kok = ad => Regex.Replace(Path.GetFileNameWithoutExtension(ad), @"_v\d+(\.\d+)*(_yeni)?$", "", RegexOptions.IgnoreCase);
                string urun = kok(yeniTam);
                Func<string, bool> eskiMi = h =>
                {
                    if (string.IsNullOrEmpty(h)) return false;
                    string tam = Path.GetFullPath(h);
                    if (string.Equals(tam, yeniTam, StringComparison.OrdinalIgnoreCase)) return false;
                    if (string.Equals(tam, eskiTam, StringComparison.OrdinalIgnoreCase)) return true;
                    return string.Equals(Path.GetDirectoryName(tam), klasor, StringComparison.OrdinalIgnoreCase)
                        && tam.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && urun != "" && string.Equals(kok(tam), urun, StringComparison.OrdinalIgnoreCase) && !File.Exists(tam);
                };
                object kabuk = Activator.CreateInstance(t);
                try
                {
                    foreach (var d in klasorler)
                    {
                        if (string.IsNullOrEmpty(d) || !Directory.Exists(d)) continue;
                        foreach (var dosya in Directory.GetFiles(d, "*.lnk"))
                        {
                            object k = null;
                            try
                            {
                                k = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, kabuk, new object[] { dosya });
                                var kt = k.GetType();
                                string hedef = kt.InvokeMember("TargetPath", BindingFlags.GetProperty, null, k, null) as string;
                                if (!eskiMi(hedef)) continue;
                                kt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, k, new object[] { yeniTam });
                                kt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, k, new object[] { klasor });
                                string ikon = kt.InvokeMember("IconLocation", BindingFlags.GetProperty, null, k, null) as string ?? "";
                                int virgul = ikon.LastIndexOf(',');
                                string ikonDosya = virgul >= 0 ? ikon.Substring(0, virgul) : ikon;
                                if (ikonDosya.Trim() == "" || eskiMi(ikonDosya.Trim()))
                                    kt.InvokeMember("IconLocation", BindingFlags.SetProperty, null, k, new object[] { yeniTam + ",0" });
                                kt.InvokeMember("Save", BindingFlags.InvokeMethod, null, k, null);
                            }
                            catch { }   // ortak masaüstü yönetici izni ister; olmazsa geç
                            finally { if (k != null) try { Marshal.ReleaseComObject(k); } catch { } }
                        }
                    }
                }
                finally { try { Marshal.ReleaseComObject(kabuk); } catch { } }
            }
            catch { }
        }

        // v2.0: eski adlı kısayol yeni adı alır; masaüstünde ikinci kısayol kalmaz
        public static void KisayolAdlandir(string klasor = null)
        {
            try
            {
                klasor = klasor ?? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                string eski = Path.Combine(klasor, "Technoscope NTP Server.lnk"), yeni = Path.Combine(klasor, AnaForm.KisaAd + ".lnk");
                if (!File.Exists(eski)) return;
                if (File.Exists(yeni)) File.Delete(eski); else File.Move(eski, yeni);
            }
            catch { }
        }

        // Verilen klasöre (masaüstü) "NTP Server" kısayolu koyar; varsa bu exe'ye çevrilir
        public static string KisayolOlustur(string klasor, string exe)
        {
            var t = Type.GetTypeFromProgID("WScript.Shell");
            if (t == null) throw new Exception("WScript.Shell");
            KisayolAdlandir(klasor);
            string yol = Path.Combine(klasor, AnaForm.KisaAd + ".lnk");
            object kabuk = Activator.CreateInstance(t), k = null;
            try
            {
                k = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, kabuk, new object[] { yol });
                var kt = k.GetType();
                kt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, k, new object[] { exe });
                kt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, k, new object[] { Path.GetDirectoryName(exe) });
                kt.InvokeMember("IconLocation", BindingFlags.SetProperty, null, k, new object[] { exe + ",0" });
                kt.InvokeMember("Description", BindingFlags.SetProperty, null, k, new object[] { AnaForm.KisaAd });
                kt.InvokeMember("Save", BindingFlags.InvokeMethod, null, k, null);
            }
            finally
            {
                if (k != null) try { Marshal.ReleaseComObject(k); } catch { }
                try { Marshal.ReleaseComObject(kabuk); } catch { }
            }
            return yol;
        }

        // Kısayolun gösterdiği dosya (otomatik test için)
        public static string KisayolHedefi(string lnk)
        {
            var t = Type.GetTypeFromProgID("WScript.Shell");
            object kabuk = Activator.CreateInstance(t);
            object k = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, kabuk, new object[] { lnk });
            return k.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, k, null) as string;
        }

        // Başlıktaki "by Kamil Özgen · Technoscope" yazısının ve denetle düğmesinin yerine bağlantıyı koyar
        public static void Bagla(Form f, Label by, LinkLabel denetle, Func<bool> mesgul, string baslik, string mesgulYazi)
        {
            if (TestModu() || by.Parent == null) return;
            var lnk = new LinkLabel
            {
                AutoSize = true, Location = by.Location, BackColor = by.BackColor, Font = new Font(by.Font, FontStyle.Bold),
                LinkColor = Color.FromArgb(255, 204, 51), ActiveLinkColor = Color.White, LinkBehavior = LinkBehavior.HoverUnderline, Visible = false
            };
            by.Parent.Controls.Add(lnk);
            lnk.BringToFront();
            baglanti = lnk;
            Action goster = () =>
            {
                if (lnk.IsDisposed || yeniSurum == null) return;
                lnk.Text = string.Format(Dil.T("Yeni sürüm v{0} hazır · Güncelle", "New version v{0} available · Update", "Neue Version v{0} verfügbar · Aktualisieren"), yeniSurum);
                lnk.Visible = true;
                by.Visible = false;
                denetle.Visible = false;
            };
            denetle.Click += (o, e) => Denetle(f, denetle, mesgul, baslik, mesgulYazi);
            lnk.LinkClicked += (o, e) => Tikla(f, lnk, mesgul, baslik, mesgulYazi);
            if (yeniSurum != null) { goster(); return; }
            Action bul = () =>
            {
                try
                {
                    if (f.IsDisposed) return;
                    if (f.IsHandleCreated) f.BeginInvoke(goster);
                    else f.HandleCreated += (o, e) => f.BeginInvoke(goster);
                }
                catch { }
            };
            lock (kilit) bulundu += bul;
            f.FormClosed += (o, e) => { lock (kilit) bulundu -= bul; };
            if (soruldu) return;
            soruldu = true;
            new Thread(Sor) { IsBackground = true }.Start();
        }

        static HttpWebRequest Istek(string adres, int sure)
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2
            var r = (HttpWebRequest)WebRequest.Create(adres);
            r.UserAgent = "Technoscope-Tools";
            r.Timeout = sure;
            r.ReadWriteTimeout = sure;
            return r;
        }

        static void Sor()
        {
            try { Bak(); }
            catch { } // İnternet yoksa sessizce geç
        }

        // true: yeni sürüm var; false: güncel; GitHub'a ulaşılamazsa hata fırlatır
        static bool Bak()
        {
            var r = Istek("https://api.github.com/repos/" + Repo + "/releases/latest", 8000);
            r.Accept = "application/vnd.github+json";
            string j;
            using (var y = r.GetResponse())
            using (var s = new StreamReader(y.GetResponseStream(), Encoding.UTF8)) j = s.ReadToEnd();
            var m = Regex.Match(j, "\"tag_name\"\\s*:\\s*\"v?(\\d+)\\.(\\d+)");
            if (!m.Success) throw new Exception("tag_name");
            int maj = int.Parse(m.Groups[1].Value), min = int.Parse(m.Groups[2].Value);
            var bu = Assembly.GetExecutingAssembly().GetName().Version;
            if (maj < bu.Major || (maj == bu.Major && min <= bu.Minor)) return false;
            var z = Regex.Match(j, "\"browser_download_url\"\\s*:\\s*\"([^\"]+\\.zip)\"");
            var h = Regex.Match(j, "\"html_url\"\\s*:\\s*\"([^\"]+/releases/tag/[^\"]+)\"");
            zipAdres = z.Success ? z.Groups[1].Value : null;
            sayfaAdres = h.Success ? h.Groups[1].Value : "https://github.com/" + Repo + "/releases/latest";
            yeniSurum = maj + "." + min;
            Action a;
            lock (kilit) a = bulundu;
            if (a != null) a();
            return true;
        }

        // "Güncellemeleri denetle" bağlantısı: sonucu her durumda söyler
        static void Denetle(Form f, LinkLabel btn, Func<bool> mesgul, string baslik, string mesgulYazi)
        {
            if (indiriliyor) return;
            string yazi = btn.Text;
            btn.Enabled = false;
            btn.Text = Dil.T("Denetleniyor…", "Checking…", "Wird geprüft…");
            new Thread(() =>
            {
                bool yeni = false; string hata = null;
                try { yeni = Bak(); }
                catch (Exception ex) { hata = ex.Message; }
                try
                {
                    f.BeginInvoke((Action)(() =>
                    {
                        if (btn.IsDisposed) return;
                        btn.Text = yazi; btn.Enabled = true;
                        if (hata != null) MessageBox.Show(f, Dil.T("Güncelleme denetlenemedi:\n", "Could not check for updates:\n", "Die Update-Prüfung ist fehlgeschlagen:\n") + hata, baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        else if (!yeni) MessageBox.Show(f, Dil.T("Güncel sürümdesiniz: v", "You have the latest version: v", "Sie haben die neueste Version: v") + Assembly.GetExecutingAssembly().GetName().Version.ToString(2), baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        else Tikla(f, baglanti, mesgul, baslik, mesgulYazi);
                    }));
                }
                catch { }
            }) { IsBackground = true }.Start();
        }

        static void SayfayiAc()
        {
            try { Process.Start(new ProcessStartInfo(sayfaAdres ?? "https://github.com/" + Repo + "/releases/latest") { UseShellExecute = true }); } catch { }
        }

        static bool Yazilabilir(string klasor)
        {
            try
            {
                string t = Path.Combine(klasor, ".technoscope-yazma-testi");
                File.WriteAllText(t, "x");
                File.Delete(t);
                return true;
            }
            catch { return false; }
        }

        static void Tikla(Form f, LinkLabel lnk, Func<bool> mesgul, string baslik, string mesgulYazi)
        {
            if (indiriliyor) return;
            if (mesgul != null && mesgul()) { MessageBox.Show(f, mesgulYazi, baslik, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            string exe = Application.ExecutablePath, klasor = Path.GetDirectoryName(exe);
            if (zipAdres == null || !Yazilabilir(klasor))
            {
                MessageBox.Show(f, Dil.T("Program bu klasöre yeni sürümü yazamıyor. Sürüm sayfası tarayıcıda açılacak; yeni zip dosyasını oradan indirin.",
                                         "The program cannot write the new version to this folder. The release page will open in your browser; download the new zip there.",
                                         "Das Programm kann die neue Version nicht in diesen Ordner schreiben. Die Release-Seite wird im Browser geöffnet; dort die neue Zip-Datei herunterladen."),
                    baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);
                SayfayiAc();
                return;
            }
            if (MessageBox.Show(f, string.Format(Dil.T("{0} v{1} indirilip bu klasöre konsun mu?\n\nProgram kapanır, yeni sürüm açılır ve eski exe silinir. Ayarlarınız korunur.",
                                                       "Download {0} v{1} into this folder?\n\nThe program closes, the new version opens and the old exe is deleted. Your settings are kept.",
                                                       "{0} v{1} herunterladen und in diesen Ordner legen?\n\nDas Programm schließt sich, die neue Version startet und die alte exe wird gelöscht. Ihre Einstellungen bleiben erhalten."), baslik, yeniSurum),
                    baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            indiriliyor = true;
            string eskiYazi = lnk.Text;
            lnk.Text = Dil.T("Yeni sürüm indiriliyor…", "Downloading new version…", "Neue Version wird geladen…");
            lnk.Enabled = false;
            new Thread(() =>
            {
                string yeniExe = null, hata = null;
                try
                {
                    var ms = new MemoryStream();
                    using (var y = Istek(zipAdres, 30000).GetResponse())
                    using (var s = y.GetResponseStream()) s.CopyTo(ms);
                    ms.Position = 0;
                    using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
                    {
                        var g = zip.Entries.FirstOrDefault(e => e.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase));
                        if (g == null) throw new Exception(Dil.T("Zip dosyasında program bulunamadı.", "No program found in the zip file.", "Kein Programm in der Zip-Datei gefunden."));
                        string hedef = Path.Combine(klasor, g.Name);
                        if (string.Equals(hedef, exe, StringComparison.OrdinalIgnoreCase))
                            hedef = Path.Combine(klasor, Path.GetFileNameWithoutExtension(g.Name) + "_yeni.exe");
                        string gecici = hedef + ".indiriliyor";
                        using (var es = g.Open())
                        using (var fs = File.Create(gecici)) es.CopyTo(fs);
                        if (File.Exists(hedef)) File.Delete(hedef);
                        File.Move(gecici, hedef);
                        yeniExe = hedef;
                    }
                }
                catch (Exception ex) { hata = ex.Message; }
                try { f.BeginInvoke((Action)(() => Bitti(f, lnk, eskiYazi, yeniExe, hata, exe, mesgul, baslik, mesgulYazi))); } catch { }
            }) { IsBackground = true }.Start();
        }

        static void Bitti(Form f, LinkLabel lnk, string eskiYazi, string yeniExe, string hata, string exe, Func<bool> mesgul, string baslik, string mesgulYazi)
        {
            indiriliyor = false;
            if (!lnk.IsDisposed) { lnk.Text = eskiYazi; lnk.Enabled = true; }
            if (yeniExe == null)
            {
                if (MessageBox.Show(f, Dil.T("Yeni sürüm indirilemedi:\n", "The new version could not be downloaded:\n", "Die neue Version konnte nicht geladen werden:\n") + hata +
                        Dil.T("\n\nSürüm sayfası tarayıcıda açılsın mı?", "\n\nOpen the release page in the browser?", "\n\nRelease-Seite im Browser öffnen?"),
                        baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes) SayfayiAc();
                return;
            }
            if (mesgul != null && mesgul())
            {
                MessageBox.Show(f, mesgulYazi + "\n\n" + Dil.T("Yeni sürüm indirildi: ", "The new version was downloaded: ", "Die neue Version wurde geladen: ") + yeniExe,
                    baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try { Process.Start(new ProcessStartInfo(yeniExe, "--eskisini-sil \"" + exe + "\"") { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(yeniExe) }); }
            catch (Exception ex)
            {
                MessageBox.Show(f, Dil.T("Yeni sürüm açılamadı:\n", "The new version could not be started:\n", "Die neue Version konnte nicht gestartet werden:\n") + ex.Message + "\n\n" + yeniExe,
                    baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Application.Exit();
        }
    }

    // ================= Tek kopya =================
    // Program ikinci kez açılmaz: ikinci açılış, açık olana "öne gel" işareti verip kapanır
    static class TekKopya
    {
        const string Kilit = "TechnoscopeNtpServer.TekKopya", Isaret = "TechnoscopeNtpServer.Goster";
        static Mutex kilit;
        static EventWaitHandle isaret;
        [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int surec);

        // Kilidi alır. Güncellemede eski sürüm kapanana kadar beklenir.
        internal static bool Al(string ad, int bekleMs, out Mutex m)
        {
            m = new Mutex(false, ad);
            try { if (m.WaitOne(bekleMs)) return true; }
            catch (AbandonedMutexException) { return true; }   // önceki kopya kapanmış
            m.Close(); m = null; return false;
        }

        public static bool Basla(bool guncelleme)
        {
            try { if (!Al(Kilit, guncelleme ? 30000 : 0, out kilit)) return false; }
            catch { return true; }
            try
            {
                // Program yönetici olarak çalıştığı için işaret bu kullanıcıya açıkça izinli oluşturulur
                var izin = new EventWaitHandleSecurity();
                izin.AddAccessRule(new EventWaitHandleAccessRule(WindowsIdentity.GetCurrent().User, EventWaitHandleRights.FullControl, AccessControlType.Allow));
                bool yeni;
                isaret = new EventWaitHandle(false, EventResetMode.AutoReset, Isaret, out yeni, izin);
            }
            catch { }
            return true;
        }

        public static bool OncekiniGoster()
        {
            try
            {
                using (var h = EventWaitHandle.OpenExisting(Isaret, EventWaitHandleRights.Modify | EventWaitHandleRights.Synchronize))
                {
                    AllowSetForegroundWindow(-1);   // açık olan pencere öne gelebilsin
                    h.Set();
                }
                return true;
            }
            catch { return false; }
        }

        public static bool Istendi { get { return isaret != null && isaret.WaitOne(0); } }
    }

    static class Program
    {
        public static bool Yeniden;
        public static bool Acilista;   // programı Windows açtı
        public static Point? SonKonum;
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--selftest") return KendiniSina(args.Length > 1 ? args[1] : "selftest.txt");
            if (args.Length > 0 && args[0] == "--ekran") return EkranGoruntusu(args);
            if (args.Length == 0 && TekKopya.OncekiniGoster()) return 0;   // program açıksa onun penceresi öne gelir
            Dil.Yukle(AnaForm.AyarDosyasi);
            if (!IsAdmin())
            {
                try { Process.Start(new ProcessStartInfo(Application.ExecutablePath, string.Join(" ", args.Select(x => "\"" + x + "\""))) { UseShellExecute = true, Verb = "runas" }); }
                catch
                {
                    MessageBox.Show(Dil.T("Bu program güvenlik duvarı izni ve Windows Saat hizmeti için yönetici izni ister.\n\nLütfen açılan pencerede \"Evet\"e tıklayın.",
                                          "This program needs administrator rights for the firewall rule and the Windows Time service.\n\nPlease click \"Yes\" in the window that opens.",
                                          "Dieses Programm benötigt Administratorrechte für die Firewall-Regel und den Windows-Zeitdienst.\n\nBitte klicken Sie im folgenden Fenster auf \"Ja\"."),
                        AnaForm.Baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                return 0;
            }
            try { if (Environment.OSVersion.Version.Major >= 6) SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Tema.Yukle(AnaForm.AyarDosyasi);
            Acilista = args.Contains(WindowsBaslat.Arg);
            Guncelleme.EskiyiSil();
            if (!TekKopya.Basla(args.Contains("--eskisini-sil"))) { if (!Acilista) TekKopya.OncekiniGoster(); return 0; }
            do { Yeniden = false; Application.Run(new AnaForm()); } while (Yeniden);
            return 0;
        }

        internal static bool IsAdmin()
        {
            try { return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator); }
            catch { return false; }
        }

        // Derleme sırasında çalışan otomatik test: sunucuyu 127.0.0.1'de başlatıp kendine soru sorar
        static int KendiniSina(string dosya)
        {
            var sb = new StringBuilder(); bool ok = true;
            Action<bool, string> kontrol = (sart, ad) => { sb.AppendLine((sart ? "OK   " : "HATA ") + ad); if (!sart) ok = false; };
            try
            {
                var t = new DateTime(2026, 11, 28, 1, 2, 3, 456, DateTimeKind.Utc).AddTicks(7890);
                kontrol(Math.Abs((Saat.Tarih(Saat.Ntp(t)) - t).Ticks) <= 1, "NTP zaman dönüşümü");
                var t2 = new DateTime(2040, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                kontrol(Math.Abs((Saat.Tarih(Saat.Ntp(t2)) - t2).Ticks) <= 1, "2036 sonrası dönüşüm");
                kontrol(Math.Abs(Saat.Sabit(Saat.Sabit(0.0123)) - 0.0123) < 0.0001, "16.16 sabit nokta");
                foreach (var kod in Dil.Kodlar)
                {
                    var kmd = Kilavuz.Md(kod);
                    var html = kmd == null ? "" : Kilavuz.Html(kmd);
                    var eksik = new[] { "hizli", "kaynak", "liste", "sorunlar" }.Where(x => !html.Contains("id=\"" + x + "\"")).ToList();
                    kontrol(kmd != null && eksik.Count == 0, "Kılavuz gömülü (" + kod + ")" + (eksik.Count > 0 ? " eksik: " + string.Join(",", eksik) : ""));
                }

                // Kısayol: oluştur, sonra eski sürümden yeniye çevir
                string kd = Path.Combine(Path.GetTempPath(), "ntp-kisayol-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(kd);
                try
                {
                    string eskiExe = Path.Combine(kd, "Technoscope_NTP_Server_v0.1.exe"), yeniExe = Path.Combine(kd, "Technoscope_NTP_Server_v0.2.exe");
                    File.WriteAllText(eskiExe, ""); File.WriteAllText(yeniExe, "");
                    string lnk = Guncelleme.KisayolOlustur(kd, eskiExe);
                    kontrol(File.Exists(lnk) && Path.GetFileName(Guncelleme.KisayolHedefi(lnk)) == Path.GetFileName(eskiExe), "Kısayol oluşturma");
                    Guncelleme.KisayollariDuzelt(eskiExe, yeniExe, kd);
                    kontrol(Path.GetFileName(Guncelleme.KisayolHedefi(lnk)) == Path.GetFileName(yeniExe), "Kısayol güncellemeden sonra yeni sürümü gösteriyor");
                }
                finally { try { Directory.Delete(kd, true); } catch { } }

                string kk = Path.Combine(Path.GetTempPath(), "ntp-ad-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(kk);
                try
                {
                    string eskiL = Path.Combine(kk, "Technoscope NTP Server.lnk"), yeniL = Path.Combine(kk, "NTP Server.lnk");
                    File.WriteAllText(eskiL, ""); Guncelleme.KisayolAdlandir(kk);
                    kontrol(!File.Exists(eskiL) && File.Exists(yeniL), "Kısayol: eski ad \"NTP Server\" olur");
                    File.WriteAllText(eskiL, ""); Guncelleme.KisayolAdlandir(kk);
                    kontrol(!File.Exists(eskiL) && File.Exists(yeniL), "Kısayol: ikinci kısayol kalmaz");
                }
                finally { try { Directory.Delete(kk, true); } catch { } }
                kontrol(AnaForm.TepsiyeGider(CloseReason.UserClosing, true, false, false) && !AnaForm.TepsiyeGider(CloseReason.UserClosing, false, false, false)
                    && !AnaForm.TepsiyeGider(CloseReason.WindowsShutDown, true, false, false) && !AnaForm.TepsiyeGider(CloseReason.ApplicationExitCall, true, false, false)
                    && !AnaForm.TepsiyeGider(CloseReason.UserClosing, true, true, false) && !AnaForm.TepsiyeGider(CloseReason.UserClosing, true, false, true), "Çarpı yalnız seçiliyse saatin yanına küçültür");
                // Tek kopya: kilit doluyken ikinci kopya alamaz, bırakılınca alır (güncelleme)
                string kilitAdi = "ntp-test-" + Guid.NewGuid().ToString("N");
                Mutex m1, m2 = null; bool ilk = TekKopya.Al(kilitAdi, 0, out m1), ikinci = true, sonra = false;
                var t1 = new Thread(() => { Mutex x; ikinci = TekKopya.Al(kilitAdi, 0, out x); }); t1.Start(); t1.Join();
                var t3 = new Thread(() => { sonra = TekKopya.Al(kilitAdi, 5000, out m2); if (sonra) m2.ReleaseMutex(); }); t3.Start();
                Thread.Sleep(200); m1.ReleaseMutex(); t3.Join();
                kontrol(ilk && !ikinci && sonra, "Tek kopya: ikinci açılış engellenir, eski kapanınca yenisi açılır");
                if (Program.IsAdmin())
                {
                    var eskiGorev = WindowsBaslat.Gorev; WindowsBaslat.Gorev = "Technoscope NTP Server (test)";
                    try
                    {
                        WindowsBaslat.Ayarla(true); string yol = WindowsBaslat.Kayitli(); WindowsBaslat.Ayarla(false);
                        kontrol(string.Equals(yol, Application.ExecutablePath, StringComparison.OrdinalIgnoreCase) && WindowsBaslat.Kayitli() == null, "Windows ile başlat: görev açılıp kapanır");
                    }
                    finally { WindowsBaslat.Gorev = eskiGorev; }
                }

                var srv = new NtpSunucu { Adres = IPAddress.Loopback, Port = 12399, YerelStratum = 10 };
                srv.Baslat();
                Thread.Sleep(200);
                SntpSonuc s = null;
                for (int i = 0; i < 5; i++)  // ilk ölçümler ısınma; en kısa gecikmeli olanı al
                {
                    var o = Sntp.Sor("127.0.0.1", 12399, 2000);
                    if (s == null || (o.Hata == null && (s.Hata != null || o.GecikmeMs < s.GecikmeMs))) s = o;
                    Thread.Sleep(50);
                }
                kontrol(s.Hata == null, "Sunucu cevap veriyor" + (s.Hata != null ? " (" + s.Hata + ")" : ""));
                if (s.Hata == null)
                {
                    kontrol(s.Stratum == 10, "Stratum 10 (" + s.Stratum + ")");
                    kontrol(Math.Abs(s.OfsetMs) < 50, "Fark < 50 ms (" + s.OfsetMs.ToString("0.000") + " ms)");
                    kontrol(s.GecikmeMs < 100, "Gecikme < 100 ms (" + s.GecikmeMs.ToString("0.000") + " ms)");
                }
                var q = new byte[48]; q[0] = (4 << 3) | 4; // sunucu modunda gelen paket: cevap verilmemeli
                kontrol(srv.Isle(q, Saat.Simdi()) == null, "Mod 4 isteğe cevap yok");
                q[0] = (3 << 3) | 3;
                var r = srv.Isle(q, Saat.Simdi());
                kontrol(r != null && (r[0] & 7) == 4 && ((r[0] >> 3) & 7) == 3, "NTPv3 isteğe NTPv3 cevap");
                kontrol(srv.Istemciler().Count == 1, "İstemci listesi");
                srv.Durdur();

                var u = new NtpSunucu { Adres = IPAddress.Loopback, Port = 12398 };
                u.Senkron = false;
                q[0] = (4 << 3) | 3;
                r = u.Isle(q, Saat.Simdi());
                kontrol(r != null && (r[0] >> 6) == 3 && r[1] == 16, "Eşitli değilken LI=3, stratum 16");
            }
            catch (Exception ex) { kontrol(false, "İstisna: " + ex); }
            sb.AppendLine(ok ? "SONUC: BASARILI" : "SONUC: BASARISIZ");
            try { File.WriteAllText(dosya, sb.ToString(), Encoding.UTF8); } catch { }
            Console.Write(sb.ToString());
            return ok ? 0 : 1;
        }

        // Web sitesi için örnek verili ekran görüntüsü:  --ekran dosya.png tr|en|de acik|koyu
        static int EkranGoruntusu(string[] a)
        {
            try
            {
                Dil.K = Math.Max(0, Array.IndexOf(Dil.Kodlar, a.Length > 2 ? a[2] : "tr"));
                Tema.Koyu = a.Length > 3 && a[3] == "koyu";
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                AnaForm.Demo = true;
                using (var f = new AnaForm { StartPosition = FormStartPosition.Manual, Location = new Point(0, 0), ShowInTaskbar = false })
                {
                    f.Show();
                    for (int i = 0; i < 30; i++) { Application.DoEvents(); Thread.Sleep(20); }
                    f.CizimeHazirla();
                    // Pencerenin tamamını çiz, sonra sadece iç alanı kes (ekran çözünürlüğünden bağımsız)
                    using (var tum = new Bitmap(f.Width, f.Height))
                    {
                        f.DrawToBitmap(tum, new Rectangle(Point.Empty, f.Size));
                        var ic = f.PointToScreen(Point.Empty);
                        var kayma = new Point(ic.X - f.Left, ic.Y - f.Top);
                        using (var b = tum.Clone(new Rectangle(kayma, f.ClientSize), tum.PixelFormat))
                            b.Save(a[1], System.Drawing.Imaging.ImageFormat.Png);
                    }
                    f.Close();
                }
                return 0;
            }
            catch (Exception ex) { Console.WriteLine(ex); return 1; }
        }
    }

    // ================= Ana pencere =================
    class AnaForm : Form
    {
        static readonly Color Koyu = Tema.Baslik;
        static readonly Color AcikMavi = Color.FromArgb(150, 200, 255);
        static Color Zemin { get { return Tema.Zemin; } }
        static Color Metin { get { return Tema.Metin; } }
        static Color Kirmizi { get { return Tema.Kirmizi; } }
        static Color Yesil { get { return Tema.Yesil; } }
        static readonly Color Mavi = Tema.Mavi;

        public static bool Demo; // ekran görüntüsü için örnek veri
        protected override void OnLoad(EventArgs e) { Tema.Uygula(this); base.OnLoad(e); if (Demo) DemoDoldur(); }
        // Örnek ekran görüntüsünde pencere küçük ekranda da kesilmesin (WM_GETMINMAXINFO: ptMaxTrackSize)
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (Demo && m.Msg == 0x24) { Marshal.WriteInt32(m.LParam, 32, 4000); Marshal.WriteInt32(m.LParam, 36, 4000); }
        }
        internal static readonly string AyarDosyasi = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Technoscope", "NtpSunucu.txt");
        public static string Baslik { get { return "Technoscope NTP Server"; } }
        public const string KisaAd = "NTP Server";   // üst çubuk, görev çubuğu, saatin yanı, kısayol
        const string KuralAdi = "Technoscope NTP Server";
        const string EskiKuralAdi = "Technoscope NTP Server"; // v1.3 ve öncesi

        const string YouTubeAdres = "https://www.youtube.com/@Technoscope_Tv";
        const string InstagramAdres = "https://www.instagram.com/technoscope_tv/";
        const string FacebookAdres = "https://www.facebook.com/profile.php?id=61595733611951";
        const string GitHubAdres = "https://github.com/Technoscope-Tv/ntp-server";
        const string MailAdres = "info@technoscopetv.com";

        NtpSunucu Srv;
        bool w32timeDurduruldu;
        ComboBox cmbKart;
        CheckBox chkHepsi;
        RadioButton rbYerel, rbUst;
        TextBox txtLog;
        ComboBox cmbUst;
        Button btnDene;
        NumericUpDown nudStratum;
        Button btnBaslat, btnYenile, btnExcel;
        Label lblKart, lblDurum, lblAltDurum, lblSaat, lblSaatAlt, lblStratumNot, lblSayac;
        ListView lv;
        System.Windows.Forms.Timer saatZamanlayici, listeZamanlayici;
        volatile bool listeKirli;
        CheckBox chkTepsi, chkBaslat, chkSaat, chkSunucu; NotifyIcon tepsi; System.Windows.Forms.Timer gosterSaat; bool cikiliyor, yukleniyor;


        public AnaForm()
        {
            Text = KisaAd;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            if (Program.SonKonum.HasValue) { StartPosition = FormStartPosition.Manual; Location = Program.SonKonum.Value; }
            else StartPosition = FormStartPosition.CenterScreen;
            BackColor = Zemin;
            Font = new Font("Segoe UI", 9.5f);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            ClientSize = new Size(720, 926);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // ---- Başlık ----
            var header = new Panel { Location = new Point(0, 0), Size = new Size(720, 118), BackColor = Koyu, Tag = "baslik" };
            Controls.Add(header);
            var pic = new PictureBox { Location = new Point(16, 11), Size = new Size(96, 96), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Koyu };
            try
            {
                var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png");
                if (s != null) pic.Image = Image.FromStream(s);
            }
            catch { }
            header.Controls.Add(pic);
            var cmbDil = new ComboBox { Location = new Point(604, 12), Size = new Size(102, 24), DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f) };
            cmbDil.Items.AddRange(Dil.Adlar);
            cmbDil.SelectedIndex = Dil.K;
            cmbDil.SelectedIndexChanged += (o, e) =>
            {
                if (cmbDil.SelectedIndex == Dil.K) return;
                if (Srv != null)
                {
                    MessageBox.Show(this, Dil.T("Dili değiştirmek için önce sunucuyu durdurun.", "Stop the server before changing the language.", "Vor dem Sprachwechsel bitte den Server stoppen."), Baslik);
                    cmbDil.SelectedIndex = Dil.K;
                    return;
                }
                Dil.K = cmbDil.SelectedIndex;
                AyarlariKaydet();
                Program.Yeniden = true;
                Program.SonKonum = Location;
                BeginInvoke((Action)Close);
            };
            header.Controls.Add(cmbDil);
            header.Controls.Add(Tema.Dugmesi(new Point(568, 12), () =>
            {
                if (Srv != null)
                {
                    Tema.Koyu = !Tema.Koyu;
                    MessageBox.Show(this, Dil.T("Temayı değiştirmek için önce sunucuyu durdurun.", "Stop the server before changing the theme.", "Vor dem Designwechsel bitte den Server stoppen."), Baslik);
                    return;
                }
                AyarlariKaydet();
                Program.Yeniden = true;
                Program.SonKonum = Location;
                BeginInvoke((Action)Close);
            }));
            var btnYardim = new Button
            {
                Text = "?", Location = new Point(532, 12), Size = new Size(30, 24), Tag = "sabit", FlatStyle = FlatStyle.Flat, BackColor = Tema.Baslik, ForeColor = Color.White,
                Cursor = Cursors.Hand, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), TabStop = false
            };
            btnYardim.FlatAppearance.BorderColor = Color.FromArgb(70, 90, 120);
            new ToolTip().SetToolTip(btnYardim, Dil.T("Kılavuz (F1)", "Manual (F1)", "Handbuch (F1)"));
            btnYardim.Click += (o, e) => KilavuzForm.Goster(null);
            header.Controls.Add(btnYardim);
            KeyPreview = true;
            KeyDown += (o, e) => { if (e.KeyCode == Keys.F1) { e.Handled = true; KilavuzForm.Goster(null); } };
            SosyalEkle(header, 610);
            var lnkDenetle = new LinkLabel { Text = Dil.T("Güncellemeleri denetle", "Check for updates", "Nach Updates suchen"), AutoSize = true, Location = new Point(610, 88), BackColor = Koyu, LinkColor = AcikMavi, ActiveLinkColor = Color.White, LinkBehavior = LinkBehavior.HoverUnderline, Font = new Font("Segoe UI", 9f) };
            header.Controls.Add(lnkDenetle);
            lnkDenetle.Left = 610 - lnkDenetle.PreferredWidth - 14;
            header.Controls.Add(new Label { Text = Dil.T("NTP Server", "NTP Server", "NTP-Server"), Location = new Point(126, 22), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 20f), BackColor = Koyu });
            header.Controls.Add(new Label { Text = Dil.T("Kamera, intercom ve yayın cihazları için saat sunucusu", "Time server for cameras, intercoms and broadcast devices", "Zeitserver für Kameras, Intercoms und Sendetechnik"), Location = new Point(129, 64), AutoSize = true, ForeColor = AcikMavi, Font = new Font("Segoe UI", 10.5f), BackColor = Koyu });
            var lblBy = new Label { Text = "by Kamil Özgen  ·  Technoscope  ·  v" + Assembly.GetExecutingAssembly().GetName().Version.ToString(2), Location = new Point(129, 86), AutoSize = true, ForeColor = Color.FromArgb(120, 140, 170), Font = new Font("Segoe UI", 9f), BackColor = Koyu };
            header.Controls.Add(lblBy);
            Guncelleme.Bagla(this, lblBy, lnkDenetle, () => Srv != null, Baslik, Dil.T("Güncellemeden önce NTP sunucusunu durdurun.", "Stop the NTP server before updating.", "Vor dem Aktualisieren bitte den NTP-Server stoppen."));

            // ---- Açıklama ----
            Controls.Add(new Label
            {
                Text = Dil.T("Bu bilgisayarı ağdaki cihazlar için bir saat (NTP) sunucusuna çevirir. İnternet olmayan ağlarda tüm cihazların saati aynı olsun diye yapıldı. Program açıkken çalışır, kapatınca durur.",
                             "Turns this computer into a time (NTP) server for the devices on the network. Made so that all devices share the same time on networks without internet. Works while the program is open and stops when you close it.",
                             "Macht diesen Computer zum Zeitserver (NTP) für die Geräte im Netz. Damit alle Geräte auch ohne Internet dieselbe Uhrzeit haben. Läuft, solange das Programm offen ist."),
                Location = new Point(16, 128), Size = new Size(688, 40), ForeColor = Color.FromArgb(60, 70, 85)
            });

            // ---- Ayarlar ve durum ----
            var p = new Panel { Location = new Point(12, 176), Size = new Size(696, 600), BorderStyle = BorderStyle.FixedSingle };
            Controls.Add(p);
            int y = 12;
            Func<string, Label> etiket = s => { var l = new Label { Text = s, Location = new Point(12, y + 3), AutoSize = true }; p.Controls.Add(l); return l; };
            etiket(Dil.T("Ağ kartı", "Network card", "Netzwerkkarte"));
            cmbKart = new ComboBox { Location = new Point(190, y), Size = new Size(372, 26), DropDownStyle = ComboBoxStyle.DropDownList };
            cmbKart.SelectedIndexChanged += (o, e) => KartBilgisi();
            p.Controls.Add(cmbKart);
            btnYenile = new Button { Text = Dil.T("Yenile", "Refresh", "Aktualisieren"), Location = new Point(570, y - 1), Size = new Size(108, 28), FlatStyle = FlatStyle.System };
            btnYenile.Click += (o, e) => KartlariYukle(SeciliId());
            p.Controls.Add(btnYenile);
            y += 32;
            lblKart = new Label { Location = new Point(12, y), Size = new Size(666, 22), Font = new Font(Font, FontStyle.Bold) };
            p.Controls.Add(lblKart);
            y += 26;
            chkHepsi = new CheckBox { Text = Dil.T("Tüm ağ kartlarında cevap ver", "Answer on all network cards", "Auf allen Netzwerkkarten antworten"), Location = new Point(190, y), AutoSize = true };
            chkHepsi.CheckedChanged += (o, e) => { cmbKart.Enabled = !chkHepsi.Checked && Srv == null; KartBilgisi(); };
            p.Controls.Add(chkHepsi);

            y += 34; etiket(Dil.T("Saat kaynağı", "Time source", "Zeitquelle"));
            rbYerel = new RadioButton { Text = Dil.T("Bu bilgisayarın saati", "This computer's clock", "Uhr dieses Computers"), Location = new Point(190, y + 1), AutoSize = true, Checked = true };
            p.Controls.Add(rbYerel);
            y += 28;
            rbUst = new RadioButton { Text = Dil.T("Başka bir NTP sunucusundan al:", "Take from another NTP server:", "Von anderem NTP-Server:"), Location = new Point(190, y + 1), AutoSize = true };
            p.Controls.Add(rbUst);
            y += 28;
            cmbUst = new ComboBox { Location = new Point(210, y), Size = new Size(400, 26), DropDownStyle = ComboBoxStyle.DropDown, DropDownWidth = 380, MaxDropDownItems = 16 };
            cmbUst.SelectionChangeCommitted += (o, e) =>
            {
                var h = cmbUst.SelectedItem as HazirSunucu;
                if (h != null) BeginInvoke((Action)(() => { cmbUst.Text = h.Adres; cmbUst.SelectionStart = cmbUst.Text.Length; }));
            };
            p.Controls.Add(cmbUst);
            // Kutuya tıklayınca/yazınca "Başka bir NTP sunucusundan al" kendiliğinden seçilsin
            cmbUst.Enter += (o, e) => { if (Srv == null && !rbUst.Checked) rbUst.Checked = true; };
            cmbUst.DropDown += (o, e) => { if (Srv == null && !rbUst.Checked) rbUst.Checked = true; };
            cmbUst.HandleCreated += (o, e) => IpucuYaz();
            btnDene = new Button { Text = Dil.T("Dene", "Test", "Testen"), Location = new Point(616, y - 1), Size = new Size(62, 28), FlatStyle = FlatStyle.System };
            btnDene.Click += (o, e) => UstuDene();
            p.Controls.Add(btnDene);
            rbYerel.CheckedChanged += (o, e) => KaynakDegisti();
            y += 34; etiket("Stratum");
            nudStratum = new NumericUpDown { Location = new Point(190, y), Size = new Size(60, 26), Minimum = 1, Maximum = 15, Value = 10 };
            p.Controls.Add(nudStratum);
            lblStratumNot = new Label { Location = new Point(260, y + 3), Size = new Size(418, 22), ForeColor = Color.FromArgb(60, 70, 85) };
            p.Controls.Add(lblStratumNot);

            y += 42;
            btnBaslat = new Button { Text = Dil.T("Başlat", "Start", "Starten"), Location = new Point(12, y), Size = new Size(170, 38), BackColor = Mavi, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI Semibold", 10.5f), Tag = "sabit" };
            btnBaslat.FlatAppearance.BorderSize = 0;
            btnBaslat.Click += (o, e) => BaslatDurdur();
            p.Controls.Add(btnBaslat);
            lblDurum = new Label { Location = new Point(194, y - 2), Size = new Size(484, 44) };
            p.Controls.Add(lblDurum);

            // ---- Saat göstergesi ----
            y += 50;
            var saatKutu = new Panel { Location = new Point(12, y), Size = new Size(666, 82), BackColor = Color.FromArgb(3, 6, 12), Tag = "sabit" };
            p.Controls.Add(saatKutu);
            lblSaat = new Label { Location = new Point(14, 6), Size = new Size(420, 50), ForeColor = Color.FromArgb(232, 246, 255), BackColor = saatKutu.BackColor, Font = new Font("Segoe UI Semibold", 26f), Tag = "sabit", Text = "--:--:--" };
            saatKutu.Controls.Add(lblSaat);
            lblSaatAlt = new Label { Location = new Point(17, 56), Size = new Size(640, 20), ForeColor = Color.FromArgb(124, 143, 174), BackColor = saatKutu.BackColor, Font = new Font("Segoe UI", 9f), Tag = "sabit" };
            saatKutu.Controls.Add(lblSaatAlt);
            lblSayac = new Label { Location = new Point(440, 12), Size = new Size(212, 40), ForeColor = Color.FromArgb(127, 208, 255), BackColor = saatKutu.BackColor, Font = new Font("Segoe UI", 9f), Tag = "sabit", TextAlign = ContentAlignment.TopRight };
            saatKutu.Controls.Add(lblSayac);

            // ---- Cihaz listesi ----
            y += 94;
            p.Controls.Add(new Label { Text = Dil.T("Saat isteyen cihazlar", "Devices asking for the time", "Geräte, die die Zeit abfragen"), Location = new Point(12, y), AutoSize = true, Font = new Font(Font, FontStyle.Bold) });
            btnExcel = new Button { Text = Dil.T("Excel'e aktar", "Export to Excel", "Excel-Export"), Location = new Point(542, y - 6), Size = new Size(136, 27), FlatStyle = FlatStyle.System };
            btnExcel.Click += (o, e) => ExceleAktar();
            p.Controls.Add(btnExcel);
            y += 22;
            lv = new ListView { View = View.Details, FullRowSelect = true, Location = new Point(12, y), Size = new Size(666, 138) };
            lv.Columns.Add(Dil.T("IP adresi", "IP address", "IP-Adresse"), 105);
            lv.Columns.Add(Dil.T("Cihaz adı", "Device name", "Gerätename"), 140);
            lv.Columns.Add(Dil.T("Üretici", "Manufacturer", "Hersteller"), 130);
            lv.Columns.Add(Dil.T("İstek", "Requests", "Anfragen"), 55);
            lv.Columns.Add(Dil.T("Son istek", "Last request", "Letzte Anfrage"), 80);
            lv.Columns.Add(Dil.T("Saat farkı", "Clock offset", "Zeitabweichung"), 130);
            new ToolTip().SetToolTip(lv, Dil.T("Saat farkı: cihazın son istekte gönderdiği kendi saati ile bu sunucunun saati arasındaki fark. İlk istekte büyük olabilir, cihaz eşitlendikçe küçülür.",
                                               "Clock offset: difference between the device's own clock in its last request and this server. Can be large at first and shrinks as the device synchronises.",
                                               "Zeitabweichung: Unterschied zwischen der eigenen Uhr des Geräts in der letzten Anfrage und diesem Server. Anfangs evtl. groß, wird mit der Synchronisierung kleiner."));
            p.Controls.Add(lv);
            y += 144;
            txtLog = new TextBox { Location = new Point(12, y), Size = new Size(666, 58), Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = new Font("Consolas", 8.5f) };
            p.Controls.Add(txtLog);

            // ---- Alt satır ----
            lblAltDurum = new Label { Location = new Point(228, 792), Size = new Size(370, 22), ForeColor = Metin };
            Controls.Add(lblAltDurum);
            var btnKisayol = new Button { Text = Dil.T("Masaüstüne kısayol oluştur", "Create desktop shortcut", "Desktop-Verknüpfung erstellen"), Location = new Point(12, 786), Size = new Size(206, 32), FlatStyle = FlatStyle.System };
            btnKisayol.Click += (o, e) => KisayolKoy();
            Controls.Add(btnKisayol);
            var btnKapat = new Button { Text = Dil.T("Kapat", "Close", "Schließen"), Location = new Point(604, 786), Size = new Size(104, 32), FlatStyle = FlatStyle.System };
            btnKapat.Click += (o, e) => { cikiliyor = true; Close(); };
            Controls.Add(btnKapat);
            new ToolTip().SetToolTip(btnKisayol, Dil.T("Masaüstüne \"NTP Server\" adlı kısayol koy. Güncellemeden sonra kısayol kendiliğinden yeni sürümü açar.",
                "Put a shortcut named \"NTP Server\" on the desktop. After an update it opens the new version by itself.",
                "Legt die Verknüpfung \"NTP Server\" auf den Desktop. Nach einem Update öffnet sie von selbst die neue Version."));

            chkTepsi = new CheckBox { Text = Dil.T("Çarpıya basınca kapanmasın, saatin yanında çalışsın", "Close button keeps it running next to the clock", "Schließen: neben der Uhr weiterlaufen"), Location = new Point(14, 828), AutoSize = true };
            chkBaslat = new CheckBox { Text = Dil.T("Windows ile başlat", "Start with Windows", "Mit Windows starten"), Location = new Point(14, 852), AutoSize = true, Checked = !Demo && WindowsBaslat.Kayitli() != null };
            chkSaat = new CheckBox { Text = Dil.T("Windows açılışında saatin yanında başlasın", "At Windows start, stay next to the clock", "Beim Windows-Start neben der Uhr starten"), Location = new Point(14, 876), AutoSize = true };
            chkSunucu = new CheckBox { Text = Dil.T("Windows açılışında NTP sunucusu da başlasın", "At Windows start, also start the NTP server", "Beim Windows-Start auch den NTP-Server starten"), Location = new Point(14, 900), AutoSize = true };
            Controls.AddRange(new Control[] { chkTepsi, chkBaslat, chkSaat, chkSunucu });

            gosterSaat = new System.Windows.Forms.Timer { Interval = 300 };
            gosterSaat.Tick += (o, e) => { if (TekKopya.Istendi) AnaGoster(); };
            if (!Demo) gosterSaat.Start();
            FormClosed += (o, e) => gosterSaat.Dispose();
            saatZamanlayici = new System.Windows.Forms.Timer { Interval = 100 };
            saatZamanlayici.Tick += (o, e) => SaatGoster();
            saatZamanlayici.Start();
            listeZamanlayici = new System.Windows.Forms.Timer { Interval = 1000 };
            listeZamanlayici.Tick += (o, e) => { if (listeKirli) { listeKirli = false; ListeYenile(); } };
            listeZamanlayici.Start();

            yukleniyor = true;
            AyarlariYukle();
            yukleniyor = false;
            KaynakDegisti();
            foreach (var c in new[] { chkTepsi, chkSaat, chkSunucu }) c.CheckedChanged += (o, e) => { if (!yukleniyor) AyarlariKaydet(); };
            chkBaslat.CheckedChanged += (o, e) => BaslatAyarla();
            FormClosing += Kapaniyor;
            FormClosed += (o, e) => TepsiKaldir();
            if (Program.Acilista && !Demo)
            {
                Program.Acilista = false;
                bool gizli = chkSaat.Checked, sunucu = chkSunucu.Checked;
                if (gizli) Opacity = 0;   // pencere görünüp kaybolmasın
                Shown += (o, e) => BeginInvoke((Action)(() =>
                {
                    if (gizli) { TepsiyeKucult(); Opacity = 1; }
                    if (sunucu) SunucuyuAcilistaBaslat();
                }));
            }
            // Küçük ekranlarda pencere ekrana sığsın: yükseklik kısalır, kaydırma çubuğu çıkar
            if (!Demo)
            {
                int bos = Screen.FromPoint(Cursor.Position).WorkingArea.Height - (Height - ClientSize.Height) - 8;
                if (bos < 926) { AutoScroll = true; AutoScrollMinSize = new Size(720, 926); ClientSize = new Size(720 + SystemInformation.VerticalScrollBarWidth, Math.Max(400, bos)); }
            }
        }

        // ---- Kart ----
        class KartOge
        {
            public NetworkInterface Nic;
            public override string ToString()
            {
                string durum = Nic.OperationalStatus == OperationalStatus.Up ? Dil.T("bağlı", "connected", "verbunden") : Dil.T("bağlı değil", "not connected", "nicht verbunden");
                string tur = Nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? "Wi-Fi" : Dil.T("Kablolu", "Wired", "Kabel");
                return Nic.Name + "   (" + tur + ", " + durum + ")";
            }
        }

        string SeciliId() { var k = cmbKart.SelectedItem as KartOge; return k != null ? k.Nic.Id : ""; }

        void KartlariYukle(string secId)
        {
            cmbKart.Items.Clear();
            var kartlar = NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.NetworkInterfaceType != NetworkInterfaceType.Loopback && n.NetworkInterfaceType != NetworkInterfaceType.Tunnel && n.Supports(NetworkInterfaceComponent.IPv4))
                .OrderBy(n => n.OperationalStatus == OperationalStatus.Up ? 0 : 1).ThenBy(n => n.Name).ToList();
            int sec = -1;
            for (int i = 0; i < kartlar.Count; i++)
            {
                cmbKart.Items.Add(new KartOge { Nic = kartlar[i] });
                if (kartlar[i].Id == secId) sec = i;
            }
            if (sec < 0 && kartlar.Count > 0) sec = 0;
            if (sec >= 0) cmbKart.SelectedIndex = sec;
            KartBilgisi();
        }

        NetworkInterface Taze()
        {
            string id = SeciliId();
            return NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(n => n.Id == id);
        }

        IPAddress KartAdresi(NetworkInterface n)
        {
            try
            {
                var a = n.GetIPProperties().UnicastAddresses.FirstOrDefault(u => u.Address.AddressFamily == AddressFamily.InterNetwork);
                return a == null ? null : a.Address;
            }
            catch { return null; }
        }

        void KartBilgisi()
        {
            if (Demo) return;
            if (chkHepsi.Checked)
            {
                var adresler = NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                    .Select(KartAdresi).Where(a => a != null).Select(a => a.ToString()).ToList();
                lblKart.Text = Dil.T("Cevap verilecek adresler: ", "Will answer on: ", "Antwortet auf: ") + (adresler.Count > 0 ? string.Join(", ", adresler) : "—");
                return;
            }
            var k = Taze();
            if (k == null) { lblKart.Text = Dil.T("Ağ kartı seçin.", "Choose a network card.", "Netzwerkkarte wählen."); return; }
            var ip = KartAdresi(k);
            string durum = k.OperationalStatus == OperationalStatus.Up ? "" : Dil.T("  ·  kablo takılı değil", "  ·  cable not connected", "  ·  Kabel nicht eingesteckt");
            lblKart.Text = ip != null
                ? Dil.T("Cihazlarda NTP sunucusu olarak bu adresi yazın:  ", "Enter this address as NTP server on the devices:  ", "Diese Adresse als NTP-Server in den Geräten eintragen:  ") + ip + durum
                : Dil.T("Şu an: adres yok", "Now: no address", "Jetzt: keine Adresse") + durum;
        }

        void KaynakDegisti()
        {
            bool yerel = rbYerel.Checked;
            cmbUst.Enabled = Srv == null;
            btnDene.Enabled = !yerel && Srv == null;
            nudStratum.Enabled = yerel && Srv == null;
            lblStratumNot.Text = yerel
                ? Dil.T("Bu bilgisayarın saati kaynak; 10 önerilir.", "This computer's clock is the source; 10 is recommended.", "Uhr dieses Computers ist die Quelle; 10 empfohlen.")
                : Dil.T("Üst sunucunun stratum değerine 1 eklenir (otomatik).", "Upstream stratum + 1 (automatic).", "Stratum des Servers + 1 (automatisch).");
        }

        // ---- Üst sunucu listesi ----
        class HazirSunucu
        {
            public string Adres, Aciklama;
            public override string ToString() { return Aciklama == null ? Adres : Adres + "   ·   " + Aciklama; }
        }

        static HazirSunucu[] Hazirlar()
        {
            return new[]
            {
                new HazirSunucu { Adres = "pool.ntp.org", Aciklama = Dil.T("NTP Pool, dünya geneli", "NTP Pool, worldwide", "NTP Pool, weltweit") },
                new HazirSunucu { Adres = "europe.pool.ntp.org", Aciklama = Dil.T("NTP Pool, Avrupa", "NTP Pool, Europe", "NTP Pool, Europa") },
                new HazirSunucu { Adres = "de.pool.ntp.org", Aciklama = Dil.T("NTP Pool, Almanya", "NTP Pool, Germany", "NTP Pool, Deutschland") },
                new HazirSunucu { Adres = "tr.pool.ntp.org", Aciklama = Dil.T("NTP Pool, Türkiye", "NTP Pool, Türkiye", "NTP Pool, Türkei") },
                new HazirSunucu { Adres = "ptbtime1.ptb.de", Aciklama = Dil.T("PTB, Almanya resmi saati", "PTB, German official time", "PTB, gesetzliche Zeit") },
                new HazirSunucu { Adres = "time.ume.tubitak.gov.tr", Aciklama = Dil.T("TÜBİTAK UME, Türkiye resmi saati", "TÜBİTAK UME, Turkish official time", "TÜBİTAK UME, türkische Normalzeit") },
                new HazirSunucu { Adres = "time.nist.gov", Aciklama = Dil.T("NIST, ABD", "NIST, USA", "NIST, USA") },
                new HazirSunucu { Adres = "time.cloudflare.com", Aciklama = "Cloudflare" },
                new HazirSunucu { Adres = "time.windows.com", Aciklama = "Microsoft" },
                new HazirSunucu { Adres = "time.apple.com", Aciklama = "Apple" },
                new HazirSunucu { Adres = "time.google.com", Aciklama = Dil.T("Google (artık saniyeyi yayar, başkalarıyla karıştırmayın)", "Google (smears leap seconds, don't mix with others)", "Google (verschmiert Schaltsekunden, nicht mischen)") },
            };
        }

        readonly List<string> sonKullanilan = new List<string>();

        void UstListesi(string sonlar)
        {
            sonKullanilan.Clear();
            sonKullanilan.AddRange(sonlar.Split(',').Select(x => x.Trim()).Where(x => x != "").Take(5));
            cmbUst.Items.Clear();
            var hazir = Hazirlar();
            foreach (var a in sonKullanilan)
                if (!hazir.Any(h => h.Adres.Equals(a, StringComparison.OrdinalIgnoreCase)))
                    cmbUst.Items.Add(new HazirSunucu { Adres = a, Aciklama = Dil.T("son kullanılan", "recently used", "zuletzt verwendet") });
            cmbUst.Items.AddRange(hazir);
        }

        void SonaEkle(string adres)
        {
            sonKullanilan.RemoveAll(x => x.Equals(adres, StringComparison.OrdinalIgnoreCase));
            sonKullanilan.Insert(0, adres);
            while (sonKullanilan.Count > 5) sonKullanilan.RemoveAt(5);
            string t = cmbUst.Text;
            UstListesi(string.Join(",", sonKullanilan));
            cmbUst.Text = t;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);

        // Boş kutuda soluk ipucu yazısı (CB_SETCUEBANNER)
        void IpucuYaz()
        {
            try { SendMessage(cmbUst.Handle, 0x1703, IntPtr.Zero, Dil.T("IP ya da adres yazın, ör. 192.168.1.10", "Type an IP or address, e.g. 192.168.1.10", "IP oder Adresse eingeben, z. B. 192.168.1.10")); } catch { }
        }

        string UstAdres()
        {
            string t = cmbUst.Text.Trim();
            int i = t.IndexOf(' ');                // listeden açıklamasıyla geldiyse sadece adres
            return i > 0 ? t.Substring(0, i) : t;
        }

        async void UstuDene()
        {
            string a = UstAdres();
            if (a == "") return;
            btnDene.Enabled = false;
            Durum(a + Dil.T(" deneniyor…", ": testing…", ": wird getestet…"), Metin);
            string host = a; int port = 123;
            int ik = host.LastIndexOf(':');
            if (ik > 0 && host.IndexOf(':') == ik) { int pp; if (int.TryParse(host.Substring(ik + 1), out pp)) { port = pp; host = host.Substring(0, ik); } }
            var s = await Task.Run(() => Sntp.Sor(host, port, 2000));
            btnDene.Enabled = Srv == null && rbUst.Checked;
            if (s.Hata != null)
            {
                Durum(a + ": " + s.Hata + Dil.T(". İnternet bağlantısını ya da güvenlik duvarını (UDP 123 çıkış) kontrol edin.", ". Check the internet connection or the firewall (outgoing UDP 123).", ". Internetverbindung oder Firewall (ausgehend UDP 123) prüfen."), Kirmizi);
                return;
            }
            Durum("✓ " + a + " (" + s.Adres + ")  ·  stratum " + s.Stratum + "  ·  " + Dil.T("gecikme ", "delay ", "Verzögerung ") + s.GecikmeMs.ToString("0.0", Dil.Kultur) + " ms\n" +
                  Dil.T("Bu bilgisayarın saat farkı: ", "This computer's clock offset: ", "Abweichung der Uhr dieses Computers: ") + NtpSunucu.FarkYazi(-s.OfsetMs), Yesil);
            LogYaz(Dil.T("Deneme: ", "Test: ", "Test: ") + a + " ✓  stratum " + s.Stratum + ", " + Dil.T("fark ", "offset ", "Abweichung ") + NtpSunucu.FarkYazi(-s.OfsetMs));
        }

        // ---- Saat göstergesi ----
        void SaatGoster()
        {
            var u = Saat.Simdi();
            var yerel = u.ToLocalTime();
            lblSaat.Text = yerel.ToString("HH:mm:ss") + "." + (yerel.Millisecond / 100);
            string alt = yerel.ToString("dddd, d MMMM yyyy", Dil.Kultur) + "   ·   UTC " + u.ToString("HH:mm:ss");
            if (Srv != null && Srv.UstKaynak) alt += "   ·   " + Dil.T("düzeltme ", "correction ", "Korrektur ") + NtpSunucu.FarkYazi(Saat.OfsetMs);
            lblSaatAlt.Text = alt;
            if (Srv != null) lblSayac.Text = Srv.Cevap.ToString("N0", Dil.Kultur) + Dil.T(" cevap", " replies", " Antworten") + "\n" + Srv.Istemciler().Count + Dil.T(" cihaz", " devices", " Geräte");
            else if (!Demo) lblSayac.Text = "";
        }

        // ---- Başlat / durdur ----
        void Durum(string s, Color c) { lblDurum.Text = s; lblDurum.ForeColor = c; }
        void LogYaz(string s) { txtLog.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + s + "\r\n"); }

        void Kilitle(bool calisiyor)
        {
            foreach (Control c in new Control[] { btnYenile, chkHepsi, rbYerel, rbUst }) c.Enabled = !calisiyor;
            cmbKart.Enabled = !calisiyor && !chkHepsi.Checked;
            KaynakDegisti();
            btnBaslat.Text = calisiyor ? Dil.T("■ Durdur", "■ Stop", "■ Stopp") : Dil.T("Başlat", "Start", "Starten");
            btnBaslat.BackColor = calisiyor ? Kirmizi : Mavi;
            lblAltDurum.Text = calisiyor ? Dil.T("Sunucu çalışıyor. Kapatınca durur.", "Server running. It stops when you close the program.", "Server läuft. Stoppt beim Schließen.") : "";
        }

        void Durdur(string mesaj, Color renk)
        {
            if (Srv == null) return;
            Srv.Durdur();
            Srv = null;
            KuralAyarla(false);
            Kilitle(false);
            Durum(mesaj, renk);
            LogYaz(mesaj);
        }

        async void BaslatDurdur()
        {
            if (Srv != null) { Durdur(Dil.T("Sunucu durduruldu.", "Server stopped.", "Server gestoppt."), Metin); return; }

            IPAddress adres = IPAddress.Any;
            if (!chkHepsi.Checked)
            {
                var n = Taze();
                if (n == null) { Durum(Dil.T("Bir ağ kartı seçin.", "Choose a network card.", "Bitte Netzwerkkarte wählen."), Kirmizi); return; }
                if (n.OperationalStatus != OperationalStatus.Up) { Durum(Dil.T("Kart bağlı değil. Kablo takılı mı?", "The card is not connected. Is the cable plugged in?", "Karte nicht verbunden. Ist das Kabel eingesteckt?"), Kirmizi); return; }
                adres = KartAdresi(n);
                if (adres == null) { Durum(Dil.T("Kartın IP adresi yok. Önce karta adres verin (ör. IP Setup ile).", "The card has no IP address. Give it one first (e.g. with IP Setup).", "Die Karte hat keine IP-Adresse. Zuerst eine vergeben (z. B. mit IP Setup)."), Kirmizi); return; }
            }
            if (rbUst.Checked && UstAdres() == "") { Durum(Dil.T("Üst NTP sunucusunun adresini yazın.", "Enter the upstream NTP server.", "Übergeordneten NTP-Server eingeben."), Kirmizi); return; }

            btnBaslat.Enabled = false;
            try
            {
                await Task.Run(() => KuralAyarla(true));
                var srv = new NtpSunucu { Adres = adres, UstKaynak = rbUst.Checked, UstSunucu = UstAdres(), YerelStratum = (int)nudStratum.Value };
                srv.Log += t => { try { BeginInvoke((Action)(() => LogYaz(t))); } catch { } };
                srv.Degisti += () => listeKirli = true;
                srv.SaatDurumu += () => { try { BeginInvoke((Action)(() => { if (Srv == srv) CalisiyorDurumu(); })); } catch { } };

                bool basladi = false;
                for (int deneme = 0; deneme < 2 && !basladi; deneme++)
                {
                    try { srv.Baslat(); basladi = true; }
                    catch (SocketException)
                    {
                        if (deneme == 0 && W32TimeCalisiyor())
                        {
                            if (!Visible) AnaGoster();
                            if (MessageBox.Show(this, Dil.T("123 numaralı portu Windows Saat hizmeti (W32Time) kullanıyor.\n\nProgram çalıştığı sürece bu hizmet durdurulsun mu? Programı kapatınca yeniden başlatılır.",
                                                            "Port 123 is used by the Windows Time service (W32Time).\n\nStop this service while the program runs? It is restarted when you close the program.",
                                                            "Port 123 wird vom Windows-Zeitdienst (W32Time) verwendet.\n\nDiesen Dienst stoppen, solange das Programm läuft? Er wird beim Schließen wieder gestartet."),
                                Baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) break;
                            Durum(Dil.T("Windows Saat hizmeti durduruluyor…", "Stopping Windows Time service…", "Windows-Zeitdienst wird gestoppt…"), Metin);
                            bool oldu = await Task.Run(() => W32TimeDurdur());
                            if (oldu) { w32timeDurduruldu = true; LogYaz(Dil.T("Windows Saat hizmeti durduruldu.", "Windows Time service stopped.", "Windows-Zeitdienst gestoppt.")); }
                            continue;
                        }
                        break;
                    }
                }
                if (!basladi)
                {
                    KuralAyarla(false);
                    Durum(Dil.T("123 numaralı port kullanımda. Başka bir NTP programı ya da Windows Saat hizmeti açık olabilir.",
                                "Port 123 is in use. Another NTP program or the Windows Time service may be running.",
                                "Port 123 ist belegt. Ein anderes NTP-Programm oder der Windows-Zeitdienst läuft evtl."), Kirmizi);
                    return;
                }
                Srv = srv;
                if (srv.UstKaynak) SonaEkle(srv.UstSunucu);
                lv.Items.Clear();
                Kilitle(true);
                CalisiyorDurumu();

                // Kendi kendine test: sunucu gerçekten cevap veriyor mu?
                string hedef = adres.Equals(IPAddress.Any) ? "127.0.0.1" : adres.ToString();
                var s = await Task.Run(() => Sntp.Sor(hedef, 123, 2000));
                if (Srv != srv) return;
                if (s.Hata == null || s.Hata == Dil.T("sunucunun saati eşitli değil", "server is not synchronised", "Server ist nicht synchronisiert"))
                    LogYaz(Dil.T("Kontrol: sunucu cevap veriyor ✓", "Check: server is answering ✓", "Prüfung: Server antwortet ✓"));
                else
                    LogYaz(Dil.T("Kontrol: sunucu kendine cevap vermedi (", "Check: server did not answer itself (", "Prüfung: Server antwortet sich selbst nicht (") + s.Hata + ")");
            }
            finally { btnBaslat.Enabled = true; }
        }

        void CalisiyorDurumu()
        {
            if (Srv == null) return;
            string adr = Srv.Adres.Equals(IPAddress.Any) ? Dil.T("tüm kartlarda", "on all cards", "auf allen Karten") : Srv.Adres.ToString();
            if (!Srv.UstKaynak)
                Durum(Dil.T("✓ Çalışıyor: ", "✓ Running: ", "✓ Läuft: ") + adr + Dil.T("  ·  kaynak: bu bilgisayarın saati, stratum ", "  ·  source: this computer's clock, stratum ", "  ·  Quelle: Uhr dieses Computers, Stratum ") + Srv.Stratum, Yesil);
            else if (Srv.Senkron)
                Durum(Dil.T("✓ Çalışıyor: ", "✓ Running: ", "✓ Läuft: ") + adr + "\n" + Srv.UstDurum, Yesil);
            else
                Durum(Dil.T("Çalışıyor ama üst sunucuyla henüz eşitlenmedi: ", "Running but not yet synchronised with upstream: ", "Läuft, aber noch nicht synchronisiert: ") + "\n" + Srv.UstDurum, Kirmizi);
        }

        // ---- Windows Saat hizmeti ----
        static bool W32TimeCalisiyor()
        {
            var sb = new StringBuilder();
            Ag.Calistir("sc", "query w32time", sb);
            return sb.ToString().Contains("RUNNING");
        }

        static bool W32TimeDurdur()
        {
            Ag.Calistir("net", "stop w32time", null);
            for (int i = 0; i < 20; i++) { if (!W32TimeCalisiyor()) return true; Thread.Sleep(250); }
            return false;
        }

        // ---- Liste ----
        void ListeYenile()
        {
            if (Srv == null) return;
            var liste = Srv.Istemciler();
            lv.BeginUpdate();
            lv.Items.Clear();
            foreach (var k in liste)
            {
                string ad = k.Ad;
                lv.Items.Add(new ListViewItem(new[]
                {
                    k.Ip.ToString(), ad, CihazBilgi.Uretici(k.Mac), k.Sayac.ToString("N0", Dil.Kultur), k.Son.ToString("HH:mm:ss"),
                    k.FarkMs.HasValue ? NtpSunucu.FarkYazi(k.FarkMs.Value) : "—"
                }));
            }
            lv.EndUpdate();
        }

        void ExceleAktar()
        {
            if (lv.Items.Count == 0)
            {
                MessageBox.Show(this, Dil.T("Listede henüz cihaz yok.", "No devices in the list yet.", "Noch keine Geräte in der Liste."), Baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var d = new SaveFileDialog
            {
                Title = Dil.T("Listeyi kaydet", "Save list", "Liste speichern"),
                Filter = Dil.T("Excel dosyası|*.xlsx", "Excel file|*.xlsx", "Excel-Datei|*.xlsx"),
                FileName = "NTP_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm") + ".xlsx",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
            })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var satirlar = new List<string[]>();
                    var stiller = new List<int[]>();
                    satirlar.Add(new[] { Baslik }); stiller.Add(new[] { 1 });
                    satirlar.Add(new[] { Dil.T("Tarih", "Date", "Datum"), DateTime.Now.ToString("dd.MM.yyyy HH:mm") }); stiller.Add(new[] { 5, 0 });
                    satirlar.Add(new[] { Dil.T("Sunucu adresi", "Server address", "Serveradresse"), Srv != null ? (Srv.Adres.Equals(IPAddress.Any) ? Dil.T("tüm kartlar", "all cards", "alle Karten") : Srv.Adres.ToString()) : "" }); stiller.Add(new[] { 5, 0 });
                    satirlar.Add(new[] { Dil.T("Saat kaynağı", "Time source", "Zeitquelle"), rbUst.Checked ? UstAdres() : Dil.T("Bu bilgisayarın saati", "This computer's clock", "Uhr dieses Computers") }); stiller.Add(new[] { 5, 0 });
                    satirlar.Add(new[] { Dil.T("Cihaz sayısı", "Devices", "Geräte"), lv.Items.Count.ToString() }); stiller.Add(new[] { 5, 0 });
                    satirlar.Add(new string[0]); stiller.Add(new int[0]);
                    int baslikSatiri = satirlar.Count + 1;
                    satirlar.Add(lv.Columns.Cast<ColumnHeader>().Select(c => c.Text).ToArray()); stiller.Add(new[] { 2, 2, 2, 2, 2, 2 });
                    foreach (ListViewItem it in lv.Items)
                    {
                        satirlar.Add(it.SubItems.Cast<ListViewItem.ListViewSubItem>().Select(si => si.Text).ToArray());
                        stiller.Add(new[] { 6, 6, 6, 6, 6, 6 });
                    }
                    Excel.XlsxYaz(d.FileName, satirlar, stiller, new[] { 18.0, 28, 30, 10, 14, 16 }, baslikSatiri, "NTP");
                    if (MessageBox.Show(this, Dil.T("Kaydedildi:\n", "Saved:\n", "Gespeichert:\n") + d.FileName + Dil.T("\n\nŞimdi Excel'de açılsın mı?", "\n\nOpen in Excel now?", "\n\nJetzt in Excel öffnen?"),
                        Baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                        Process.Start(new ProcessStartInfo(d.FileName) { UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, Dil.T("Dosya kaydedilemedi:\n", "Could not save file:\n", "Datei konnte nicht gespeichert werden:\n") + ex.Message, Baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        // ---- Güvenlik duvarı ----
        void KuralAyarla(bool gerekli)
        {
            Ag.Calistir("netsh", "advfirewall firewall delete rule name=\"" + KuralAdi + "\"", null);
            Ag.Calistir("netsh", "advfirewall firewall delete rule name=\"" + EskiKuralAdi + "\"", null);
            if (gerekli)
                Ag.Calistir("netsh", "advfirewall firewall add rule name=\"" + KuralAdi + "\" dir=in action=allow protocol=UDP localport=123 program=\"" + Application.ExecutablePath + "\" enable=yes", null);
        }

        void Kapaniyor(object o, FormClosingEventArgs e)
        {
            if (Demo) return;
            if (TepsiyeGider(e.CloseReason, chkTepsi.Checked, Program.Yeniden, cikiliyor)) { e.Cancel = true; AyarlariKaydet(); TepsiyeKucult(); return; }
            if (Srv != null && !Program.Yeniden)
            {
                // Saatin yanındayken Windows kapanıyorsa soru sorulmaz
                bool sorma = e.CloseReason == CloseReason.WindowsShutDown && !Visible;
                if (!sorma && MessageBox.Show(this, Dil.T("NTP sunucusu çalışıyor. Durdurulup kapatılsın mı?", "The NTP server is running. Stop it and close?", "Der NTP-Server läuft. Stoppen und schließen?"),
                    Baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) { e.Cancel = true; cikiliyor = false; return; }
                Durdur(Dil.T("Sunucu durduruldu.", "Server stopped.", "Server gestoppt."), Metin);
            }
            if (w32timeDurduruldu && !Program.Yeniden) Ag.Calistir("net", "start w32time", null);
            AyarlariKaydet();
        }

        // ---- Saatin yanındaki simge ----
        // Yalnız kullanıcının çarpısı küçültür: güncelleme, Windows'un kapanması ve dil / tema yenilemesi kapatır
        internal static bool TepsiyeGider(CloseReason neden, bool secili, bool yeniliyor, bool cikis) { return secili && neden == CloseReason.UserClosing && !yeniliyor && !cikis; }

        void TepsiyeKucult()
        {
            Hide();
            if (tepsi == null)
            {
                var menu = new ContextMenuStrip();
                menu.Items.Add(Dil.T("Programı aç", "Open", "Öffnen"), null, (o, e) => AnaGoster());
                menu.Items.Add(Dil.T("Çıkış", "Exit", "Beenden"), null, (o, e) => { cikiliyor = true; Close(); });
                tepsi = new NotifyIcon { Icon = Icon ?? SystemIcons.Application, Text = KisaAd, ContextMenuStrip = menu, Visible = true };
                tepsi.MouseClick += (o, e) => { if (e.Button == MouseButtons.Left) AnaGoster(); };
            }
        }
        void AnaGoster()
        {
            Show(); if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate(); TepsiKaldir();
        }
        void TepsiKaldir()
        {
            if (tepsi == null) return;
            var menu = tepsi.ContextMenuStrip;
            tepsi.Visible = false; tepsi.Dispose(); tepsi = null;
            if (menu != null && IsHandleCreated && !IsDisposed) BeginInvoke((Action)menu.Dispose);   // menü kendi tıklaması bitmeden atılmasın
        }

        void BaslatAyarla()
        {
            if (yukleniyor) return;
            try { WindowsBaslat.Ayarla(chkBaslat.Checked); }
            catch (Exception ex)
            {
                lblAltDurum.Text = Dil.T("Ayarlanamadı: ", "Could not set: ", "Konnte nicht eingestellt werden: ") + ex.Message;
                yukleniyor = true; chkBaslat.Checked = !chkBaslat.Checked; yukleniyor = false;
            }
        }

        // Windows açılışında sunucuyu başlatır. Ağ kartı geç hazır olabilir: 2 dakika beklenir.
        void SunucuyuAcilistaBaslat()
        {
            int kalan = 60;
            var bekle = new System.Windows.Forms.Timer { Interval = 2000 };
            Action dene = () =>
            {
                if (Srv != null) { bekle.Stop(); return; }
                var n = chkHepsi.Checked ? null : Taze();
                bool hazir = chkHepsi.Checked || n != null && n.OperationalStatus == OperationalStatus.Up && KartAdresi(n) != null;
                if (!hazir && --kalan > 0) return;
                bekle.Stop();
                BaslatDurdur();
            };
            bekle.Tick += (o, e) => dene();
            bekle.Start();
            dene();
        }

        // ---- Ayar dosyası ----
        void AyarlariYukle()
        {
            var a = new Dictionary<string, string>();
            try
            {
                if (File.Exists(AyarDosyasi))
                    foreach (var s in File.ReadAllLines(AyarDosyasi, Encoding.UTF8))
                    {
                        var p = s.Split(new[] { '|' }, 3);
                        if (p.Length == 3 && p[0] == "N") a[p[1]] = p[2];
                    }
            }
            catch { }
            Func<string, string, string> al = (k, d) => { string v; return a.TryGetValue(k, out v) ? v : d; };
            KartlariYukle(al("kart", ""));
            chkHepsi.Checked = al("hepsi", "0") == "1";
            rbUst.Checked = al("kaynak", "yerel") == "ust";
            rbYerel.Checked = !rbUst.Checked;
            UstListesi(al("sonlar", ""));
            cmbUst.Text = al("ust", "");
            int st; if (int.TryParse(al("stratum", "10"), out st) && st >= 1 && st <= 15) nudStratum.Value = st;
            chkTepsi.Checked = al("tepsi", "0") == "1";
            chkSaat.Checked = al("acilistepsi", "0") == "1";
            chkSunucu.Checked = al("acilissunucu", "0") == "1";
        }

        void AyarlariKaydet()
        {
            if (Demo) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(AyarDosyasi));
                File.WriteAllLines(AyarDosyasi, new[]
                {
                    "AYAR|dil|" + Dil.Kodlar[Dil.K], Tema.AyarSatiri(),
                    "N|kart|" + SeciliId(), "N|hepsi|" + (chkHepsi.Checked ? "1" : "0"), "N|kaynak|" + (rbUst.Checked ? "ust" : "yerel"),
                    "N|ust|" + UstAdres(), "N|sonlar|" + string.Join(",", sonKullanilan), "N|stratum|" + nudStratum.Value,
                    "N|tepsi|" + (chkTepsi.Checked ? "1" : "0"), "N|acilistepsi|" + (chkSaat.Checked ? "1" : "0"), "N|acilissunucu|" + (chkSunucu.Checked ? "1" : "0")
                }, Encoding.UTF8);
            }
            catch { }
        }

        // ---- Ekran görüntüsü için örnek veri ----
        void DemoDoldur()
        {
            lblKart.Text = Dil.T("Cihazlarda NTP sunucusu olarak bu adresi yazın:  ", "Enter this address as NTP server on the devices:  ", "Diese Adresse als NTP-Server in den Geräten eintragen:  ") + "172.21.10.2";
            cmbKart.Items.Clear(); cmbKart.Items.Add("Ethernet   (" + Dil.T("Kablolu, bağlı", "Wired, connected", "Kabel, verbunden") + ")"); cmbKart.SelectedIndex = 0;
            btnBaslat.Text = Dil.T("■ Durdur", "■ Stop", "■ Stopp"); btnBaslat.BackColor = Kirmizi;
            Durum(Dil.T("✓ Çalışıyor: ", "✓ Running: ", "✓ Läuft: ") + "172.21.10.2" + Dil.T("  ·  kaynak: bu bilgisayarın saati, stratum ", "  ·  source: this computer's clock, stratum ", "  ·  Quelle: Uhr dieses Computers, Stratum ") + "10", Yesil);
            lblSayac.Text = "1.284" + Dil.T(" cevap", " replies", " Antworten") + "\n5" + Dil.T(" cihaz", " devices", " Geräte");
            var simdi = DateTime.Now;
            var ornek = new[]
            {
                new[] { "172.21.10.21", "CAM-01", "Axis Communications AB", "214", "-4", "+0.4 ms" },
                new[] { "172.21.10.22", "CAM-02", "Axis Communications AB", "211", "-9", "−0.2 ms" },
                new[] { "172.21.10.40", "BOLERO-ANT1", "Riedel Communications", "388", "-2", "+1.1 ms" },
                new[] { "172.21.10.51", "REC-PLAYOUT", "Dell Inc.", "96", "-31", "+12.6 ms" },
                new[] { "172.21.10.60", "MV-RACK2", "Blackmagic Design", "375", "-6", "−0.8 ms" },
            };
            lv.Items.Clear();
            foreach (var r in ornek) { var x = (string[])r.Clone(); x[4] = simdi.AddSeconds(int.Parse(r[4])).ToString("HH:mm:ss"); lv.Items.Add(new ListViewItem(x)); }
            txtLog.Text = "";
            LogYaz(Dil.T("Sunucu başladı: ", "Server started: ", "Server gestartet: ") + "172.21.10.2:123");
            LogYaz(Dil.T("Kontrol: sunucu cevap veriyor ✓", "Check: server is answering ✓", "Prüfung: Server antwortet ✓"));
            LogYaz("172.21.10.21" + Dil.T(" saat istedi (NTPv4)", " requested the time (NTPv4)", " hat die Zeit angefragt (NTPv4)"));
            lblAltDurum.Text = Dil.T("Sunucu çalışıyor. Kapatınca durur.", "Server running. It stops when you close the program.", "Server läuft. Stoppt beim Schließen.");
        }

        public void CizimeHazirla() { ActiveControl = lv; lv.SelectedItems.Clear(); SaatGoster(); Refresh(); Application.DoEvents(); }

        // ================= Sosyal medya ve iletişim =================
        internal static void Ac(string adres)
        {
            try { Process.Start(new ProcessStartInfo("explorer.exe", "\"" + adres + "\"") { UseShellExecute = true }); }
            catch
            {
                try { Process.Start(new ProcessStartInfo(adres) { UseShellExecute = true }); } catch { }
            }
        }

        static Bitmap Simge(int tur)
        {
            int s = 26;
            var b = new Bitmap(s, s);
            using (var g = Graphics.FromImage(b))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                if (tur == 0)
                {
                    using (var yol = Yuvarlak(new Rectangle(1, 5, s - 2, s - 10), 6)) g.FillPath(new SolidBrush(Color.FromArgb(255, 0, 0)), yol);
                    g.FillPolygon(Brushes.White, new[] { new PointF(10.5f, 9), new PointF(10.5f, 17), new PointF(17.5f, 13) });
                }
                else if (tur == 1)
                {
                    using (var yol = Yuvarlak(new Rectangle(1, 1, s - 2, s - 2), 7))
                    using (var fr = new System.Drawing.Drawing2D.LinearGradientBrush(new Point(0, s), new Point(s, 0), Color.FromArgb(254, 218, 117), Color.FromArgb(150, 47, 191)))
                    {
                        fr.InterpolationColors = new System.Drawing.Drawing2D.ColorBlend
                        {
                            Colors = new[] { Color.FromArgb(254, 218, 117), Color.FromArgb(250, 126, 30), Color.FromArgb(214, 41, 118), Color.FromArgb(150, 47, 191) },
                            Positions = new[] { 0f, 0.3f, 0.6f, 1f }
                        };
                        g.FillPath(fr, yol);
                    }
                    using (var pen = new Pen(Color.White, 2f))
                    {
                        using (var yol = Yuvarlak(new Rectangle(6, 6, 14, 14), 4)) g.DrawPath(pen, yol);
                        g.DrawEllipse(pen, 9.5f, 9.5f, 7, 7);
                    }
                    g.FillEllipse(Brushes.White, 16.5f, 7.5f, 2.2f, 2.2f);
                }
                else
                {
                    g.FillEllipse(new SolidBrush(Color.FromArgb(24, 119, 242)), 1, 1, s - 2, s - 2);
                    using (var f = new Font("Arial", 15f, FontStyle.Bold, GraphicsUnit.Pixel))
                    {
                        var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                        g.DrawString("f", f, Brushes.White, new RectangleF(1, 3, s, s), sf);
                    }
                }
            }
            return b;
        }

        static System.Drawing.Drawing2D.GraphicsPath Yuvarlak(Rectangle r, int y)
        {
            var p = new System.Drawing.Drawing2D.GraphicsPath();
            int d = y * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        void SosyalEkle(Panel header, int x0)
        {
            var ipucu = new ToolTip();
            var liste = new[]
            {
                new { Tur = 0, Adres = YouTubeAdres, Yazi = Dil.T("YouTube'da abone ol", "Subscribe on YouTube", "Auf YouTube abonnieren") },
                new { Tur = 1, Adres = InstagramAdres, Yazi = Dil.T("Instagram'da takip et", "Follow on Instagram", "Auf Instagram folgen") },
                new { Tur = 2, Adres = FacebookAdres, Yazi = Dil.T("Facebook'ta takip et", "Follow on Facebook", "Auf Facebook folgen") },
            };
            int x = x0;
            foreach (var s in liste)
            {
                var pb = new PictureBox { Image = Simge(s.Tur), Location = new Point(x, 44), Size = new Size(26, 26), Cursor = Cursors.Hand, BackColor = Koyu };
                string adres = s.Adres;
                pb.Click += (o, e) => Ac(adres);
                ipucu.SetToolTip(pb, s.Yazi);
                header.Controls.Add(pb);
                x += 34;
            }
            var lnkMail = new LinkLabel { Text = Dil.T("İletişim", "Contact", "Kontakt"), AutoSize = true, Location = new Point(x0, 88), BackColor = Koyu, LinkColor = AcikMavi, ActiveLinkColor = Color.White, LinkBehavior = LinkBehavior.HoverUnderline, Font = new Font("Segoe UI", 9f) };
            lnkMail.LinkClicked += (o, e) => MailAc();
            ipucu.SetToolTip(lnkMail, MailAdres);
            header.Controls.Add(lnkMail);
            var lnkGit = new LinkLabel { Text = "GitHub", AutoSize = true, Location = new Point(x0 + 54, 88), BackColor = Koyu, LinkColor = AcikMavi, ActiveLinkColor = Color.White, LinkBehavior = LinkBehavior.HoverUnderline, Font = new Font("Segoe UI", 9f) };
            lnkGit.LinkClicked += (o, e) => Ac(GitHubAdres);
            ipucu.SetToolTip(lnkGit, Dil.T("Yeni sürümler", "New versions", "Neue Versionen"));
            header.Controls.Add(lnkGit);
            lnkGit.Left = lnkMail.Right + 4;
        }

        void KisayolKoy()
        {
            try
            {
                Guncelleme.KisayolOlustur(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Path.GetFullPath(Application.ExecutablePath));
                MessageBox.Show(this, Dil.T("Kısayol masaüstüne kondu: ", "Shortcut placed on the desktop: ", "Verknüpfung auf dem Desktop erstellt: ") + "\"" + KisaAd + "\"", Baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Dil.T("Kısayol oluşturulamadı:\n", "Could not create the shortcut:\n", "Die Verknüpfung konnte nicht erstellt werden:\n") + ex.Message, Baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        void MailAc()
        {
            string surum = Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
            string konu = Dil.T("Technoscope NTP Server – Soru / Öneri", "Technoscope NTP Server – Question / Feedback", "Technoscope NTP Server – Frage / Feedback");
            string govde = Dil.T("Merhaba,\n\n\n\n", "Hello,\n\n\n\n", "Hallo,\n\n\n\n") +
                           "---\n" + Dil.T("Program sürümü: ", "Program version: ", "Programmversion: ") + surum +
                           "\nWindows: " + Environment.OSVersion.Version;
            try { Clipboard.SetText(MailAdres); } catch { }
            Ac("mailto:" + MailAdres + "?subject=" + Uri.EscapeDataString(konu) + "&body=" + Uri.EscapeDataString(govde.Replace("\n", "\r\n")));
            lblAltDurum.Text = Dil.T("Mail adresi kopyalandı: ", "Email address copied: ", "E-Mail-Adresse kopiert: ") + MailAdres;
        }
    }
}
