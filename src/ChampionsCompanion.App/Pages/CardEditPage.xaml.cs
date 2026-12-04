using ChampionsCompanion.App.Views;
using ChampionsCompanion.Core.Model;
using Microsoft.Win32;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using NumberBox = Wpf.Ui.Controls.NumberBox;

namespace ChampionsCompanion.App.Pages;

/// <summary>C.3 Card editor. Edits a working copy; Save writes it through ICardDao.Update.</summary>
public partial class CardEditPage : Page
{
    private bool _isNew;
    private static readonly string[] CostOptions =
        ["None", "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "X"];

    private static readonly Regex CodePattern = new(@"^\d{5}[a-z]?$", RegexOptions.IgnoreCase);

    private readonly IReadOnlyList<Pack> _packs = AppServices.Packs.GetAll();
    private readonly IReadOnlyList<Hero> _heroes = AppServices.Heroes.GetAll();
    private readonly IReadOnlyList<Aspect> _aspects = AppServices.Lookups.GetAspects();
    private readonly IReadOnlyList<CardType> _types = AppServices.Lookups.GetCardTypes();

    private Card? _card;
    private IReadOnlyList<Deck> _decks = [];
    private bool _loading = true;
    private bool _dirty;
    private string? _imagePath;
    private string? _pickedFile;

    public CardEditPage()
    {
        InitializeComponent();

        foreach (var pack in _packs) ComboBoxPack.Items.Add(pack);
        foreach (var type in _types) ComboBoxType.Items.Add(type);
        foreach (var aspect in _aspects) ComboBoxAspect.Items.Add(aspect);
        foreach (var cost in CostOptions) ComboBoxCost.Items.Add(cost);

        AddHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler(OnUserInput));
        AddHandler(Selector.SelectionChangedEvent, new SelectionChangedEventHandler(OnUserInput));
        AddHandler(ToggleButton.CheckedEvent, new RoutedEventHandler(OnUserInput));
        AddHandler(ToggleButton.UncheckedEvent, new RoutedEventHandler(OnUserInput));
    }

    private Pack? SelectedPack => ComboBoxPack.SelectedItem as Pack;
    private CardType? SelectedType => ComboBoxType.SelectedItem as CardType;
    private Aspect? SelectedAspect => ComboBoxAspect.SelectedItem as Aspect;
    private Hero? SelectedHero => ComboBoxHero.SelectedItem as Hero;

    private int? SelectedCost => ComboBoxCost.SelectedItem switch
    {
        "X" => Card.CostX,
        string s when int.TryParse(s, out var n) => n,
        _ => null
    };

    /// <summary>Reads the text, because NumberBox.Value can lag behind while the user types.</summary>
    private static int? Int(NumberBox box) =>
        int.TryParse(box.Text, out var n) ? n : null;

    private static int? Positive(NumberBox box) =>
        Int(box) is int n && n > 0 ? n : null;

    private static string? NullIfEmpty(string? s) =>
        string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private void Page_Loaded(object sender, RoutedEventArgs e)
    {
        if (_card != null) return;

        var card = MainWindow.EditingCard;
        MainWindow.EditingCard = null;

        _isNew = card is null;
        _card = card ?? NewCard();
        DataContext = _card;
        _decks = _isNew ? [] : AppServices.Decks.GetByCard(_card.Id);

        LoadFields(_card);
        ApplyMode();
        ShowDeckWarning();

        _dirty = false;
        Refresh();
    }

    private Card NewCard() => new()
    {
        PackId = _packs.FirstOrDefault()?.Id ?? 0,
        TypeId = _types.FirstOrDefault()?.Id ?? 0,
        AspectId = _aspects.FirstOrDefault(a => a.Code == Aspect.Basic)?.Id ?? 0,
        DeckLimit = 3,
        Quantity = 1,
        IsUserCreated = true
    };

    private void ApplyMode()
    {
        TextTitle.Text = _isNew ? "Create card" : "Edit card";
        TextCardRef.Visibility = _isNew ? Visibility.Collapsed : Visibility.Visible;

        TextBoxCode.IsReadOnly = !_isNew;
        TextCodeHint.Content = _isNew
            ? "Unique. 5 digits + optional letter. Cannot change after saving"
            : "Read-only after creation";

        ButtonDelete.Visibility = _isNew ? Visibility.Collapsed : Visibility.Visible;
    }

