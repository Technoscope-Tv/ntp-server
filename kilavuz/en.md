# Technoscope NTP Server · User manual {#baslangic}

Windows 10 / 11 · by Kamil Özgen · Technoscope

![Main window](../ekran/ntp-en-acik.png)

## What does it do? {#ne}

This program turns a Windows PC into a **time (NTP) server** for the devices on the network. On broadcast networks without internet, cameras, intercoms, recorders and computers share the same time, so logs and recordings line up.

The program works while it is open and stops when you close it. No installation needed.

> This is an NTP server with millisecond accuracy. It is not the **PTP** clock used by Dante, AES67 and SMPTE ST 2110 and does not replace it.

## Quick start {#hizli}

1. Download and unzip, then double-click the exe. Click **Yes** when asked for administrator rights (for the firewall rule and the Windows Time service).
2. Choose the card the devices are connected to in **Network card**. The address to enter on the devices appears below it.
3. Choose the **Time source**: this computer's clock or another NTP server.
4. Click **Start**.
5. On the devices, enter the address shown by the program as NTP server.

> If Windows shows "unknown publisher": **More info → Run anyway**.

## Network card {#kart}

- The server answers on the selected card. With **Answer on all network cards** it works on every card and lists the addresses it answers on.
- If the card has no address or the cable is unplugged, the program warns you. You can give the card an address with [IP Setup](https://github.com/Technoscope-Tv/ip-setup).

## Time source {#kaynak}

- **This computer's clock:** Devices get this computer's time. The simplest choice for closed networks. Set the PC clock correctly beforehand.
- **Take from another NTP server:** The program asks the chosen server every 64 seconds (4 measurements each time; the one with the shortest delay is used). **The PC clock is not changed**; the correction is applied only to the time served to the devices.
- The list has ready-made servers: NTP Pool (worldwide, Europe, Germany, Türkiye), PTB (German official time), TÜBİTAK UME (Turkish official time), NIST, Cloudflare, Microsoft, Apple, Google. You can also type the address of another device or your own server in the box under the option (`10.1.1.1` or `time.company.local:123`). Clicking the box selects the option automatically.
- **Test** asks the server once and shows the stratum, the delay and this computer's clock offset.

> Google's servers smear leap seconds. Don't mix Google with other servers on the same network.

## Stratum {#stratum}

The stratum shows the distance from the time source (lower = closer).

- With this computer's clock as source you choose the stratum; **10 is recommended**, so devices prefer a better time source if the network has one.
- With another server as source the stratum is that server's value + 1, automatically.

## Devices asking for the time {#liste}

Every device that asks for the time is listed: IP address, device name, manufacturer, number of requests, last request and **clock offset**.

- **Clock offset:** The difference between the device's own clock in its last request and this server. It can be large at first and shrinks as the device synchronises. Some devices don't send their time; then `—` is shown.
- **Export to Excel:** Saves the list as a coloured, filterable `.xlsx` file.
- Below the clock you see the number of replies and devices; the box at the bottom shows program messages.

## Done right {#dogruluk}

- Answers NTPv1–v4 clients and uses the 100 ns Windows clock.
- If the upstream server is never reached, devices are told **"not synchronised"** (stratum 16) instead of getting a wrong time. If it was synchronised before, the last correction is kept.

## Windows Time service {#w32time}

If the Windows Time service (W32Time) holds port 123, the program asks: with **Yes** the service is stopped while the program runs and restarted when it closes.


## Updates {#guncelleme}

When it starts, the program checks once on the internet whether a new version exists. Without internet it shows nothing.

- **Check for updates:** use this link in the header at any time. The program tells you whether there is a new version or whether it could not reach the internet.
- If there is a new version, a yellow link replaces "by Kamil Özgen · Technoscope" in the header: **New version vX.Y available · Update**.
- Click it and the program asks first. If you click **Yes**, it downloads the new version into the same folder, starts it and deletes the old exe.
- The program never installs anything by itself. Nothing changes until you click.
- If the NTP server is running, stop it first.
- Your settings are kept.
- If the program is in a folder it cannot write to, the release page opens in your browser; download the new zip there.
- After an update, the desktop shortcut points to the new version automatically.

## Desktop shortcut {#kisayol}

The **Create desktop shortcut** button at the bottom of the window puts an "NTP Server" shortcut on the desktop; a shortcut with the old name is renamed. If you move the program folder, click it again.

## Next to the clock and Windows start {#tepsi}

- **The program never opens twice:** clicking the shortcut while it is running brings the open window to the front.
- **Close button keeps it running next to the clock:** the close button hides the window. Click the icon to bring it back; right-click for **Exit**. The **Close** button quits the program.
- **Start with Windows:** the program opens when you sign in (via Task Scheduler, without an administrator prompt).
- **At Windows start, stay next to the clock:** starts hidden only when Windows starts it.
- **At Windows start, also start the NTP server:** the server starts with the last settings. If Windows Time holds port 123, the program still asks.

## Troubleshooting {#sorunlar}

**"Port 123 is in use"**
Another NTP program (Meinberg NTP, another time server) or the Windows Time service may be running. Close that program or allow the service to be stopped.

**A device doesn't appear in the list**
Check the NTP server address on the device. Run the program as administrator so the firewall rule (incoming UDP 123) is added. Check that the device and the PC are on the same network.

**"Upstream server not reachable"**
Check the internet connection and the firewall (outgoing UDP 123); try another server with **Test**. On a closed network choose **This computer's clock**.

**A device's clock offset stays large**
Some devices ask only every few minutes or only at boot. Restart the device or shorten its sync interval.

## Settings {#ayarlar}

Language, theme, card and source are stored in `%AppData%\Technoscope\NtpSunucu.txt`.

## Contact {#iletisim}

Questions and ideas: the **Contact** link in the program or info@technoscopetv.com. New versions: [github.com/Technoscope-Tv/ntp-server](https://github.com/Technoscope-Tv/ntp-server). Videos: [YouTube @Technoscope_Tv](https://www.youtube.com/@Technoscope_Tv).
