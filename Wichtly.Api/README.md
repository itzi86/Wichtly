# Wichtly API

Die API ist der erste Einstieg für eine spätere Android- und iOS-App. Website und API verwenden dieselben Datenmodelle aus `Wichtly.Core` und können dieselbe PostgreSQL-Datenbank nutzen.

## Lokal starten

Im Projektverzeichnis die API starten. Im Development-Modus verwendet sie bei fehlender eigener Verbindung die lokale `appsettings.Development.json` der Website. Beide Projekte teilen außerdem dieselbe User-Secrets-Konfiguration.

```powershell
dotnet run --project .\Wichtly.Api
```

Alternativ lässt sich die Verbindung für die aktuelle PowerShell-Sitzung überschreiben.

```powershell
$env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5432;Database=DEINE_DB;Username=DEIN_USER;Password=DEIN_PASSWORT"
dotnet run --project .\Wichtly.Api
```

Die ausgegebene Adresse ist die Basisadresse der API. Zugangsdaten nicht einchecken. Die API führt keine Migrationen automatisch aus. Die vorhandenen Migrationen bleiben im Webprojekt. Bei Bedarf können sie mit `dotnet ef database update --project .\WichtelApp.csproj --startup-project .\WichtelApp.csproj` auf die konfigurierte Datenbank angewendet werden. Vorher die Zielverbindung prüfen.

## Erste Endpunkte

| Methode | Pfad | Zweck |
| --- | --- | --- |
| GET | `/health` | Erreichbarkeit des Prozesses |
| POST | `/auth/login` | Anmeldung mit E-Mail und Passwort |
| POST | `/auth/refresh` | Zugriffstoken erneuern |
| GET | `/api/me` | Eigenes Profil |
| GET | `/api/groups` | Eigene Gruppen |
| GET | `/api/groups/{groupId}/wishes` | Eigene Wünsche der Gruppe |
| POST | `/api/groups/{groupId}/wishes` | Wunsch anlegen |
| DELETE | `/api/groups/{groupId}/wishes/{wishId}` | Eigenen Wunsch löschen |
| GET | `/api/draws` | Eigene aktive Zuteilungen auflisten |
| GET | `/api/draws/{groupId}` | Zugewiesene Person mit Adresse und Wünschen anzeigen |

Ein Wunsch wird als JSON mit `title`, optional `link` und optional `price` gesendet. Links müssen HTTP oder HTTPS verwenden. Zuteilungen sind nur für die jeweils beschenkende Person und bis einschließlich des Gruppendatums abrufbar.

Für die Anmeldung wird ein JSON-Objekt mit `email` und `password` gesendet. Die Antwort enthält ein `accessToken`. Bei geschützten Anfragen wird es als `Authorization: Bearer <accessToken>` übertragen. Die Identity-Endpunkte bieten zusätzlich unter anderem Registrierung und Kontoverwaltung unter `/auth` an.

Für den Betrieb HTTPS verwenden und die Schlüssel für ASP.NET Core Data Protection dauerhaft und geschützt speichern. Vor Veröffentlichung müssen insbesondere E-Mail-Versand, Registrierung, Berechtigungen und die übrigen Funktionen wie Wünsche und Auslosungen für die mobile Nutzung geprüft bzw. ergänzt werden.