    private void LoadFields(Card card)
    {
        _loading = true;

        TextBoxName.Text = card.Title;
        TextBoxSubtitle.Text = card.Subtitle ?? "";
        TextBoxCode.Text = card.Code;
        ComboBoxPack.SelectedItem = _packs.FirstOrDefault(p => p.Id == card.PackId);
        ComboBoxType.SelectedItem = _types.FirstOrDefault(t => t.Id == card.TypeId);
        ComboBoxAspect.SelectedItem = _aspects.FirstOrDefault(a => a.Id == card.AspectId);
        ConfigureHeroCombo(_heroes.FirstOrDefault(h => h.Id == card.HeroId));

        ComboBoxCost.SelectedItem = card.Cost switch
        {
            null => "None",
            Card.CostX => "X",
            var c => c.ToString()
        };
        NumberBoxEnergy.Value = card.ResourceEnergy ?? 0;
        NumberBoxPhysical.Value = card.ResourcePhysical ?? 0;
        NumberBoxMental.Value = card.ResourceMental ?? 0;
        NumberBoxWild.Value = card.ResourceWild ?? 0;

        NumberBoxAttack.Value = card.Attack;
        NumberBoxAttackCost.Value = card.AttackCost;
        NumberBoxThwart.Value = card.Thwart;
        NumberBoxThwartCost.Value = card.ThwartCost;
        NumberBoxHealth.Value = card.Health;

        ToggleUnique.IsChecked = card.IsUnique;
        NumberBoxDeckLimit.Value = card.EffectiveDeckLimit;

        TextBoxTraits.Text = card.Traits ?? "";
        TextBoxText.Text = card.Text ?? "";
        TextBoxFlavor.Text = card.Flavor ?? "";

        _imagePath = card.ImagePath;
        _pickedFile = null;
        UpdateImageLabel();

        ButtonDelete.IsEnabled = card.IsUserCreated;
        ButtonDelete.ToolTip = card.IsUserCreated ? null : "Only cards created in this app can be deleted";

        _loading = false;
    }

    private void ShowDeckWarning()
    {
        if (_decks.Count == 0)
        {
            WarningBox.Visibility = Visibility.Collapsed;
            return;
        }

        var plural = _decks.Count == 1 ? "" : "s";
        TextWarning.Inlines.Clear();
        TextWarning.Inlines.Add(new Run($"This card is used in {_decks.Count} deck{plural} ")
        {
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White
        });
        TextWarning.Inlines.Add(new Run(
            $"({string.Join(", ", _decks.Select(d => d.Name))}). " +
            "Changing its aspect or lowering its deck limit can make them incomplete."));
        WarningBox.Visibility = Visibility.Visible;
    }

    /// <summary>The hero list only applies to the Hero aspect; other aspects show a disabled placeholder.</summary>
    private void ConfigureHeroCombo(Hero? selected)
    {
        var wasLoading = _loading;
        _loading = true;

        ComboBoxHero.Items.Clear();
        if (SelectedAspect?.Code == Aspect.Hero)
        {
            ComboBoxHero.IsEnabled = true;
            foreach (var hero in _heroes) ComboBoxHero.Items.Add(hero);
            ComboBoxHero.SelectedItem = selected;
        }
        else
        {
            ComboBoxHero.IsEnabled = false;
            ComboBoxHero.Items.Add("Only for Hero aspect");
            ComboBoxHero.SelectedIndex = 0;
        }

        _loading = wasLoading;
    }

    private void OnUserInput(object sender, RoutedEventArgs e)
    {
        if (_loading || _card == null) return;

        _dirty = true;
        if (ReferenceEquals(e.OriginalSource, ComboBoxAspect))
            ConfigureHeroCombo(null);

        Refresh();
    }

    /// <summary>Shows or hides sections, validates, rebuilds the preview and updates the Save button.</summary>
    private void Refresh()
    {
        if (_card == null) return;

        var isAlly = SelectedType?.Code == CardType.Ally;
        var unique = ToggleUnique.IsChecked == true;

        _loading = true;
        SectionAllyStats.Visibility = isAlly ? Visibility.Visible : Visibility.Collapsed;
        if (unique) NumberBoxDeckLimit.Value = 1;
        NumberBoxDeckLimit.IsEnabled = !unique;
        TextDeckLimitHint.Visibility = unique ? Visibility.Visible : Visibility.Collapsed;
        _loading = false;

        var errors = Validate(isAlly);

        PreviewPanel.DataContext = BuildDraft();
        TextErrorCount.Text = errors switch
        {
            0 => "",
            1 => "1 error to fix before saving",
            _ => $"{errors} errors to fix before saving"
        };
        ButtonSave.IsEnabled = (_dirty || _isNew) && errors == 0;
    }

