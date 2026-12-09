using System.Globalization;
using PKHeX.Core;

namespace PKHeX.Android;

public partial class MainPage : ContentPage
{
    private SaveFile? _save;
    private byte[]? _originalBytes;
    private string _sourceName = "partida.sav";
    private int _box;
    private int _slot = -1;
    private PKM? _selected;
    private string _editorTab = "General";

    private static readonly Color Surface = Color.FromArgb("#1C2934");
    private static readonly Color Surface2 = Color.FromArgb("#263641");
    private static readonly Color Ink = Color.FromArgb("#EDF4F7");
    private static readonly Color Muted = Color.FromArgb("#A5B5C0");
    private static readonly Color Accent = Color.FromArgb("#54C7C0");

    public MainPage()
    {
        InitializeComponent();
        ShowPage("Inicio");
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
#if ANDROID
        var window = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window;
        if (window is not null)
        {
#pragma warning disable CA1422 // Android 35+ uses the same color values to draw the system bars edge-to-edge.
            window.SetStatusBarColor(global::Android.Graphics.Color.ParseColor("#101820"));
            window.SetNavigationBarColor(global::Android.Graphics.Color.ParseColor("#101820"));
#pragma warning restore CA1422
            if (OperatingSystem.IsAndroidVersionAtLeast(30))
                window.InsetsController?.SetSystemBarsAppearance(0, (int)(global::Android.Views.WindowInsetsControllerAppearance.LightStatusBars | global::Android.Views.WindowInsetsControllerAppearance.LightNavigationBars));
        }
#endif
    }

