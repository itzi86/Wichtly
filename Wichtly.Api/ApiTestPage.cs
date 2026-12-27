internal static class ApiTestPage
{
    public const string Html = """
        <!doctype html>
        <html lang="de">
        <head>
          <meta charset="utf-8">
          <meta name="viewport" content="width=device-width, initial-scale=1">
          <title>Wichtly API testen</title>
          <style>
            body { font: 16px system-ui, sans-serif; background: #f5f2fa; color: #292137; margin: 0; padding: 24px; }
            main { max-width: 440px; margin: 5vh auto; background: white; border-radius: 18px; padding: 24px; }
            label, input, button { display: block; width: 100%; box-sizing: border-box; }
            input, button { font: inherit; padding: 12px; border-radius: 9px; margin: 8px 0 16px; }
            input { border: 1px solid #bdb4ca; }
            button { background: #7136dc; color: white; border: 0; cursor: pointer; }
            pre { white-space: pre-wrap; overflow-wrap: anywhere; }
          </style>
        </head>
        <body><main>
          <h1>Wichtly API testen</h1>
          <p>Mit deinem bestehenden Wichtly-Konto anmelden. Das Passwort wird nur an diese API gesendet.</p>
          <form id="testForm">
            <label for="email">E-Mail</label>
            <input id="email" type="email" autocomplete="username" required>
            <label for="password">Passwort</label>
            <input id="password" type="password" autocomplete="current-password" required>
            <button type="submit">Anmelden und testen</button>
          </form>
          <pre id="result" role="status" aria-live="polite"></pre>
        </main>
        <script>
          const form = document.getElementById('testForm');
          const result = document.getElementById('result');
          form.addEventListener('submit', async event => {
            event.preventDefault();
            const button = form.querySelector('button');
            button.disabled = true;
            result.textContent = 'Test läuft …';
            try {
              const login = await fetch('/auth/login', {
                method: 'POST', headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ email: document.getElementById('email').value,
                  password: document.getElementById('password').value })
              });
              if (!login.ok) throw new Error('Anmeldung fehlgeschlagen (HTTP ' + login.status + ').');
              const token = (await login.json()).accessToken;
              if (!token) throw new Error('Kein Zugriffstoken erhalten.');
              document.getElementById('password').value = '';
              const headers = { Authorization: 'Bearer ' + token };
              const profile = await fetch('/api/me', { headers });
              if (!profile.ok) throw new Error('Profil konnte nicht geladen werden (HTTP ' + profile.status + ').');
              await profile.json();
              const groups = await fetch('/api/groups', { headers });
              if (!groups.ok) throw new Error('Gruppen konnten nicht geladen werden (HTTP ' + groups.status + ').');
              const list = await groups.json();
              const lines = ['✓ Anmeldung erfolgreich', '✓ Profil geladen', '✓ Gruppen geladen: ' + list.length];
              if (list.length) {
                for (const group of list) {
                  const wishes = await fetch('/api/groups/' + group.id + '/wishes', { headers });
                  if (!wishes.ok) throw new Error('Wünsche für ' + group.name + ' konnten nicht geladen werden (HTTP ' + wishes.status + ').');
                  lines.push('✓ Wünsche – ' + group.name + ': ' + (await wishes.json()).length);
                }
              } else {
                lines.push('– Wünsche übersprungen (keine Gruppe)');
              }
              const draws = await fetch('/api/draws', { headers });
              if (!draws.ok) throw new Error('Zuteilungen konnten nicht geladen werden (HTTP ' + draws.status + ').');
              const assignments = await draws.json();
              lines.push('✓ Aktive Zuteilungen: ' + assignments.length);
              for (const assignment of assignments) {
                const detail = await fetch('/api/draws/' + assignment.groupId, { headers });
                if (!detail.ok) throw new Error('Zuteilung für ' + assignment.groupName + ' konnte nicht geladen werden (HTTP ' + detail.status + ').');
                await detail.json();
                lines.push('✓ Zuteilungsdetails – ' + assignment.groupName);
              }
              result.textContent = lines.join('\n');
            } catch (error) {
              result.textContent = error.message;
            } finally {
              button.disabled = false;
            }
          });
        </script></body></html>
        """;
}