    private int Validate(bool isAlly)
    {
        var errors = 0;

        void Check(Control control, bool invalid)
        {
            if (invalid)
            {
                control.BorderBrush = (Brush)FindResource("ErrorTextBrush");
                errors++;
            }
            else
            {
                control.ClearValue(Control.BorderBrushProperty);
            }
        }

        var aspect = SelectedAspect;
        var type = SelectedType;

        // Code: only editable (and checked) in create mode. "" = invalid without a message.
        var code = TextBoxCode.Text.Trim();
        string? codeError = !_isNew ? null
            : code.Length == 0 ? ""
            : !CodePattern.IsMatch(code) ? "Use 5 digits and an optional letter, for example \"01100\" or \"01100a\"."
            : AppServices.Cards.GetByCode(code) != null ? "Another card already uses this code."
            : null;
        Check(TextBoxCode, codeError != null);
        TextCodeError.Text = codeError ?? "";
        PanelCodeError.Visibility = string.IsNullOrEmpty(codeError) ? Visibility.Collapsed : Visibility.Visible;

        Check(TextBoxName, string.IsNullOrWhiteSpace(TextBoxName.Text));
        Check(ComboBoxPack, SelectedPack == null);
        Check(ComboBoxType, type == null);
        Check(ComboBoxAspect, aspect == null);
        Check(ComboBoxHero, aspect?.Code == Aspect.Hero && SelectedHero == null);
        Check(ComboBoxCost, SelectedCost == null && type?.Code != CardType.Resource);

        Check(NumberBoxAttack, isAlly && Int(NumberBoxAttack) is null);
        Check(NumberBoxThwart, isAlly && Int(NumberBoxThwart) is null);
        Check(NumberBoxHealth, isAlly && Int(NumberBoxHealth) is null);

        Check(NumberBoxDeckLimit, Int(NumberBoxDeckLimit) is not (>= 1 and <= 3));

        var traits = TextBoxTraits.Text.Trim();
        var badTraits = traits.Length > 0 && !traits.EndsWith('.');
        Check(TextBoxTraits, badTraits);
        TextTraitsError.Visibility = badTraits ? Visibility.Visible : Visibility.Collapsed;

        return errors;
    }

    private static int PositionFromCode(string code) =>
    code.Length >= 5 && int.TryParse(code.AsSpan(2, 3), out var n) ? n : 0;

    /// <summary>A copy of the card built from the controls. The preview binds to it; Save sends it to the DAO.</summary>
    private Card BuildDraft()
    {
        var isAlly = SelectedType?.Code == CardType.Ally;
        var hero = SelectedAspect?.Code == Aspect.Hero ? SelectedHero : null;
        var code = _isNew ? TextBoxCode.Text.Trim() : _card!.Code;

        return new Card
        {
            Id = _card!.Id,
            Code = code,
            Position = _isNew ? PositionFromCode(code) : _card.Position,
            Quantity = _card.Quantity,
            IsUserCreated = _card.IsUserCreated,

            Title = TextBoxName.Text.Trim(),
            Subtitle = NullIfEmpty(TextBoxSubtitle.Text),

            Pack = SelectedPack!,
            PackId = SelectedPack?.Id ?? 0,
            Type = SelectedType!,
            TypeId = SelectedType?.Id ?? 0,
            Aspect = SelectedAspect!,
            AspectId = SelectedAspect?.Id ?? 0,
            Hero = hero,
            HeroId = hero?.Id,

            Cost = SelectedCost,
            ResourceEnergy = Positive(NumberBoxEnergy),
            ResourcePhysical = Positive(NumberBoxPhysical),
            ResourceMental = Positive(NumberBoxMental),
            ResourceWild = Positive(NumberBoxWild),

            Attack = isAlly ? Int(NumberBoxAttack) : null,
            AttackCost = isAlly ? Int(NumberBoxAttackCost) : null,
            Thwart = isAlly ? Int(NumberBoxThwart) : null,
            ThwartCost = isAlly ? Int(NumberBoxThwartCost) : null,
            Health = isAlly ? Int(NumberBoxHealth) : null,

            IsUnique = ToggleUnique.IsChecked == true,
            DeckLimit = Int(NumberBoxDeckLimit),

            Traits = NullIfEmpty(TextBoxTraits.Text),
            Text = NullIfEmpty(TextBoxText.Text),
            Flavor = NullIfEmpty(TextBoxFlavor.Text),

            ImagePath = _imagePath
        };
    }

    // ---- Image ----

