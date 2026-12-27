# Technoscope NTP Server · Handbuch {#baslangic}

Windows 10 / 11 · by Kamil Özgen · Technoscope

![Hauptfenster](../ekran/ntp-de-acik.png)

## Wozu dient das Programm? {#ne}

Das Programm macht einen Windows-PC zum **Zeitserver (NTP)** für die Geräte im Netz. In Sendenetzen ohne Internet haben Kameras, Intercoms, Recorder und Computer dieselbe Uhrzeit, sodass Logs und Aufnahmen zusammenpassen.

Das Programm läuft, solange es geöffnet ist, und stoppt beim Schließen. Keine Installation nötig.

> Dies ist ein NTP-Server mit Millisekunden-Genauigkeit. Er ist nicht die **PTP**-Uhr von Dante, AES67 und SMPTE ST 2110 und ersetzt sie nicht.

## Schnellstart {#hizli}

1. Zip herunterladen, entpacken und die exe doppelklicken. Die Frage nach Administratorrechten mit **Ja** beantworten (für die Firewall-Regel und den Windows-Zeitdienst).
2. Unter **Netzwerkkarte** die Karte wählen, an der die Geräte hängen. Darunter steht die Adresse für die Geräte.
3. Die **Zeitquelle** wählen: Uhr dieses Computers oder ein anderer NTP-Server.
4. **Starten** klicken.
5. In den Geräten die angezeigte Adresse als NTP-Server eintragen.

> Meldet Windows „Unbekannter Herausgeber“: **Weitere Informationen → Trotzdem ausführen**.

## Netzwerkkarte {#kart}

