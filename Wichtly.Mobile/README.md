# Wichtly Mobile

Die native .NET-MAUI-App für Android und iOS verwendet die Wichtly-API.

## Lokal testen

1. In Visual Studio die Workload **Entwicklung mit .NET MAUI** und den zum Projekt passenden .NET-11-SDK installieren.
2. **Wichtly.Api** mit dem Development-Profil starten.
3. **Wichtly.Mobile** als Startprojekt auswählen und einen Android-Emulator starten.
4. Die vorbelegte API-Adresse `http://10.0.2.2:52639` verbindet den Android-Standardemulator mit dem Windows-Host. In der Debug-Konfiguration ist lokaler HTTP-Verkehr erlaubt.
5. Mit einem vorhandenen Wichtly-Konto anmelden.

Auf einem echten Android-Gerät ist eine vom Gerät erreichbare HTTPS-Adresse erforderlich. Für iOS werden ein Mac mit passendem Xcode und für Windows gegebenenfalls die Kopplung mit dem Mac benötigt. Die API-Adresse muss vom Simulator oder Gerät erreichbar sein und ein vertrauenswürdiges HTTPS-Zertifikat verwenden.

## Aktueller Umfang

- Anmeldung und Abmeldung
- Eigene Gruppen anzeigen
- Navigation am unteren Bildschirmrand zwischen Gruppen, Mein Wichtel und Wünsche
- Eigene Wünsche je Gruppe anzeigen, hinzufügen und löschen
- Persönliche Zuteilungen nach Auswahl anzeigen

Das Zugriffstoken bleibt vorerst im Arbeitsspeicher. Nach einem Neustart oder Ablauf ist eine erneute Anmeldung erforderlich. Die Release-Konfiguration erlaubt ausschließlich HTTPS.