    private void ButtonChooseImage_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Choose card image",
            Filter = "Images (*.png;*.jpg;*.jpeg;*.webp)|*.png;*.jpg;*.jpeg;*.webp"
        };
        if (dialog.ShowDialog() != true) return;

        _pickedFile = dialog.FileName;
        _imagePath = dialog.FileName;
        _dirty = true;
        UpdateImageLabel();
        Refresh();
    }

    private void ButtonRemoveImage_Click(object sender, RoutedEventArgs e)
    {
        _pickedFile = null;
        _imagePath = null;
        _dirty = true;
        UpdateImageLabel();
        Refresh();
    }

    private void UpdateImageLabel() =>
        TextImageFile.Text = string.IsNullOrEmpty(_imagePath)
            ? "No image"
            : $"Current file: {_imagePath}";

    /// <summary>Phase 1: copies the file to %LocalAppData%/ChampionsCompanion/Images/Cards/{code}.{ext}.</summary>
    private static string CopyImage(string source, string code)
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ChampionsCompanion", "Images", "Cards");
        Directory.CreateDirectory(folder);

        var target = Path.Combine(folder, code + Path.GetExtension(source).ToLowerInvariant());
        if (!string.Equals(Path.GetFullPath(source), Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase))
            File.Copy(source, target, overwrite: true);
        return target;
    }

    // ---- Buttons ----

    private void ButtonBack_Click(object sender, RoutedEventArgs e)
    {
        if (!_dirty)
        {
            GoBack();
            return;
        }

        var name = TextBoxName.Text.Trim();
        var (title, message) = _isNew
            ? ("Save this card?",
               name.Length == 0
                   ? "You started a new card. If you leave now, it is lost."
                   : $"You started a new card, \"{name}\". If you leave now, it is lost.")
            : ("Save your changes?",
               $"You changed \"{_card?.Title}\". If you leave now, those changes are lost.");

        var choice = ConfirmDialog.Show(Window.GetWindow(this), title, message,
            [new("Save", DialogButtonStyle.Accent), new("Don't save"), new("Cancel")]);

        switch (choice)
        {
            case 0 when TrySave():
                GoBack();
                break;
            case 1:
                _dirty = false;
                GoBack();
                break;
        }
    }

    private void ButtonSave_Click(object sender, RoutedEventArgs e)
    {
        if (TrySave()) GoBack();
    }

    /// <summary>Saves the card. Returns false (and tells the user why) when it can't.</summary>
    private bool TrySave()
    {
        if (_card == null) return false;

        var owner = Window.GetWindow(this);
        if (!ButtonSave.IsEnabled)
        {
            ConfirmDialog.Show(owner, "Can't save yet", "Fix the errors marked in red first.",
                [new("OK", DialogButtonStyle.Accent)]);
            return false;
        }

        var draft = BuildDraft();
        try
        {
            // Copy the image first: a failure here leaves the store untouched.
            if (_pickedFile != null)
                draft.ImagePath = CopyImage(_pickedFile, draft.Code);

            if (_isNew) AppServices.Cards.Add(draft);
            else AppServices.Cards.Update(draft);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ConfirmDialog.Show(owner, "Could not save the image", ex.Message,
                [new("OK", DialogButtonStyle.Accent)]);
            return false;
        }

        _dirty = false;
        return true;
    }

    private void ButtonDelete_Click(object sender, RoutedEventArgs e)
    {
        if (_isNew || _card is not { IsUserCreated: true } card) return;

        var owner = Window.GetWindow(this);

        if (_decks.Count > 0)
        {
            // C.4: a card that decks use can't be deleted.
            var uses = _decks.Select(d =>
            {
                var copies = d.Slots.Where(s => s.CardId == card.Id).Sum(s => s.Quantity);
                return $"{d.Name} ({copies} {(copies == 1 ? "copy" : "copies")})";
            });

            ConfirmDialog.Show(owner,
                $"\"{card.Title}\" can't be deleted",
                "It is used in these decks. Remove it from them first.",
                [new("OK", DialogButtonStyle.Accent)],
                uses);
            return;
        }

        var choice = ConfirmDialog.Show(owner,
            $"Delete \"{card.Title}\"?",
            "This card isn't in any deck. Deleting it can't be undone.",
            [new("Delete", DialogButtonStyle.Danger), new("Cancel")]);
        if (choice != 0) return;

        AppServices.Cards.Delete(card.Id);
        _dirty = false;
        GoBack();
    }

    private void GoBack()
    {
        if (Window.GetWindow(this) is MainWindow main)
            main.Navigate(typeof(CardsPage));
    }

    private void NumberBox_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is not NumberBox box) return;

        box.ApplyTemplate();
        foreach (var name in new[] { "PART_InlineIncrementButton", "PART_InlineDecrementButton" })
        {
            if (box.Template.FindName(name, box) is not RepeatButton button) continue;

            // Local values beat the template's own setters. Tune these numbers to taste.
            button.MinWidth = 0;
            button.Width = 22;
            button.Height = 22;
            button.Padding = new Thickness(0);
        }
    }
}