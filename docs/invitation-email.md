# Einladungen über Gmail

Die Webapp versendet Einladungen über die Gmail API per HTTPS. Gruppenleitungen
können in den Gruppendetails eine Empfängeradresse eingeben. Der bestehende
Link zum Kopieren bleibt verfügbar.

## Google einrichten

1. In der Google Cloud Console ein Projekt erstellen und die Gmail API aktivieren.
2. Den OAuth-Zustimmungsbildschirm einrichten und bei einer externen App im
   Testmodus das Absenderkonto als Testnutzer hinzufügen.
3. Einen OAuth-Client vom Typ Webanwendung anlegen. Für die einmalige
   Einrichtung kann Google OAuth Playground verwendet werden. Dazu
   https://developers.google.com/oauthplayground als Redirect-URI eintragen.
4. Im OAuth Playground unter den Einstellungen „Use your own OAuth credentials“
   aktivieren und die Client-Daten eintragen. Den Scope
   https://www.googleapis.com/auth/gmail.send autorisieren und den Code gegen
   Tokens tauschen. Das Absenderkonto auswählen.
5. Den Refresh-Token zusammen mit Client-ID und Client-Secret sicher speichern.
   Die Geheimnisse gehören weder in Git noch in öffentliche Logs.

Bei externen OAuth-Apps im Testmodus laufen Refresh-Tokens für diesen Scope
laut Google üblicherweise nach sieben Tagen ab. Für dauerhaften Betrieb die
Veröffentlichungs- und gegebenenfalls Verifizierungsanforderungen von Google
prüfen.

## Konfiguration

In Render bei der **Webapp** unter Environment folgende Variablen setzen:

| Variable | Wert |
| --- | --- |
| InvitationEmail__Sender | Gmail-Adresse des autorisierten Kontos |
| InvitationEmail__ClientId | OAuth-Client-ID |
| InvitationEmail__ClientSecret | OAuth-Client-Secret |
| InvitationEmail__RefreshToken | OAuth-Refresh-Token |
| InvitationEmail__PublicBaseUrl | https://wichtly.onrender.com/ |

Lokal können dieselben Schlüssel mit Doppelpunkt über .NET User Secrets
gesetzt werden. Beispiel für den nicht geheimen Absender:

```powershell
dotnet user-secrets set "InvitationEmail:Sender" "wichtly067@gmail.com" --project WichtelApp.csproj
```

Das normale Gmail-Passwort wird nicht benötigt. Ohne OAuth-Konfiguration zeigt
das Formular einen Hinweis und verschickt keine Nachricht.
