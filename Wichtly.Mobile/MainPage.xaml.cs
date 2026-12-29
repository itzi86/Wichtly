namespace Wichtly.Mobile;

public partial class MainPage : ContentPage
{
    private readonly WichtlyApiClient api = new();
    private readonly Color ink = Color.FromArgb("#F4EFF9");
    private readonly Color purple = Color.FromArgb("#7136DC");
    private readonly Color surface = Color.FromArgb("#211E2A");
    private readonly Color raised = Color.FromArgb("#2A2635");
    private readonly Color border = Color.FromArgb("#393344");
    private readonly Color accent = Color.FromArgb("#BB91FF");
    private readonly Color muted = Color.FromArgb("#B7ADBF");
    private Entry? address;
    private Entry? email;
    private Entry? password;
    private Label? status;
    private bool busy;
    private Func<Task>? backAction;
    private NavigationItem? selectedTab;
    private Microsoft.Maui.Dispatching.IDispatcherTimer? chatTimer;
    private Guid? openChatId;
    private long lastChatMessage;
    private VerticalStackLayout? chatMessages;
    private bool refreshingChat;
    private bool hasChatGroups;
    private readonly NavigationItem OverviewTab, GroupsTab, DrawsTab, WishesTab, ProfileTab;

    public MainPage()
    {
        InitializeComponent();
        OverviewTab = CreateTab("Übersicht", "overview", ShowOverview, 0);
        GroupsTab = CreateTab("Gruppen", "groups", ShowGroups, 1);
        DrawsTab = CreateTab("Wichtel", "gift", ShowDraws, 2);
        WishesTab = CreateTab("Wünsche", "stars", ShowWishGroups, 3);
        ProfileTab = CreateTab("Profil", "person", ShowProfile, 4);
        Shell.SetNavBarIsVisible(this, false);
        ShowLogin();
    }

    private Label Text(string text, double size = 16, bool bold = false) => new()
    {
        Text = text, FontSize = size, TextColor = ink,
        FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None
    };

    private Entry Field(string placeholder, bool secret = false) => new()
    {
        Placeholder = placeholder, IsPassword = secret, TextColor = ink,
        PlaceholderColor = Color.FromArgb("#B7ADBF"), BackgroundColor = raised
    };

    private void ActionButton(string caption, Func<Task> action, VerticalStackLayout? container = null)
    {
        var button = new Button { Text = caption, BackgroundColor = purple, TextColor = Colors.White, CornerRadius = 12 };
        button.Clicked += async (_, _) => await Run(action);
        (container ?? PageContent).Children.Add(button);
    }