- Der Server antwortet auf der gewählten Karte. Mit **Auf allen Netzwerkkarten antworten** läuft er auf allen Karten und zeigt die Adressen, auf denen er antwortet.
- Hat die Karte keine Adresse oder ist das Kabel nicht eingesteckt, warnt das Programm. Eine Adresse vergeben Sie z. B. mit [IP Setup](https://github.com/Technoscope-Tv/ip-setup).

## Zeitquelle {#kaynak}

- **Uhr dieses Computers:** Die Geräte erhalten die Zeit dieses Computers. Am einfachsten für geschlossene Netze. Die PC-Uhr vorher richtig stellen.
- **Von anderem NTP-Server:** Das Programm fragt den gewählten Server alle 64 Sekunden (jeweils 4 Messungen; die mit der kürzesten Verzögerung zählt). **Die PC-Uhr bleibt unverändert**; die Korrektur gilt nur für die verteilte Zeit.
- Die Liste enthält fertige Server: NTP Pool (weltweit, Europa, Deutschland, Türkei), PTB (gesetzliche Zeit), TÜBİTAK UME (türkische Normalzeit), NIST, Cloudflare, Microsoft, Apple, Google. Die Adresse eines anderen Geräts oder eigenen Servers in das Feld unter der Option eintippen (`10.1.1.1` oder `zeit.firma.local:123`). Ein Klick in das Feld wählt die Option automatisch.
- **Testen** fragt den Server einmal und zeigt Stratum, Verzögerung und Abweichung der Uhr dieses Computers.

> Die Google-Server verschmieren Schaltsekunden. Google nicht mit anderen Servern im selben Netz mischen.

## Stratum {#stratum}

Das Stratum zeigt den Abstand zur Zeitquelle (kleiner = näher).

- Mit der Uhr dieses Computers wählen Sie das Stratum selbst; **10 wird empfohlen**, damit Geräte eine bessere Zeitquelle im Netz bevorzugen.
- Mit einem anderen Server als Quelle ist das Stratum automatisch dessen Wert + 1.

## Geräte, die die Zeit abfragen {#liste}

Jedes abfragende Gerät erscheint in der Liste: IP-Adresse, Gerätename, Hersteller, Anzahl der Anfragen, letzte Anfrage und **Zeitabweichung**.

- **Zeitabweichung:** Unterschied zwischen der eigenen Uhr des Geräts in der letzten Anfrage und diesem Server. Anfangs evtl. groß, wird mit der Synchronisierung kleiner. Manche Geräte senden keine Zeit; dann steht `—`.
- **Excel-Export:** Speichert die Liste als farbige, filterbare `.xlsx`-Datei.
- Unter der Uhr stehen die Zahl der Antworten und Geräte; das Feld unten zeigt Programmmeldungen.

## Sauber umgesetzt {#dogruluk}

- Antwortet NTPv1–v4-Clients und nutzt die 100-ns-Uhr von Windows.
- Ist der übergeordnete Server nie erreichbar, erhalten die Geräte **„nicht synchronisiert“** (Stratum 16) statt einer falschen Zeit. War er vorher erreichbar, wird die letzte Korrektur weiter verwendet.

## Windows-Zeitdienst {#w32time}

Belegt der Windows-Zeitdienst (W32Time) Port 123, fragt das Programm nach: Mit **Ja** wird der Dienst gestoppt, solange das Programm läuft, und beim Schließen wieder gestartet.


## Aktualisierung {#guncelleme}

Beim Start prüft das Programm einmal im Internet, ob es eine neue Version gibt. Ohne Internet wird nichts angezeigt.

- **Nach Updates suchen:** Mit diesem Link im Kopfbereich jederzeit prüfen. Das Programm meldet, ob es eine neue Version gibt oder ob das Internet nicht erreichbar ist.
- Gibt es eine neue Version, erscheint im Kopfbereich statt "by Kamil Özgen · Technoscope" ein gelber Link: **Neue Version vX.Y verfügbar · Aktualisieren**.
- Nach einem Klick fragt das Programm nach. Mit **Ja** lädt es die neue Version in denselben Ordner, startet sie und löscht die alte exe.
- Das Programm installiert nie etwas von selbst. Ohne Klick ändert sich nichts.
- Läuft der NTP-Server, ihn zuerst stoppen.
- Ihre Einstellungen bleiben erhalten.
- Liegt das Programm in einem Ordner ohne Schreibrecht, öffnet sich die Release-Seite im Browser; dort die neue Zip-Datei laden.
- Nach der Aktualisierung zeigt die Desktop-Verknüpfung automatisch auf die neue Version.

## Desktop-Verknüpfung {#kisayol}

Der Knopf **Desktop-Verknüpfung erstellen** unten im Fenster legt die Verknüpfung „NTP Server“ auf den Desktop; eine Verknüpfung mit dem alten Namen wird umbenannt. Wird der Programmordner verschoben, den Knopf erneut anklicken.

## Neben der Uhr und Autostart {#tepsi}

- **Das Programm öffnet sich nicht zweimal:** Ein Klick auf die Verknüpfung holt das offene Fenster nach vorn.
- **Schließen: neben der Uhr weiterlaufen:** Das X blendet das Fenster aus. Ein Klick auf das Symbol holt es zurück, Rechtsklick: **Beenden**. Die Taste **Schließen** beendet das Programm.
- **Mit Windows starten:** Das Programm öffnet sich bei der Anmeldung (über die Aufgabenplanung, ohne Administratorabfrage).
- **Beim Windows-Start neben der Uhr starten:** startet nur beim Windows-Start ausgeblendet.
- **Beim Windows-Start auch den NTP-Server starten:** Der Server startet mit den letzten Einstellungen. Belegt der Windows-Zeitdienst Port 123, fragt das Programm trotzdem.

## Fehlerbehebung {#sorunlar}

**„Port 123 ist belegt“**
Ein anderes NTP-Programm (Meinberg NTP, ein anderer Zeitserver) oder der Windows-Zeitdienst läuft evtl. Das Programm schließen oder das Stoppen des Dienstes erlauben.

**Ein Gerät erscheint nicht in der Liste**
NTP-Server-Adresse im Gerät prüfen. Programm als Administrator starten, damit die Firewall-Regel (eingehend UDP 123) angelegt wird. Prüfen, ob Gerät und PC im selben Netz sind.

**„Übergeordneter Server nicht erreichbar“**
Internetverbindung und Firewall (ausgehend UDP 123) prüfen; mit **Testen** einen anderen Server versuchen. Im geschlossenen Netz **Uhr dieses Computers** wählen.

**Die Zeitabweichung eines Geräts bleibt groß**
Manche Geräte fragen nur alle paar Minuten oder nur beim Start. Gerät neu starten oder sein Synchronisierungsintervall verkürzen.

## Einstellungen {#ayarlar}

Sprache, Design, Karte und Quelle werden in `%AppData%\Technoscope\NtpSunucu.txt` gespeichert.

## Kontakt {#iletisim}

Fragen und Vorschläge: der Link **Kontakt** im Programm oder info@technoscopetv.com. Neue Versionen: [github.com/Technoscope-Tv/ntp-server](https://github.com/Technoscope-Tv/ntp-server). Videos: [YouTube @Technoscope_Tv](https://www.youtube.com/@Technoscope_Tv).