    private async void OpenClicked(object? sender, EventArgs e)
    {
        try
        {
            var file = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Seleccionar partida Pokémon" });
            if (file is null) return;
            await using var stream = await file.OpenReadAsync();
            using var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer);
            var bytes = buffer.ToArray();
            if (!SaveUtil.TryGetSaveFile(new Memory<byte>(bytes.ToArray()), out var loaded, file.FileName))
            {
                await DisplayAlertAsync("Archivo incompatible", "PKHeX.Core no reconoce este archivo como una partida compatible.", "Cerrar");
                return;
            }
            _save = loaded;
            _originalBytes = bytes;
            _sourceName = file.FileName;
            _box = Math.Clamp(_save.CurrentBox, 0, Math.Max(0, _save.BoxCount - 1));
            _slot = -1;
            _selected = null;
            SaveSummary.Text = $"{GameInfo.GetVersionName(_save.Version)} · Gen {_save.Generation} · {_save.BoxCount} cajas";
            SaveButton.IsEnabled = true;
            ShowPage("Cajas");
        }
        catch (Exception ex) { await DisplayAlertAsync("No se pudo abrir", ex.Message, "Cerrar"); }
    }

    private async void SaveClicked(object? sender, EventArgs e) => await SaveAsAsync(false);

    private async Task SaveAsAsync(bool backup)
    {
        if (_save is null) return;
        try
        {
            var content = backup ? _originalBytes! : _save.Write().ToArray();
            var name = backup ? $"{Path.GetFileNameWithoutExtension(_sourceName)}.backup{Path.GetExtension(_sourceName)}" : $"{Path.GetFileNameWithoutExtension(_sourceName)}_edited{Path.GetExtension(_sourceName)}";
            var result = await SafFileSaver.SaveAsync(name, content);
            if (result is null) return;
            await DisplayAlertAsync(backup ? "Copia exportada" : "Partida exportada", result, "Aceptar");
        }
        catch (Exception ex) { await DisplayAlertAsync("Error al guardar", ex.Message, "Cerrar"); }
    }

    private void HomeClicked(object? sender, EventArgs e) => ShowPage("Inicio");
    private void BoxesClicked(object? sender, EventArgs e) => ShowPage("Cajas");
    private void EditorClicked(object? sender, EventArgs e) => ShowPage("Editor");
    private void ToolsClicked(object? sender, EventArgs e) => ShowPage("Herramientas");
    private void SettingsClicked(object? sender, EventArgs e) => ShowPage("Ajustes");

    private void ShowPage(string page)
    {
        PageHost.Content = page switch
        {
            "Inicio" => BuildHome(), "Cajas" => BuildBoxes(), "Editor" => BuildEditor(),
            "Herramientas" => BuildTools(), _ => BuildSettings(),
        };
    }

    private View BuildHome()
    {
        var layout = PageLayout();
        layout.Add(Card(new VerticalStackLayout
        {
            Spacing = 10,
            Children =
            {
                Label("Partida", 13, Muted),
                Label(_save is null ? "Todavía no has abierto una partida" : $"{GameInfo.GetVersionName(_save.Version)} · Generación {_save.Generation}", 19, Ink, true),
                Label(_save is null ? "Selecciona un archivo compatible para ver sus cajas y editar Pokémon." : $"Entrenador: {_save.OT} · ID {_save.DisplayTID:000000}", 14, Muted),
                ActionButton(_save is null ? "Abrir partida" : "Volver a las cajas", Accent, _save is null ? OpenClicked : BoxesClicked)
            }
        }));
        if (_save is not null)
            layout.Add(Card(new VerticalStackLayout { Spacing = 7, Children = { Label("Resumen", 17, Ink, true), Label($"{_save.BoxCount} cajas · {_save.BoxSlotCount} espacios por caja\n{_save.SlotCount} espacios de almacenamiento · Gen {_save.Generation}", 14, Muted) } }));
        return new ScrollView { Content = layout };
    }

    private View BuildBoxes()
    {
        if (_save is null) return EmptyState("Cajas", "Abre una partida compatible para mostrar el almacenamiento real.", OpenClicked);
        var layout = PageLayout();
        var nav = new Grid { ColumnDefinitions = new ColumnDefinitionCollection { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) }, ColumnSpacing = 10 };
        nav.Add(ActionButton("‹", Surface2, (_, _) => ChangeBox(-1)), 0);
        nav.Add(Label($"Caja {_box + 1} / {_save.BoxCount}", 17, Ink, true, TextAlignment.Center), 1);
        nav.Add(ActionButton("›", Surface2, (_, _) => ChangeBox(1)), 2);
        layout.Add(Card(nav));
        layout.Add(new CollectionView
        {
            ItemsSource = Enumerable.Range(0, _save.BoxSlotCount).ToArray(),
            ItemsLayout = new GridItemsLayout(5, ItemsLayoutOrientation.Vertical) { HorizontalItemSpacing = 7, VerticalItemSpacing = 7 },
            SelectionMode = SelectionMode.None,
            ItemTemplate = new DataTemplate(() =>
            {
                var shell = new Border { BackgroundColor = Surface2, Stroke = Color.FromArgb("#425563"), StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 }, Padding = 3, HeightRequest = 68 };
                var stack = new VerticalStackLayout { Spacing = 0, HorizontalOptions = LayoutOptions.Fill, VerticalOptions = LayoutOptions.Fill };
                var sprite = new Image { HeightRequest = 43, WidthRequest = 47, Aspect = Aspect.AspectFit };
                var name = new Label { FontSize = 8, TextColor = Muted, HorizontalTextAlignment = TextAlignment.Center, LineBreakMode = LineBreakMode.TailTruncation };
                stack.Add(sprite); stack.Add(name); shell.Content = stack;
                shell.BindingContextChanged += (_, _) =>
                {
                    if (shell.BindingContext is not int index || _save is null) return;
                    var pk = _save.GetBoxSlotAtIndex(_box, index);
                    name.Text = pk.Species == 0 ? "" : DisplayName(pk);
                    sprite.Source = pk.Species == 0 ? null : SpriteFor(pk.Species, pk.Form);
                    shell.Stroke = index == _slot ? Accent : Color.FromArgb("#425563");
                    shell.BackgroundColor = index == _slot ? Color.FromArgb("#28414A") : Surface2;
                    var tap = new TapGestureRecognizer(); tap.Tapped += (_, _) => SelectSlot(index);
                    shell.GestureRecognizers.Clear(); shell.GestureRecognizers.Add(tap);
                };
                return shell;
            })
        });
        if (_selected is not null)
            layout.Add(Card(new HorizontalStackLayout { Spacing = 10, Children = { Label(DisplayName(_selected), 16, Ink, true), Label($"Nv. {_selected.CurrentLevel} · {_selected.Nature}", 13, Muted) } }));
        return layout;
    }

    private View BuildEditor()
    {
        if (_save is null || _selected is null) return EmptyState("Editor", "Elige un Pokémon de una caja para abrir sus campos editables.", BoxesClicked);
        var layout = PageLayout();
        layout.Add(Card(new VerticalStackLayout { Spacing = 3, Children = { Label(DisplayName(_selected), 20, Ink, true), Label($"{GameInfo.GetVersionName(_save.Version)} · Gen {_save.Generation} · Caja {_box + 1}, espacio {_slot + 1}", 12, Muted) } }));
        var tabs = new HorizontalStackLayout { Spacing = 5 };
        var tabScroll = new ScrollView { Orientation = ScrollOrientation.Horizontal, Content = tabs };
        foreach (var tab in new[] { "General", "Encuentro", "Estadísticas", "Movimientos", "Cosmética", "EO/Misc" })
            tabs.Children.Add(ActionButton(tab, tab == _editorTab ? Accent : Surface2, (_, _) => { _editorTab = tab; ShowPage("Editor"); }, tab == _editorTab ? Color.FromArgb("#0C171D") : Ink, 12));
        layout.Add(tabScroll);
        var fields = new VerticalStackLayout { Spacing = 11 };
        switch (_editorTab)
        {
            case "General": BuildGeneralFields(fields); break;
            case "Estadísticas": BuildStatFields(fields); break;
            case "Movimientos": BuildMoveFields(fields); break;
            case "EO/Misc": BuildMiscFields(fields); break;
            default: fields.Add(Label("Esta pestaña muestra información de lectura en esta vista previa. Sus campos todavía no se editan.", 14, Muted)); break;
        }
        layout.Add(Card(fields));
        layout.Add(ActionButton("Aplicar a la caja", Accent, async (_, _) =>
        {
            if (_save is null || _selected is null || _slot < 0) return;
            _save.SetBoxSlotAtIndex(_selected, _box, _slot, EntityImportSettings.Verbatim);
            await DisplayAlertAsync("Cambios aplicados", "El Pokémon se actualizó en la sesión. Exporta la partida para crear un archivo guardado.", "Aceptar");
            ShowPage("Cajas");
        }));
        return new ScrollView { Content = layout };
    }

    private void BuildGeneralFields(VerticalStackLayout fields)
    {
        var pk = _selected!;
        var max = Math.Max(1, Math.Min((int)pk.MaxSpeciesID, GameInfo.Strings.specieslist.Length - 1));
        fields.Add(FieldLabel("Especie"));
        var species = Picker(Enumerable.Range(0, max + 1).Select(i => $"{i:0000}  {GameInfo.Strings.specieslist[i]}").ToArray(), pk.Species);
        species.SelectedIndexChanged += (_, _) => { if (species.SelectedIndex >= 0) { pk.Species = (ushort)species.SelectedIndex; if (!pk.IsNicknamed) pk.Nickname = GameInfo.Strings.specieslist[pk.Species]; } };
        fields.Add(species);
        fields.Add(FieldLabel("Apodo")); fields.Add(TextField(pk.Nickname, value => { pk.Nickname = value; pk.IsNicknamed = value != GameInfo.Strings.specieslist[pk.Species]; }));
        fields.Add(FieldLabel("Nivel")); fields.Add(NumberField(pk.CurrentLevel, 1, 100, value => pk.CurrentLevel = (byte)value));
        fields.Add(FieldLabel("Naturaleza"));
        var naturePicker = Picker(GameInfo.Strings.Natures.ToArray(), (int)pk.Nature);
        naturePicker.SelectedIndexChanged += (_, _) => { if (naturePicker.SelectedIndex >= 0) pk.Nature = (Nature)naturePicker.SelectedIndex; };
        fields.Add(naturePicker);
        fields.Add(FieldLabel("Habilidad (ID)")); fields.Add(NumberField(pk.Ability, 0, pk.MaxAbilityID, value => pk.Ability = value));
        fields.Add(FieldLabel("Objeto (ID)")); fields.Add(NumberField(pk.HeldItem, 0, pk.MaxItemID, value => pk.HeldItem = value));
        fields.Add(FieldLabel("Género"));
        var gender = Picker(new[] { "♂", "♀", "Sin género" }, pk.Gender);
        gender.SelectedIndexChanged += (_, _) => { if (gender.SelectedIndex >= 0) pk.Gender = (byte)gender.SelectedIndex; };
        fields.Add(gender);
        fields.Add(FieldLabel("Idioma (ID)")); fields.Add(NumberField(pk.Language, 1, 10, value => pk.Language = value));
    }

    private void BuildStatFields(VerticalStackLayout fields)
    {
        var pk = _selected!;
        foreach (var stat in new[] { "HP", "Ataque", "Defensa", "Velocidad", "At. Esp.", "Def. Esp." })
        {
            var (iv, ev, setIv, setEv) = stat switch
            {
                "HP" => (pk.IV_HP, pk.EV_HP, (Action<int>)(v => pk.IV_HP = v), (Action<int>)(v => pk.EV_HP = v)),
                "Ataque" => (pk.IV_ATK, pk.EV_ATK, (Action<int>)(v => pk.IV_ATK = v), (Action<int>)(v => pk.EV_ATK = v)),
                "Defensa" => (pk.IV_DEF, pk.EV_DEF, (Action<int>)(v => pk.IV_DEF = v), (Action<int>)(v => pk.EV_DEF = v)),
                "Velocidad" => (pk.IV_SPE, pk.EV_SPE, (Action<int>)(v => pk.IV_SPE = v), (Action<int>)(v => pk.EV_SPE = v)),
                "At. Esp." => (pk.IV_SPA, pk.EV_SPA, (Action<int>)(v => pk.IV_SPA = v), (Action<int>)(v => pk.EV_SPA = v)),
                _ => (pk.IV_SPD, pk.EV_SPD, (Action<int>)(v => pk.IV_SPD = v), (Action<int>)(v => pk.EV_SPD = v)),
            };
            fields.Add(new Label { Text = stat, TextColor = Ink, FontAttributes = FontAttributes.Bold });
            var values = new Grid { ColumnDefinitions = new ColumnDefinitionCollection { new(GridLength.Star), new(GridLength.Star) }, ColumnSpacing = 8 };
            values.Add(NumberField(iv, 0, 31, setIv), 0, 0);
            values.Add(NumberField(ev, 0, 252, setEv), 1, 0);
            fields.Add(values);
        }
        fields.Add(Label($"IV total {pk.IVTotal}/186 · EV total {pk.EVTotal}/510.", 12, Muted));
    }

    private void BuildMoveFields(VerticalStackLayout fields)
    {
        var pk = _selected!;
        for (var i = 0; i < 4; i++)
        {
            var slot = i;
            fields.Add(FieldLabel($"Movimiento {i + 1} (ID)"));
            fields.Add(NumberField(new[] { pk.Move1, pk.Move2, pk.Move3, pk.Move4 }[i], 0, pk.MaxMoveID, value =>
            {
                switch (slot) { case 0: pk.Move1 = (ushort)value; break; case 1: pk.Move2 = (ushort)value; break; case 2: pk.Move3 = (ushort)value; break; default: pk.Move4 = (ushort)value; break; }
            }));
        }
    }

    private void BuildMiscFields(VerticalStackLayout fields)
    {
        var pk = _selected!;
        fields.Add(FieldLabel("Entrenador original")); fields.Add(TextField(pk.OriginalTrainerName, value => pk.OriginalTrainerName = value));
        fields.Add(FieldLabel("TID")); fields.Add(NumberField(pk.TID16, 0, ushort.MaxValue, value => pk.TID16 = (ushort)value));
        fields.Add(FieldLabel("SID")); fields.Add(NumberField(pk.SID16, 0, ushort.MaxValue, value => pk.SID16 = (ushort)value));
        fields.Add(FieldLabel("PID")); fields.Add(Label($"{pk.PID:X8}", 14, Muted));
    }

    private View BuildTools()
    {
        var layout = PageLayout(Label("Herramientas", 22, Ink, true));
        layout.Add(ActionButton("Validar Pokémon seleccionado", Accent, async (_, _) =>
        {
            if (_selected is null) { await DisplayAlertAsync("Sin selección", "Selecciona un Pokémon en una caja.", "Cerrar"); return; }
            await DisplayAlertAsync("Validación básica", _selected.Valid ? "La estructura y su checksum son válidos. Esto no sustituye un análisis completo de legalidad." : "El Pokémon tiene un checksum o una estructura no válida.", "Aceptar");
        }));
        layout.Add(ActionButton("Crear copia de respaldo original", Surface2, async (_, _) =>
        {
            if (_originalBytes is null) { await DisplayAlertAsync("Sin partida", "Abre una partida antes de crear una copia.", "Cerrar"); return; }
            await SaveAsAsync(true);
        }));
        layout.Add(Label("La validación de legalidad completa y la Pokédex aún no están incluidas en esta vista previa.", 13, Muted));
        return new ScrollView { Content = layout };
    }

    private View BuildSettings() => new ScrollView { Content = PageLayout(Label("Ajustes", 22, Ink, true), Card(Label("PKHeX Android · 0.1.0 Preview 1\nMotor de edición: PKHeX.Core\nTema oscuro · Interfaz en español", 14, Muted))) };

    private View EmptyState(string title, string message, EventHandler action)
    {
        var layout = PageLayout(Card(new VerticalStackLayout { Spacing = 10, Children = { Label(title, 22, Ink, true), Label(message, 14, Muted), ActionButton("Abrir partida", Accent, action) } }));
        return new ScrollView { Content = layout };
    }

    private void SelectSlot(int index)
    {
        if (_save is null) return;
        _slot = index;
        var existing = _save.GetBoxSlotAtIndex(_box, index);
        _selected = existing.Species == 0 ? _save.BlankPKM : existing.Clone();
        ShowPage("Cajas");
    }

    private void ChangeBox(int delta)
    {
        if (_save is null || _save.BoxCount == 0) return;
        _box = (_box + delta + _save.BoxCount) % _save.BoxCount;
        _slot = -1; _selected = null; ShowPage("Cajas");
    }

    private static string DisplayName(PKM pk) => pk.Species < GameInfo.Strings.specieslist.Length ? GameInfo.Strings.specieslist[pk.Species] : $"N.º {pk.Species}";
    private static readonly Dictionary<string, ImageSource> SpriteCache = new(StringComparer.Ordinal);
    private static HashSet<string>? _spriteNames;
    private static ImageSource SpriteFor(ushort species, byte form)
    {
        var name = $"a_{species}{(form == 0 ? "" : $"-{form}")}.png";
        var context = global::Android.App.Application.Context;
        var assets = context.Assets ?? throw new InvalidOperationException("Android no expuso el paquete de sprites.");
        _spriteNames ??= new HashSet<string>(assets.List("sprites") ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
        var spriteNames = _spriteNames ?? throw new InvalidOperationException("No se pudieron indexar los sprites.");
        if (!spriteNames.Contains(name)) name = $"a_{species}.png";
        if (!SpriteCache.TryGetValue(name, out var source) || source is null)
        {
            var assetPath = $"sprites/{name}";
            source = ImageSource.FromStream(() => assets.Open(assetPath)) ?? throw new InvalidOperationException($"No se pudo cargar el sprite {name}.");
            SpriteCache[name] = source;
        }
        return source;
    }
    private static VerticalStackLayout PageLayout(params View[] children)
    {
        var layout = new VerticalStackLayout { Spacing = 12, Padding = new Thickness(0, 2, 0, 12) };
        foreach (var child in children) layout.Add(child);
        return layout;
    }
    private static Border Card(View content) => new() { Content = content, BackgroundColor = Surface, Stroke = Color.FromArgb("#334653"), StrokeThickness = 1, StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 18 }, Padding = 14 };
    private static Label Label(string text, double size, Color color, bool bold = false, TextAlignment alignment = TextAlignment.Start) => new() { Text = text, FontSize = size, TextColor = color, FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None, HorizontalTextAlignment = alignment, VerticalTextAlignment = TextAlignment.Center };
    private static Label FieldLabel(string text) => Label(text, 12, Muted, true);
    private static Button ActionButton(string text, Color background, EventHandler clicked, Color? textColor = null, double fontSize = 14)
    {
        var button = new Button { Text = text, BackgroundColor = background, TextColor = textColor ?? Ink, FontSize = fontSize, CornerRadius = 12, Padding = new Thickness(12, 8), MinimumHeightRequest = 42, HorizontalOptions = LayoutOptions.Fill };
        button.Clicked += clicked; return button;
    }
    private static Picker Picker(IList<string> items, int selected) => new() { ItemsSource = items.ToArray(), SelectedIndex = selected >= 0 && selected < items.Count ? selected : 0, TextColor = Ink, BackgroundColor = Surface2, MinimumHeightRequest = 46 };
    private static Entry TextField(string text, Action<string> changed) => MakeEntry(text, Keyboard.Text, changed);
    private static Entry NumberField(int value, int min, int max, Action<int> changed) => MakeEntry(value.ToString(CultureInfo.InvariantCulture), Keyboard.Numeric, text => { if (int.TryParse(text, out var parsed)) changed(Math.Clamp(parsed, min, max)); });
    private static Entry MakeEntry(string text, Keyboard keyboard, Action<string> changed)
    {
        var entry = new Entry { Text = text, Keyboard = keyboard, TextColor = Ink, BackgroundColor = Surface2, PlaceholderColor = Muted, MinimumHeightRequest = 44 };
        entry.TextChanged += (_, args) => changed(args.NewTextValue ?? string.Empty); return entry;
    }
}