    private void StartPage(string title, string? eyebrow = null, string? subtitle = null, bool artwork = false,
        Func<Task>? back = null)
    {
        chatTimer?.Stop();
        chatTimer = null;
        openChatId = null;
        chatMessages = null;
        backAction = back;
        PageContent.Children.Clear();
        _ = PageScroll.ScrollToAsync(0, 0, false);
        if (NavigationBar.IsVisible)
        {
            var header = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
            var brand = new HorizontalStackLayout { Spacing = 8, VerticalOptions = LayoutOptions.Center };
            if (back is not null)
            {
                var backButton = new Button
                {
                    Text = "‹", FontSize = 26, WidthRequest = 44, HeightRequest = 44,
                    Padding = 0, BackgroundColor = Color.FromArgb("#372B49"),
                    TextColor = accent, CornerRadius = 12
                };
                SemanticProperties.SetDescription(backButton, "Zurück");
                backButton.Clicked += async (_, _) => await Run(back);
                brand.Children.Add(backButton);
            }
            brand.Children.Add(new Label
            {
                Text = "🎁  Wichtly", FontSize = 18, FontAttributes = FontAttributes.Bold,
                TextColor = ink, VerticalOptions = LayoutOptions.Center
            });
            header.Add(brand, 0, 0);
            var menu = new Button
            {
                Text = "☰  Menü", BackgroundColor = Color.FromArgb("#372B49"),
                TextColor = accent, CornerRadius = 12, Padding = new Thickness(14, 8)
            };
            SemanticProperties.SetDescription(menu, "Wichtly-Menü öffnen");
            menu.Clicked += async (_, _) => await Run(ShowMenu);
            header.Add(menu, 1, 0);
            PageContent.Children.Add(header);
        }
        else
        {
            PageContent.Children.Add(Text("🎁  Wichtly", 18, true));
        }
        if (eyebrow is null)
        {
            PageContent.Children.Add(Text(title, 30, true));
        }
        else
        {
            var hero = new VerticalStackLayout { Spacing = 8 };
            hero.Children.Add(new Label { Text = $"✦  {eyebrow}", FontSize = 11, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#FFAC70") });
            hero.Children.Add(Text(title, 28, true));
            if (subtitle is not null) hero.Children.Add(new Label { Text = subtitle, FontSize = 15, TextColor = muted });
            if (artwork)
            {
                var art = new Image { Source = "gnomes.png", Aspect = Aspect.AspectFill, HeightRequest = 155 };
                SemanticProperties.SetDescription(art, "Wichtel mit Geschenken im Winterwald");
                hero.Children.Add(new Border
                {
                    Stroke = border, StrokeThickness = 1,
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                    Content = art
                });
            }
            PageContent.Children.Add(new Border
            {
                Stroke = border, StrokeThickness = 1,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 20 },
                Background = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0), EndPoint = new Point(1, 1),
                    GradientStops = new GradientStopCollection
                    {
                        new(Color.FromArgb("#261E31"), 0),
                        new(surface, 0.6f),
                        new(Color.FromArgb("#30233A"), 1)
                    }
                },
                Padding = 18, Content = hero
            });
        }
        status = Text("", 14);
        status.TextColor = Color.FromArgb("#FF9BAA");
    }

    private void AddStatus() { if (status is not null) PageContent.Children.Add(status); }

    private async Task Run(Func<Task> action)
    {
        if (busy) return;
        busy = true;
        if (status is not null)
        {
            status.Text = "";
            status.TextColor = Color.FromArgb("#FF9BAA");
        }
        try { await action(); }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or System.Text.Json.JsonException)
        {
            if (status is not null)
                status.Text = ex is HttpRequestException or TaskCanceledException
                    ? "API nicht erreichbar. Bitte Adresse und Verbindung prüfen." : ex.Message;
        }
        finally { busy = false; }
    }

    private void ShowLogin()
    {
        NavigationBar.IsVisible = false;
        selectedTab = null;
        StartPage("Anmelden");
        PageContent.Children.Add(Text("Deine Wichtelrunden immer dabei."));
        address = Field("API-Adresse (HTTPS)");
#if DEBUG && ANDROID
        address.Text = "http://10.0.2.2:52639";
#endif
        email = Field("E-Mail");
        email.Keyboard = Keyboard.Email;
        password = Field("Passwort", true);
#if DEBUG
        email.Text = "stefan@itzinger.at";
        password.Text = "123User!";
#endif
        PageContent.Children.Add(Text("API-Adresse", 14, true));
        PageContent.Children.Add(address);
        PageContent.Children.Add(email);
        PageContent.Children.Add(password);
        ActionButton("Anmelden", async () =>
        {
            await api.LoginAsync(address?.Text ?? "", email?.Text ?? "", password?.Text ?? "");
            if (password is not null) password.Text = "";
            await ShowOverview();
        });
        AddStatus();
    }

    private void AddNavigationButtons()
    {
        AddStatus();
    }

    private async Task ShowMenu()
    {
        var choices = new List<string> { "Übersicht", "Meine Gruppen", "Mein Wichtel", "Meine Wünsche" };
        if (hasChatGroups) choices.Add("Wichtel-Chat");
        choices.AddRange(["Mein Profil", "Abmelden"]);
        var choice = await DisplayActionSheetAsync("Wichtly-Menü", "Schließen", null, choices.ToArray());
        switch (choice)
        {
            case "Übersicht": await ShowOverview(); break;
            case "Meine Gruppen": await ShowGroups(); break;
            case "Mein Wichtel": await ShowDraws(); break;
            case "Meine Wünsche": await ShowWishGroups(); break;
            case "Wichtel-Chat": await ShowChats(); break;
            case "Mein Profil": await ShowProfile(); break;
            case "Abmelden":
                if (await DisplayAlertAsync("Abmelden?", "Du kannst dich jederzeit wieder anmelden.", "Abmelden", "Abbrechen"))
                {
                    api.Logout();
                    ShowLogin();
                }
                break;
        }
    }

    private NavigationItem CreateTab(string label, string icon, Func<Task> action, int column)
    {
        var tab = new NavigationItem(label, icon, () => _ = Run(action));
        TabGrid.Add(tab, column, 0);
        return tab;
    }

    private void SelectTab(NavigationItem selected)
    {
        selectedTab = selected;
        NavigationBar.IsVisible = true;
        foreach (var tab in new[] { OverviewTab, GroupsTab, DrawsTab, WishesTab, ProfileTab })
        {
            tab.SetActive(tab == selected);
        }
    }

    private Entry ProfileField(string label, string? value, int maxLength)
    {
        PageContent.Children.Add(Text(label, 14, true));
        var field = Field(label);
        field.Text = value ?? "";
        field.MaxLength = maxLength;
        PageContent.Children.Add(field);
        return field;
    }

    private async Task ShowProfile()
    {
        var profile = await api.GetAsync<MobileProfile>("api/me");
        SelectTab(ProfileTab);
        StartPage("Mein Profil", "DEIN WICHTLY-KONTO", "Hier pflegst du deine persönlichen Angaben.", back: ShowOverview);
        PageContent.Children.Add(Text(profile.Email ?? "", 15));
        PageContent.Children.Add(Text("Persönliche Angaben", 20, true));
        var firstName = ProfileField("Vorname", profile.FirstName, 100);
        var lastName = ProfileField("Nachname", profile.LastName, 100);
        PageContent.Children.Add(Text("Adresse fürs Wichtelgeschenk", 20, true));
        var street = ProfileField("Straße und Hausnummer", profile.Street, 200);
        var postalCode = ProfileField("Postleitzahl", profile.PostalCode, 30);
        var city = ProfileField("Ort", profile.City, 100);
        var country = ProfileField("Land", profile.Country, 100);
        ActionButton("Änderungen speichern", async () =>
        {
            await api.PutAsync("api/me", new
            {
                FirstName = firstName.Text, LastName = lastName.Text, Street = street.Text,
                PostalCode = postalCode.Text, City = city.Text, Country = country.Text
            });
            if (status is not null)
            {
                status.TextColor = accent;
                status.Text = "Dein Profil wurde gespeichert.";
            }
        });
        AddStatus();
    }

    protected override bool OnBackButtonPressed()
    {
        if (backAction is not { } action) return base.OnBackButtonPressed();
        _ = Run(action);
        return true;
    }

    private VerticalStackLayout AddCard()
    {
        var content = new VerticalStackLayout { Spacing = 10 };
        PageContent.Children.Add(new Border
        {
            BackgroundColor = surface,
            Stroke = border,
            StrokeThickness = 1,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 18 },
            Padding = 18,
            Content = content
        });
        return content;
    }

    private void AddEmptyState(string title, string description)
    {
        var card = AddCard();
        card.Children.Add(new Label { Text = "✦", TextColor = accent, FontSize = 24 });
        card.Children.Add(Text(title, 19, true));
        card.Children.Add(new Label { Text = description, TextColor = muted, FontSize = 15 });
    }

    private async Task ShowOverview()
    {
        var groups = await api.GetAsync<List<MobileGroup>>("api/groups");
        hasChatGroups = groups.Any(g => g.ChatEnabled);
        var draws = await api.GetAsync<List<MobileDraw>>("api/draws");
        SelectTab(OverviewTab);
        StartPage("Schön, dass du da bist!", "DEINE WICHTLY-ÜBERSICHT",
            "Alles für deine Wichtelrunden – gesammelt an einem Ort.", true);
        var summary = AddCard();
        summary.Children.Add(Text("Deine Wichtelrunden", 20, true));
        summary.Children.Add(Text($"{groups.Count} Gruppen · {draws.Count} aktive Zuteilungen"));
        PageContent.Children.Add(Text("Womit möchtest du weitermachen?", 22, true));
        AddOverviewLink("Mein Wichtel", "Deine Zuteilungen entdecken", ShowDraws);
        AddOverviewLink("Meine Gruppen", "Runden und Einladungen ansehen", ShowGroups);
        AddOverviewLink("Meine Wünsche", "Geschenkideen je Gruppe pflegen", ShowWishGroups);
        if (hasChatGroups) AddOverviewLink("Wichtel-Chat", "Nachrichten öffnen", ShowChats);
        AddNavigationButtons();
    }

    private void AddOverviewLink(string title, string description, Func<Task> action)
    {
        var card = AddCard();
        card.Children.Add(Text(title, 20, true));
        card.Children.Add(Text(description, 14));
        card.Children.Add(new Label { Text = "Öffnen  ↗", TextColor = accent, FontSize = 14, FontAttributes = FontAttributes.Bold });
        var gesture = new TapGestureRecognizer();
        gesture.Tapped += async (_, _) => await Run(action);
        card.GestureRecognizers.Add(gesture);
    }

    private async Task ShowWishGroups()
    {
        var groups = await api.GetAsync<List<MobileGroup>>("api/groups");
        SelectTab(WishesTab);
        StartPage("Meine Wunschliste", "KLEINE IDEEN, GROSSE FREUDE",
            "Sammle Geschenkideen für jede deiner Wichtelrunden.", true);
        PageContent.Children.Add(Text("Wähle deine Wichtelrunde aus."));
        if (groups.Count == 0) PageContent.Children.Add(Text("Du bist noch in keiner Gruppe."));
        foreach (var group in groups)
        {
            var button = new Button { Text = "Wunschliste öffnen", BackgroundColor = purple, TextColor = Colors.White };
            button.Clicked += async (_, _) => await Run(() => ShowWishes(group));
            var card = AddCard();
            card.Children.Add(Text(group.Name, 20, true));
            card.Children.Add(button);
        }
        AddNavigationButtons();
    }

    private async Task ShowGroups()
    {
        var groups = await api.GetAsync<List<MobileGroup>>("api/groups");
        hasChatGroups = groups.Any(g => g.ChatEnabled);
        SelectTab(GroupsTab);
        StartPage("Meine Gruppen", "DEINE WICHTELRUNDE", "Hier findest du deine Runden und Auslosungen.");
        if (groups.Count == 0) AddEmptyState("Deine erste Wichtelrunde wartet", "Du bist noch in keiner Gruppe.");
        foreach (var group in groups)
        {
            var card = AddCard();
            card.Children.Add(Text(group.Name, 20, true));
            card.Children.Add(new Label
            {
                Text = $"♙  {group.MemberCount} Mitglieder     ·     {group.EndDate?.ToString("dd.MM.yyyy") ?? "Datum offen"}",
                TextColor = accent, FontSize = 14
            });
            var button = new Button { Text = "Wunschliste", BackgroundColor = purple, TextColor = Colors.White };
            button.Clicked += async (_, _) => await Run(() => ShowWishes(group));
            card.Children.Add(button);
        }
        AddNavigationButtons();
    }

    private async Task ShowWishes(MobileGroup group)
    {
        var wishes = await api.GetAsync<List<MobileWish>>($"api/groups/{group.Id}/wishes");
        Func<Task> returnTo = backAction ?? (selectedTab == GroupsTab ? ShowGroups : ShowWishGroups);
        SelectTab(WishesTab);
        StartPage("Wunschliste", "DEINE GESAMMELTEN IDEEN", group.Name, back: returnTo);
        if (wishes.Count == 0) AddEmptyState("Hier ist noch Platz für Ideen", "Trag deinen ersten Wunsch ein.");
        foreach (var wish in wishes)
        {
            var card = AddCard();
            card.Children.Add(Text(wish.Title, 18, true));
            if (wish.Link is not null) card.Children.Add(new Label { Text = wish.Link, TextColor = accent, FontSize = 14 });
            ActionButton("Wunsch löschen", async () =>
            {
                if (!await DisplayAlertAsync("Wunsch löschen?", wish.Title, "Löschen", "Abbrechen")) return;
                await api.DeleteAsync($"api/groups/{group.Id}/wishes/{wish.Id}");
                await ShowWishes(group);
            }, card);
        }
        var title = Field("Dein Wunsch");
        var link = Field("Produktlink (optional)");
        link.Keyboard = Keyboard.Url;
        PageContent.Children.Add(title);
        PageContent.Children.Add(link);
        ActionButton("Wunsch hinzufügen", async () =>
        {
            await api.PostAsync<MobileWish>($"api/groups/{group.Id}/wishes", new { title = title.Text, link = link.Text });
            await ShowWishes(group);
        });
        AddNavigationButtons();
    }

    private async Task ShowChats()
    {
        var chats = await api.GetAsync<List<MobileChat>>("api/chats");
        StartPage("Wichtel-Chat", "DEINE GESPRÄCHE", "Schreibt euch zum Geschenk. Dein Wichtel bleibt anonym.");
        PageContent.Children.Add(new Label { Text = "Administratoren können die Gespräche im Adminbereich einsehen.",
            TextColor = muted, FontSize = 13 });
        if (chats.Count == 0) AddEmptyState("Noch keine Gespräche", "Chats erscheinen nach der Auslosung.");
        foreach (var chat in chats)
        {
            var card = AddCard();
            card.Children.Add(Text(chat.GroupName, 20, true));
            card.Children.Add(Text(chat.IsGiver ? "An deine beschenkte Person" : "Von deinem Wichtel", 14));
            if (chat.HasUnread) card.Children.Add(new Label { Text = "Neue Nachrichten", TextColor = accent });
            ActionButton("Gespräch öffnen", () => ShowChat(chat), card);
        }
        AddNavigationButtons();
    }

    private async Task ShowChat(MobileChat chat)
    {
        var page = await api.GetAsync<MobileChatPage>($"api/chats/{chat.Id}");
        StartPage(chat.GroupName, "WICHTEL-CHAT",
            chat.IsGiver ? "Deine beschenkte Person" : "Dein anonymer Wichtel", back: ShowChats);
        openChatId = chat.Id;
        lastChatMessage = 0;
        chatMessages = AddCard();
        foreach (var line in page.Messages) AddChatLine(line);
        await api.PostAsync<object>($"api/chats/{chat.Id}/read", new { });
        if (page.Thread.CanSend)
        {
            var entry = new Editor { Placeholder = "Nachricht schreiben …", TextColor = ink,
                PlaceholderColor = muted, BackgroundColor = raised, MaxLength = 2000, HeightRequest = 90 };
            PageContent.Children.Add(entry);
            ActionButton("Senden", async () =>
            {
                if (string.IsNullOrWhiteSpace(entry.Text)) return;
                await api.PostAsync<object>($"api/chats/{chat.Id}/messages", new { body = entry.Text });
                entry.Text = "";
                await RefreshChat(chat.Id);
            });
        }
        else PageContent.Children.Add(Text("Dieses Gespräch ist geschlossen.", 14));
        AddStatus();
        chatTimer = Dispatcher.CreateTimer();
        chatTimer.Interval = TimeSpan.FromSeconds(10);
        chatTimer.Tick += async (_, _) => await RefreshChat(chat.Id);
        chatTimer.Start();
    }

    private void AddChatLine(MobileChatLine line)
    {
        if (chatMessages is null) return;
        var bubble = new VerticalStackLayout { Spacing = 3 };
        bubble.Children.Add(Text(line.Body, 15));
        bubble.Children.Add(new Label { Text = line.SentAtUtc.ToLocalTime().ToString("dd.MM. HH:mm"),
            TextColor = muted, FontSize = 11 });
        chatMessages.Children.Add(new Border { BackgroundColor = line.IsMine ? Color.FromArgb("#49306B") : raised,
            Stroke = border, StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
            Padding = 10, Content = bubble });
        lastChatMessage = Math.Max(lastChatMessage, line.Id);
    }

    private async Task RefreshChat(Guid id)
    {
        if (refreshingChat || openChatId != id) return;
        refreshingChat = true;
        try
        {
            var page = await api.GetAsync<MobileChatPage>($"api/chats/{id}");
            if (openChatId != id) return;
            var fresh = page.Messages.Where(m => m.Id > lastChatMessage).ToList();
            foreach (var line in fresh) AddChatLine(line);
            if (fresh.Count > 0) await api.PostAsync<object>($"api/chats/{id}/read", new { });
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or System.Text.Json.JsonException)
        {
            if (openChatId == id && status is not null) status.Text = "Chat konnte nicht aktualisiert werden.";
        }
        finally { refreshingChat = false; }
    }

    private async Task ShowDraws()
    {
        var draws = await api.GetAsync<List<MobileDraw>>("api/draws");
        SelectTab(DrawsTab);
        StartPage("Mein Wichtel", "DEINE AUSLOSUNGEN", "Deine persönlichen Zuteilungen auf einen Blick.");
        if (draws.Count == 0) AddEmptyState("Noch keine Zuteilung", "Hier erscheinen deine aktiven Auslosungen.");
        foreach (var draw in draws)
        {
            var card = AddCard();
            card.Children.Add(new Label { Text = "Gruppe", TextColor = muted, FontSize = 13 });
            card.Children.Add(Text(draw.GroupName, 20, true));
            ActionButton("Wichtel anzeigen", () => ShowDraw(draw.GroupId), card);
        }
        AddNavigationButtons();
    }

    private async Task ShowDraw(int groupId)
    {
        var draw = await api.GetAsync<MobileDrawDetail>($"api/draws/{groupId}");
        SelectTab(DrawsTab);
        StartPage(draw.GroupName, "DEINE ZUTEILUNG", "Du beschenkst diese Person.", back: ShowDraws);
        var recipient = AddCard();
        recipient.Children.Add(Text("Du beschenkst", 16));
        recipient.Children.Add(Text(draw.ReceiverName, 24, true));
        if (draw.ChatEnabled) ActionButton("Gespräch öffnen", async () =>
        {
            var chats = await api.GetAsync<List<MobileChat>>("api/chats");
            var chat = chats.FirstOrDefault(c => c.GroupId == groupId && c.IsGiver && c.CanSend);
            if (chat is not null) await ShowChat(chat);
        });
        PageContent.Children.Add(Text("Adresse fürs Wichtelgeschenk", 18, true));
        PageContent.Children.Add(Text(string.Join("\n", new[] { draw.Street, $"{draw.PostalCode} {draw.City}".Trim(), draw.Country }
            .Where(s => !string.IsNullOrWhiteSpace(s)))));
        PageContent.Children.Add(Text("Wünsche", 18, true));
        if (draw.Wishes.Count == 0) PageContent.Children.Add(Text("Keine Wünsche eingetragen."));
        foreach (var wish in draw.Wishes)
            PageContent.Children.Add(Text(wish.Link is null ? wish.Title : $"{wish.Title}\n{wish.Link}"));
        AddNavigationButtons();
    }
}
