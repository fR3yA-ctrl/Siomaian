using System;

using System.Linq;

using Godot;

using Siomaian.Core;

using Siomaian.Controllers;


namespace Siomaian.Views;

/// <summary>
/// Main behind-the-counter service view.
/// Three fixed counter slots can each hold an independent customer order.
/// Game rules remain in Siomaian.Core; this view currently provides the
/// playable interaction shell for implementing the real service systems.
/// </summary>
public partial class MainView : Node2D
{

    [Export]
    public bool UseCoreGameplay { get; set; } = true;

    private Label _controlsHint = null!;

    private bool _coreMode;

    private GameController? _game;
    private enum SlotState
    {
        Empty,
        Arriving,
        WaitingToOrder,
        Ordering,
        WaitingForFood,
        Leaving,
    }

    private bool _isHoldingSoy;

    // The mouse button holding the soy bottle; releasing it stops the refill.
    private MouseButton _soyButton = MouseButton.Left;

    // Ingredient picked up with the left button during service. It goes on a
    // plate when the button is released over a boat, or over the same
    // station (a plain click, which uses the selected order's plate).
    private Ingredient? _dragIngredient;

    // Temporary ingredient sprites: the one under the cursor while dragging
    // and those flying between stations and boats. Cosmetic only.
    private readonly IngredientFlights _flights = new();
    private readonly System.Collections.Generic.List<FloatingIngredient> _floating = new();

    private Button _openStallButton = null!;

    // Open Stall and Shop, either side of the dark gate in the street
    // behind. A container sizes each button to the theme's real minimum
    // size, rather than a hand-set one, so they never overlap.
    private HBoxContainer _prepButtons = null!;

    private Button _shopButton = null!;

    private ShopPanel _shopPanel = null!;

    private DayEndPanel _dayEndPanel = null!;

    private MainMenuPanel _mainMenu = null!;

    private HowToPlayPanel _howToPlay = null!;

    private PausePanel _pausePanel = null!;

    // Where How to Play returns to when it closes.
    private enum HowToPlayReturn
    {
        MainMenu,
        Pause,
        StartDay,
    }

    private HowToPlayReturn _howToPlayReturn;

    // Set by Restart Game: the reloaded scene skips the menu and starts a
    // new game straight away. Static, so it survives the scene reload.
    private static bool s_startNewGameOnLoad;

    // Core customers sent towards the stall today; every other one (the
    // 1st, 3rd and 5th) is a regular, until all three have come by.
    private int _coreSpawnsToday;

    // True once the end-of-day panel has been shown for the current Close.
    private bool _dayEndShown;

    private string _coreStatus =
        "Prepare your stall before opening.";

    private enum OrderKind
    {
        Soy,
        Calamansi,
        SoyAndChili,
    }

    private readonly record struct OrderTicket(OrderKind Kind, int SiomaiCount, string Description);

    private sealed class ServiceSlot
    {
        /// <summary>
        /// The core plate in this slot's paper boat. It belongs to the slot,
        /// not the customer: if a customer leaves unserved, the plate keeps its
        /// contents so they can be reused, put back or thrown away. A served
        /// plate is replaced with a new empty one.
        /// </summary>
        public Plate CorePlate { get; set; } = new Plate();

        public ServiceSlot(int index, Vector2 position)
        {
            Index = index;
            Position = position;
            State = SlotState.Empty;
        }

        public int Index { get; }

        public Vector2 Position { get; }

        // Existing visual customer.
        public CustomerView? Customer { get; set; }

        public SlotState State { get; set; }

        // Existing legacy order.
        public OrderTicket? RequestedOrder { get; set; }

        // Actual core customer.
        public Customer? CoreCustomer { get; set; }

        // Has this customer entered the core queue?
        public bool IsRegistered { get; set; }
    }


    // Layout, in pixels of the 480x270 game screen. Customer positions are
    // their FEET (bottom centre of the sprite). At the counter a customer is
    // drawn at 2x (64x96): head at y 48, lower body hidden behind the counter.
    private const float BackY = 106f;             // pavement lane customers arrive along
    private const float CounterY = 144f;          // feet of customers standing at the counter
    private const float ArrivalX = 540f;
    private const float DepartureExitX = -60f;
    private const float DepartureY = 126f;        // lane customers leave along, in front of the arrivals
    private const float CounterBackTopY = 116f;   // counter customers are hidden below this line
    private const int SlotCount = StallView.SlotCount;

    private const float FarScale = 1f;
    private const float NearScale = 2f;
    private const float OrderRevealDuration = 0.7f;
    private const float PreparationDuration = 4f;

    // Click the siomai tray to prepare; click the boat with the food to serve.
    private static readonly Rect2 PrepZone = StallView.TrayRect;

    [Export] public Texture2D CustomerTexture { get; set; } = null!;

    private readonly ServiceSlot[] _slots =
    {
        new ServiceSlot(0, new Vector2(140f, CounterY)),
        new ServiceSlot(1, new Vector2(240f, CounterY)),
        new ServiceSlot(2, new Vector2(340f, CounterY)),
    };
    private readonly RandomNumberGenerator _rng = new();

    private Node2D _people = null!;
    private StallView _stall = null!;
    private Label _hud = null!;
    private Label _interactionStatus = null!;
    private Label _orderLabel = null!;
    private Label _prepLabel = null!;

    private bool _autoRefill = true;
    private bool _isHovering;
    private float _orderingTimer;
    private float _preparationTimer;
    private float _coreSpawnTimer;

    // Set once Restart is pressed: the scene is about to reload, so nothing
    // else may update, spawn or change the old game.
    private bool _restarting;
    private int _served;
    private int _leftAngry;
    private int? _orderingSlotIndex;
    private int? _preparingSlotIndex;
    private int? _selectedSlotIndex;
    private int? _preparedSlotIndex;
    private OrderTicket? _preparedOrder;

    public static float DepthScale(float feetY)
    {
        float closeness = Mathf.Clamp((feetY - BackY) / (CounterY - BackY), 0f, 1f);
        return Mathf.Lerp(FarScale, NearScale, closeness);
    }

    
    private void OnCorePhaseChanged(DayPhase phase)
    {
        if (_game == null)
            return;

        switch (phase)
        {
            case DayPhase.Prep:
                _coreStatus =
                    "Prepare your stall before opening.";

                break;

            case DayPhase.Open:
                _coreStatus =
                    "The stall is now open!";

                break;

            case DayPhase.Close:

            _game.Stall.RefillTask.StopRefilling();

            _isHoldingSoy = false;

            _coreStatus = _game.DayManager.Result switch
            {
                GameResult.LostReputation =>
                    "Game over: Reputation depleted.",

                GameResult.LostRent =>
                    "Game over: Unable to pay rent.",

                GameResult.Won =>
                    "You completed the week!",

                _ => "The stall is now closed."
            };

            break;
                
        }
    }

    
    public override void _Ready()
    {
        _people = GetNode<Node2D>("People");
        _stall = GetNode<StallView>("Stall");
        _hud = GetNode<Label>("Hud");
        _interactionStatus = GetNode<Label>("InteractionStatus");
        _orderLabel = GetNode<Label>("OrderLabel");
        _prepLabel = GetNode<Label>("PrepLabel");
        _controlsHint = GetNode<Label>("ControlsHint");

        _rng.Randomize();

        // Store the gameplay mode for this session.
        _coreMode = UseCoreGameplay;

        if (_coreMode)
        {
            // A fresh game sits behind the main menu; nothing runs until
            // the menu closes, because the tree is paused.
            _game = new GameController();

            _game.DayManager.PhaseChanged +=
                OnCorePhaseChanged;

            // UpdateCoreHud sets the controls hint for each phase.
            CreateOpenStallButton();

            CreateShopAndDayEndPanels();

            CreateMenuPanels();

            // Show the real (empty) stations from the first frame, never
            // the decorative full ones.
            UpdateCoreStall();

            UpdateCoreHud();

            if (s_startNewGameOnLoad)
            {
                s_startNewGameOnLoad = false;
                StartNewGame();
            }
            else
            {
                ShowMainMenu();
            }

            return;
        }

        FillEmptySlots(force: true);
        UpdateHud();
        UpdateInteractionHud();
    }



    
    
    public override void _Process(double delta)
    {
        if (_coreMode)
        {
            if (_game != null && !_restarting)
            {
                var stall = _game.Stall;

                // Stop refilling once the button holding the bottle is
                // up, even if its release event went elsewhere.
                if (_isHoldingSoy &&
                    (!Input.IsMouseButtonPressed(_soyButton) ||
                    !stall.CanPrepare))
                {
                    StopSoyRefill();
                }

                // Update the core first.
                _game.Update((float)delta);

                // Stage 4A: synchronize customers.
                DetectCoreDepartures();

                UpdateCoreArrivals();

                UpdateCoreSpawning((float)delta);

                UpdateIngredientMotion((float)delta);

                UpdateCoreStall();

                // Show the day's results once the core has closed. Done
                // here, after the update, rather than in PhaseChanged.
                if (_game.DayManager.CurrentPhase == DayPhase.Close &&
                    !_dayEndShown)
                {
                    ShowDayEnd();
                }

                // Existing refill completion feedback.
                if (_isHoldingSoy &&
                    !stall.RefillTask.IsRefilling)
                {
                    _isHoldingSoy = false;

                    if (stall.SoySauce.IsFull)
                    {
                        _coreStatus =
                            "Soy sauce is ready!";
                    }
                    else if (
                        stall.Inventory.GetQuantity(
                            "SoySauce") == 0)
                    {
                        _coreStatus =
                            "No soy sauce reserves remaining.";
                    }
                    else
                    {
                        _coreStatus =
                            "Soy sauce refill stopped.";
                    }
                }

                UpdateCoreHud();

                UpdateCoreHoverCursor();
            }

            return;
        }

        // Original legacy gameplay.
        float dt = (float)delta;

        UpdateArrivals();

        UpdateOrderAndPreparation(dt);

        UpdateHoverCursor();

        if (_autoRefill)
            FillEmptySlots(force: false);

        UpdateStall();
    }




    public override void _UnhandledInput(InputEvent @event)
    {

        if (_coreMode)
        {
            if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
            {
                GetViewport().SetInputAsHandled();
                PauseGame();
                return;
            }

            HandleCoreInput(@event);

            return;
        }

        if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
        {
            var click = (InputEventMouseButton)MakeInputLocal(@event);

            if (CanPrepareAt(click.Position))
                BeginPreparation();
            else if (CanServeAt(click.Position))
                TryServePreparedOrder();
            else
            {
                int slotIndex = FindCustomerAt(click.Position);
                if (slotIndex >= 0)
                    HandleCustomerClick(slotIndex);
            }

            return;
        }

        if (@event is not InputEventKey { Pressed: true, Echo: false } key)
            return;

        switch (key.Keycode)
        {
            case Key.N:
                SpawnIntoFirstEmptySlot();
                break;
            case Key.A:
                _autoRefill = !_autoRefill;
                UpdateHud();
                break;
            case Key.Space:
                BeginPreparation();
                break;
            case Key.Enter:
                TryServePreparedOrder();
                break;
        }
    }

    
    
    /// <summary>
    /// Core-mode mouse controls.
    /// Steamer, in Prep and Open, with either button: steam when empty, show
    /// the time left while cooking, move a cooked batch to the serving tray,
    /// or throw a burnt batch away.
    /// Prep: left- or right-click a station to prepare it (hold on the soy bottle).
    /// Open:
    ///   Left-click a customer: take their order, or select it.
    ///   Left-click (or drag from) the serving tray, calamansi bin, soy bottle
    ///   or chili jar: add one to the selected plate (or the boat dropped on).
    ///   Left-click a boat: serve that plate to its customer.
    ///   Right-click a station: replenish it (hold on the soy bottle).
    ///   Right-click a boat: put the last condiment, then siomai, back.
    ///   Shift+right-click a boat: throw the whole plate away.
    ///   Shift+right-click the serving tray: throw away its next siomai.
    /// </summary>
    private void HandleCoreInput(InputEvent @event)
    {
        if (_game == null || _restarting)
            return;

        if (@event is not InputEventMouseButton mouse ||
            mouse.ButtonIndex is not (MouseButton.Left or MouseButton.Right))
        {
            return;
        }

        // StallView coordinates, used for stations and boats.
        Vector2 point = _stall.GetLocalMousePosition();

        if (!mouse.Pressed)
        {
            if (mouse.ButtonIndex == _soyButton)
                StopSoyRefill();

            if (mouse.ButtonIndex == MouseButton.Left)
                FinishIngredientDrag(point);

            return;
        }

        bool left = mouse.ButtonIndex == MouseButton.Left;

        if (_game.DayManager.CanServeCustomers)
        {
            HandleServiceClick(point, mouse.ButtonIndex, left, mouse.ShiftPressed);
            return;
        }

        // Prevent station interactions outside Prep and Open.
        if (!_game.Stall.CanPrepare)
            return;

        // Prep: either button prepares a station.
        HandleStationPrep(point, mouse.ButtonIndex);
    }


    /// <summary>A press during service (Open).</summary>
    private void HandleServiceClick(
        Vector2 point,
        MouseButton button,
        bool left,
        bool shift)
    {
        CancelIngredientDrag();

        if (left)
        {
            int customerSlot = FindCustomerAt(GetGlobalMousePosition());

            if (customerSlot >= 0)
            {
                HandleCoreCustomerClick(customerSlot);
                return;
            }
        }

        int boatSlot = BoatAt(point);

        if (boatSlot >= 0)
        {
            ServiceSlot slot = _slots[boatSlot];

            if (left)
                ServeCoreSlot(slot);
            else if (shift)
                DiscardCorePlate(slot);
            else
                ReturnFromCorePlate(slot);

            return;
        }

        // The steamer does the same with either button: steam, show the
        // time left, move a cooked batch to the tray or throw a burnt one away.
        if (((Rect2)StallView.SteamerRect).HasPoint(point))
        {
            HandleSteamerClick();
            return;
        }

        Ingredient? ingredient = IngredientAt(point);

        if (left)
        {
            // Applied on release: over a boat, or over the same station.
            _dragIngredient = ingredient;

            if (ingredient is Ingredient picked)
                PickUpIngredient(picked, point);

            return;
        }

        if (shift && ingredient == Ingredient.Siomai)
        {
            DiscardTraySiomai();
            return;
        }

        HandleStationPrep(point, button);
    }


    /// <summary>
    /// Prepares the station under the point: slices calamansi, starts a soy
    /// refill held by <paramref name="button"/>, or works the steamer.
    /// </summary>
    private void HandleStationPrep(Vector2 point, MouseButton button)
    {
        if (_game == null)
            return;

        var stall = _game.Stall;

        // Calamansi station.
        if (((Rect2)StallView.CalamansiBinRect).HasPoint(point))
        {
            int before = stall.Calamansi.Quantity;

            stall.PerformPrepTask(stall.SliceTask);

            _coreStatus = stall.Calamansi.Quantity > before
                ? "Calamansi sliced!"
                : "Calamansi bowl full or no raw stock.";

            return;
        }

        // Soy sauce station.
        if (((Rect2)StallView.SoyBottleRect).HasPoint(point))
        {
            stall.PerformPrepTask(stall.RefillTask);

            _isHoldingSoy = stall.RefillTask.IsRefilling;

            if (_isHoldingSoy)
                _soyButton = button;

            _coreStatus = _isHoldingSoy
                ? "Refilling soy sauce..."
                : "Soy sauce container full.";

            return;
        }

        // Steamer station.
        if (((Rect2)StallView.SteamerRect).HasPoint(point))
        {
            HandleSteamerClick();

            return;
        }
    }


    // Open Stall ends 6 px left of the gate, Shop starts 6 px right of it.
    private const float OpenStallWidth = 104f;
    private const float PrepButtonsLeft = 205f - 6f - OpenStallWidth;
    private const int PrepButtonsGap = 6 + 70 + 6;

    private void CreateOpenStallButton()
    {
        // On the pale college wall: below the windows (end at y 58), above
        // the pavement (y 96), Open Stall left of the gate (x 205-275) and
        // Shop right of it. The container ignores the mouse, so customers
        // standing behind it during service can still be clicked; only the
        // buttons catch clicks.
        _prepButtons = new HBoxContainer
        {
            Position = new Vector2(PrepButtonsLeft, 64),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _prepButtons.AddThemeConstantOverride("separation", PrepButtonsGap);
        AddChild(_prepButtons);

        _openStallButton = new Button
        {
            Text = "Open Stall",

            CustomMinimumSize = new Vector2(OpenStallWidth, 0),

            Disabled = true,

            FocusMode = Control.FocusModeEnum.None
        };

        _openStallButton.AddThemeFontSizeOverride(
            "font_size", 10);

        _openStallButton.Pressed += OnOpenStallPressed;

        _prepButtons.AddChild(_openStallButton);
    }


    
        
    private void OnOpenStallPressed()
    {
        if (_game == null)
            return;

        StopSoyRefill();

        // Never open with the supplier still on screen.
        _shopPanel.Close();

        if (!_game.DayManager.OpenStall())
        {
            _coreStatus =
                "Finish preparing your supplies first.";
        }

        UpdateCoreHud();
    }


    // ------------------------------------- supplier, day end and new days

    private void CreateShopAndDayEndPanels()
    {
        _shopButton = new Button
        {
            Text = "Shop",
            CustomMinimumSize = new Vector2(64, 0),
            FocusMode = Control.FocusModeEnum.None,
        };
        _shopButton.AddThemeFontSizeOverride("font_size", 9);
        _shopButton.Pressed += OnShopPressed;
        _prepButtons.AddChild(_shopButton);

        // Added last so they draw over everything, buttons included.
        _shopPanel = new ShopPanel();
        AddChild(_shopPanel);

        _dayEndPanel = new DayEndPanel();
        _dayEndPanel.NextDayPressed += OnNextDayPressed;
        _dayEndPanel.RestartPressed += OnRestartPressed;
        _dayEndPanel.MainMenuPressed += ReturnToMainMenu;
        AddChild(_dayEndPanel);
    }

    private bool IsPanelOpen =>
        _shopPanel.Visible || _dayEndPanel.Visible ||
        _mainMenu.Visible || _howToPlay.Visible || _pausePanel.Visible;

    private void OnShopPressed()
    {
        if (_game == null || !_game.Stall.CanPurchaseSupplies)
            return;

        StopSoyRefill();
        ClearIngredientMotion();

        _shopPanel.Open(_game.Stall);
    }

    /// <summary>The core has closed: show the day's results (or the ending).</summary>
    private void ShowDayEnd()
    {
        if (_game == null)
            return;

        _dayEndShown = true;

        StopSoyRefill();
        ClearIngredientMotion();
        _shopPanel.Close();

        // The end-of-day checkpoint: written once per closed day.
        bool saved = SaveStore.Save(_game.CreateCheckpoint());

        _dayEndPanel.ShowSummary(
            _game.DayManager,
            _game.Stall,
            DayName(_game.DayManager.CurrentDay),
            _game.Regulars,
            saved);
    }

    private void OnNextDayPressed()
    {
        if (_game == null || _restarting)
            return;

        // The core moves to the next day's Prep, or refuses.
        if (!_game.DayManager.NextDay())
        {
            _coreStatus = "The next day can't start.";
            return;
        }

        // View clean-up, after the core has moved on.
        ResetCoreServiceView();

        _dayEndShown = false;
        _dayEndPanel.Hide();

        UpdateCoreStall();
        UpdateCoreHud();
    }

    /// <summary>
    /// Starts a fresh game by reloading the scene, so no controller,
    /// customer view or event subscription from the old game survives.
    /// </summary>
    private void OnRestartPressed() => ReloadScene(startNewGame: true);

    /// <summary>
    /// Leaves the current game for the main menu (from the pause menu, after
    /// confirming, or from the ending). The same reload as Restart, without
    /// starting a game: the new scene shows the menu. Nothing is saved or
    /// deleted, so Continue loads the last end-of-day autosave.
    /// </summary>
    private void ReturnToMainMenu() => ReloadScene(startNewGame: false);

    private void ReloadScene(bool startNewGame)
    {
        // The reload happens at the end of the frame; a second press before
        // then must not reload again.
        if (_restarting)
            return;

        _restarting = true;

        StopSoyRefill();
        ClearIngredientMotion();

        // Restart starts a new game straight away; otherwise the menu shows.
        s_startNewGameOnLoad = startNewGame;

        // Pausing belongs to the tree, not the scene: never reload paused.
        GetTree().Paused = false;

        Input.SetDefaultCursorShape(Input.CursorShape.Arrow);
        GetTree().ReloadCurrentScene();
    }

    /// <summary>
    /// Clears every customer, slot, plate and interaction left from the
    /// previous day. Called after a successful DayManager.NextDay.
    /// </summary>
    private void ResetCoreServiceView()
    {
        // Every customer view goes, including those still walking away.
        foreach (Node child in _people.GetChildren())
            child.QueueFree();

        foreach (ServiceSlot slot in _slots)
        {
            slot.Customer = null;
            slot.CoreCustomer = null;
            slot.IsRegistered = false;
            slot.RequestedOrder = null;
            slot.State = SlotState.Empty;

            // NextDay already emptied unserved plates; each slot starts
            // the new day with a fresh one.
            slot.CorePlate = new Plate();
        }

        _selectedSlotIndex = null;
        _orderingSlotIndex = null;
        _preparingSlotIndex = null;
        _preparedSlotIndex = null;
        _preparedOrder = null;

        ClearIngredientMotion();
        _coreSpawnTimer = 0f;
        _coreSpawnsToday = 0;

        // NextDay's ResetPreparation already stopped the core refill.
        _isHoldingSoy = false;

        _isHovering = false;
        Input.SetDefaultCursorShape(Input.CursorShape.Arrow);
    }

    // ------------------------------------- main menu, tutorial and pause

    private void CreateMenuPanels()
    {
        // Added after the other panels, so they draw on top.
        _mainMenu = new MainMenuPanel();
        _mainMenu.NewGamePressed += OnNewGamePressed;
        _mainMenu.ContinuePressed += OnContinuePressed;
        _mainMenu.HowToPlayPressed += () => OpenHowToPlay(HowToPlayReturn.MainMenu);
        AddChild(_mainMenu);

        _pausePanel = new PausePanel();
        _pausePanel.ResumePressed += ResumeGame;
        _pausePanel.HowToPlayPressed += () => OpenHowToPlay(HowToPlayReturn.Pause);
        _pausePanel.MainMenuPressed += ReturnToMainMenu;
        AddChild(_pausePanel);

        _howToPlay = new HowToPlayPanel();
        _howToPlay.Closed += OnHowToPlayClosed;
        AddChild(_howToPlay);
    }

    /// <summary>
    /// Freezes the game: MainView, the customers and every core timer stop,
    /// because they only run from _Process. Panels set to always process
    /// keep working.
    /// </summary>
    private void FreezeGame()
    {
        StopSoyRefill();
        ClearIngredientMotion();

        _isHovering = false;
        Input.SetDefaultCursorShape(Input.CursorShape.Arrow);

        GetTree().Paused = true;
    }

    private void ShowMainMenu(string? note = null)
    {
        FreezeGame();
        _mainMenu.Open(SaveStore.LoadResumable(), note);
    }

    /// <summary>
    /// New Game from the menu. When it replaces a game that could have been
    /// continued (the player confirmed), that save is removed first, so
    /// Continue can't bring the old week back.
    /// </summary>
    private void OnNewGamePressed(bool replacesSave)
    {
        if (replacesSave && !SaveStore.Delete())
        {
            // Still start over: this game's first end-of-day save replaces it.
            GD.PushWarning("[Save] Starting a new game; the old save stays until the first day ends.");
        }

        StartNewGame();
    }

    /// <summary>A fresh game on Monday, with the tutorial first.</summary>
    private void StartNewGame()
    {
        StartGame(new GameController());
        OpenHowToPlay(HowToPlayReturn.StartDay, tutorial: true);
    }

    private void OnContinuePressed()
    {
        // Read again: the file may have changed since the menu opened.
        GameCheckpoint? checkpoint = SaveStore.LoadResumable();

        if (checkpoint == null)
        {
            ShowMainMenu("The saved game could not be loaded.");
            return;
        }

        StartGame(GameController.Resume(checkpoint));

        _coreStatus =
            $"Welcome back! {DayName(_game!.DayManager.CurrentDay)}: " +
            "prepare your stall before opening.";

        UpdateCoreHud();
        ResumeGame();
    }

    /// <summary>Switches the view to another game and clears everything from the old one.</summary>
    private void StartGame(GameController game)
    {
        if (_game != null)
            _game.DayManager.PhaseChanged -= OnCorePhaseChanged;

        _game = game;
        _game.DayManager.PhaseChanged += OnCorePhaseChanged;

        ResetCoreServiceView();

        _dayEndShown = false;
        _dayEndPanel.Hide();
        _shopPanel.Close();
        _mainMenu.Hide();

        _coreStatus = "Prepare your stall before opening.";

        UpdateCoreStall();
        UpdateCoreHud();
    }

    private void OpenHowToPlay(HowToPlayReturn returnTo, bool tutorial = false)
    {
        FreezeGame();

        _howToPlayReturn = returnTo;
        _mainMenu.Hide();
        _pausePanel.Hide();
        _howToPlay.Open(tutorial);
    }

    private void OnHowToPlayClosed()
    {
        switch (_howToPlayReturn)
        {
            case HowToPlayReturn.MainMenu:
                ShowMainMenu();
                break;

            case HowToPlayReturn.Pause:
                _pausePanel.Open(SaveStore.LoadResumable());
                break;

            default:
                ResumeGame();
                break;
        }
    }

    /// <summary>Escape: pause during Prep or service, when no panel is open.</summary>
    private void PauseGame()
    {
        if (_game == null ||
            _restarting ||
            IsPanelOpen ||
            _game.DayManager.IsGameOver ||
            _game.DayManager.CurrentPhase == DayPhase.Close)
        {
            return;
        }

        FreezeGame();
        _pausePanel.Open(SaveStore.LoadResumable());
    }

    private void ResumeGame()
    {
        _pausePanel.Hide();
        GetTree().Paused = false;
    }

    private static string DayName(int day) => day switch
    {
        1 => "Monday",
        2 => "Tuesday",
        3 => "Wednesday",
        4 => "Thursday",
        5 => "Friday",
        _ => "Unknown"
    };





    private void StopSoyRefill()
    {
        if (_game == null || !_isHoldingSoy)
            return;

        _game.Stall.RefillTask.StopRefilling();

        _isHoldingSoy = false;

        _coreStatus = "Soy sauce refill stopped.";
    }



    private void HandleSteamerClick()
    {
        if (_game == null)
            return;

        var stall = _game.Stall;
        var steamer = stall.Steamer;

        // Empty: start a batch.
        if (steamer.PieceCount == 0)
        {
            stall.PerformPrepTask(stall.SteamTask);

            _coreStatus = steamer.PieceCount > 0
                ? $"Steaming {steamer.PieceCount} siomai..."
                : "No raw siomai available.";

            return;
        }

        switch (steamer.State)
        {
            // Burnt: throw the batch away.
            case CookingState.Overcooked:
                if (stall.DiscardOvercookedSiomai())
                    _coreStatus = "Threw away the burnt siomai.";
                return;

            // Ready: move as many as fit into the serving tray.
            case CookingState.Cooked:
            {
                int inSteamer = steamer.PieceCount;
                int inTray = stall.TraySiomaiCount;

                int moved = stall.TransferCookedSiomaiToTray();

                FlySteamerBatchToTray(inSteamer, inTray, moved);

                if (moved == 0)
                {
                    _coreStatus = stall.IsTrayFull
                        ? $"The serving tray is full ({Stall.TrayCapacity}/{Stall.TrayCapacity}). Serve some siomai first."
                        : "The siomai can't be moved right now.";
                }
                else if (steamer.PieceCount > 0)
                {
                    _coreStatus =
                        $"Moved {moved} siomai. The tray is full; " +
                        $"{steamer.PieceCount} stay in the steamer.";
                }
                else
                {
                    _coreStatus =
                        $"Moved {moved} siomai to the serving tray " +
                        $"({stall.TraySiomaiCount}/{Stall.TrayCapacity}).";
                }

                return;
            }

            // Cooking: say how long is left.
            default:
                int secondsLeft = (int)Math.Ceiling(
                    Math.Max(0f, steamer.CookingTime - steamer.ElapsedTime));
                _coreStatus = $"Still cooking: {secondsLeft} s left.";
                return;
        }
    }


    // ------------------------------------------------- service (Open phase)
    // Every change to a plate, the wallet or reputation goes through the
    // core (Stall and CustomerQueue); the view only picks the plate.

    /// <summary>
    /// The ingredient a station gives, or null if the point is on none.
    /// Siomai come only from the serving tray, never straight from the steamer.
    /// </summary>
    private static Ingredient? IngredientAt(Vector2 point)
    {
        if (((Rect2)StallView.TrayRect).HasPoint(point))
            return Ingredient.Siomai;

        if (((Rect2)StallView.CalamansiBinRect).HasPoint(point))
            return Ingredient.Calamansi;

        if (((Rect2)StallView.SoyBottleRect).HasPoint(point))
            return Ingredient.SoySauce;

        if (((Rect2)StallView.ChiliJarRect).HasPoint(point))
            return Ingredient.ChiliSauce;

        return null;
    }

    /// <summary>The slot whose paper boat is under the point, or -1.</summary>
    private int BoatAt(Vector2 point)
    {
        foreach (ServiceSlot slot in _slots)
        {
            if (_stall.BoatRect(slot.Position.X).HasPoint(point))
                return slot.Index;
        }

        return -1;
    }

    /// <summary>
    /// Left button released: a picked-up ingredient goes onto the boat under
    /// the point, or, released on the same station, onto the selected plate.
    /// </summary>
    private void FinishIngredientDrag(Vector2 point)
    {
        if (_dragIngredient is not Ingredient ingredient)
            return;

        // The stall may have closed while the button was held.
        if (_game == null || !_game.DayManager.CanServeCustomers)
        {
            CancelIngredientDrag();
            return;
        }

        _dragIngredient = null;

        int boatSlot = BoatAt(point);

        if (boatSlot >= 0)
        {
            // Dropped on the boat: the plate shows it straight away.
            if (AddIngredientTo(_slots[boatSlot], ingredient))
                _flights.DropHeld();
            else
                _flights.ReturnHeld(StallView.StationCentre(ingredient));

            return;
        }

        if (IngredientAt(point) != ingredient)
        {
            // Dropped somewhere else: nothing is used.
            _flights.ReturnHeld(StallView.StationCentre(ingredient));
            return;
        }

        if (_selectedSlotIndex is not int selected)
        {
            _coreStatus = "Click a customer to select their order first.";
            _flights.ReturnHeld(StallView.StationCentre(ingredient));
            return;
        }

        // A click on the station: it goes to the selected order's boat.
        ServiceSlot slot = _slots[selected];

        if (AddIngredientTo(slot, ingredient))
            FlyToBoat(slot, ingredient);
        else
            _flights.ReturnHeld(StallView.StationCentre(ingredient));
    }

    /// <summary>
    /// Adds one ingredient to the slot's plate through the core. True only
    /// when the core added it.
    /// </summary>
    private bool AddIngredientTo(ServiceSlot slot, Ingredient ingredient)
    {
        if (_game == null)
            return false;

        if (!slot.IsRegistered ||
            slot.CoreCustomer is not { IsWaiting: true })
        {
            _coreStatus =
                $"Slot {slot.Index + 1} has no order to prepare.";
            return false;
        }

        var stall = _game.Stall;
        Plate plate = slot.CorePlate;

        bool added = ingredient switch
        {
            Ingredient.Siomai => stall.AddTraySiomaiToPlate(plate),
            Ingredient.Calamansi => stall.AddCalamansiToPlate(plate),
            Ingredient.SoySauce => stall.AddSoySauceToPlate(plate),
            _ => stall.AddChiliSauceToPlate(plate),
        };

        // The plate just worked on becomes the selected order.
        _selectedSlotIndex = slot.Index;

        if (added)
        {
            _coreStatus =
                $"Slot {slot.Index + 1} boat: {DescribePlate(plate)}";

            // The core allows raw or burnt siomai on a plate; warn the player.
            if (ingredient == Ingredient.Siomai)
            {
                CookingState state = plate.Siomai[plate.SiomaiCount - 1];

                if (state == CookingState.Raw)
                    _coreStatus += " (that one is raw!)";
                else if (state == CookingState.Overcooked)
                    _coreStatus += " (that one is burnt!)";
            }

            return true;
        }

        _coreStatus = ingredient switch
        {
            Ingredient.Siomai =>
                "The serving tray is empty. Click the steamer to steam or move siomai.",
            Ingredient.Calamansi =>
                "No calamansi halves. Right-click the bin to slice more.",
            Ingredient.SoySauce when plate.HasSoySauce =>
                "This plate already has soy sauce.",
            Ingredient.SoySauce =>
                "Soy sauce is empty. Hold right-click on the bottle.",
            _ => "This plate already has chili sauce.",
        };

        return false;
    }

    /// <summary>Serves the slot's plate through CustomerQueue.ServeCustomer.</summary>
    private void ServeCoreSlot(ServiceSlot slot)
    {
        if (_game == null)
            return;

        Customer? customer = slot.CoreCustomer;

        if (!slot.IsRegistered ||
            customer == null ||
            !customer.IsWaiting)
        {
            _coreStatus =
                $"Slot {slot.Index + 1} has no order to serve.";
            return;
        }

        if (slot.CorePlate.SiomaiCount == 0)
        {
            _coreStatus = "Put siomai on the plate first.";
            return;
        }

        // The core applies the payment, tip and reputation change.
        ServiceResult? result =
            _game.CustomerQueue.ServeCustomer(
                customer,
                slot.CorePlate);

        if (result == null)
        {
            _coreStatus = "Unable to serve this order.";
            return;
        }

        bool happy =
            result.Reaction is CustomerReaction.VerySatisfied
                            or CustomerReaction.Satisfied;

        // A served plate can't be changed or reused.
        slot.CorePlate = new Plate();
        _flights.CancelToBoat(slot.Index);

        SendCoreCustomerAway(slot, happy: happy);

        // Don't overwrite a game-over message.
        if (!_game.DayManager.IsGameOver)
        {
            _coreStatus =
                $"{customer.Name}: {DescribeReaction(result.Reaction)} " +
                $"+P{result.Payment + result.Tip:0}, " +
                $"rep {result.ReputationChange:+0;-0;0}";

            // A regular who just became a better friend.
            if (customer is RegularSuki { RaisedFriendship: true } suki)
            {
                Regular regular = suki.Regular;

                _coreStatus = regular.IsBestFriend
                    ? $"{regular.Name}: {regular.CurrentLine}"
                    : _coreStatus +
                      $", friendship {regular.Friendship}/{Regular.MaxFriendship}";
            }
        }
    }

    /// <summary>
    /// Puts one item from the slot's plate back where it came from:
    /// chili, then soy, then calamansi, then the last siomai.
    /// </summary>
    private void ReturnFromCorePlate(ServiceSlot slot)
    {
        if (_game == null)
            return;

        var stall = _game.Stall;
        Plate plate = slot.CorePlate;

        // Where the item is drawn now, before it leaves the plate.
        Vector2 from = plate.SiomaiCount > 0 &&
                       !plate.HasChiliSauce && !plate.HasSoySauce && plate.CalamansiCount == 0
            ? _stall.BoatSiomaiCentre(slot.Index, plate.SiomaiCount - 1, plate.SiomaiCount)
            : _stall.BoatCondimentCentre(slot.Index);
        CookingState lastSiomai = plate.SiomaiCount > 0
            ? plate.Siomai[plate.SiomaiCount - 1]
            : CookingState.Cooked;

        (string item, Ingredient kind, bool returned) = plate switch
        {
            { HasChiliSauce: true } =>
                ("chili sauce", Ingredient.ChiliSauce, stall.ReturnChiliSauceFromPlate(plate)),
            { HasSoySauce: true } =>
                ("soy sauce", Ingredient.SoySauce, stall.ReturnSoySauceFromPlate(plate)),
            { CalamansiCount: > 0 } =>
                ("calamansi", Ingredient.Calamansi, stall.ReturnCalamansiFromPlate(plate)),
            { SiomaiCount: > 0 } =>
                ("siomai", Ingredient.Siomai, stall.ReturnSiomaiFromPlate(plate)),
            _ => ("", Ingredient.Siomai, false),
        };

        if (item.Length == 0)
        {
            _coreStatus = $"Slot {slot.Index + 1}'s boat is empty.";
            return;
        }

        if (returned)
            FlyBackToStation(slot, kind, from, lastSiomai);

        _coreStatus = returned
            ? $"Put back {item}. Slot {slot.Index + 1} boat: {DescribePlate(plate)}"
            : item == "siomai" && stall.IsTrayFull
                ? $"The serving tray is full ({Stall.TrayCapacity}/{Stall.TrayCapacity}). Shift+right-click to discard the plate."
                : $"No room to put back {item}. Shift+right-click to discard the plate.";
    }

    /// <summary>Throws away everything on the slot's plate (Stall.DiscardPlate).</summary>
    private void DiscardCorePlate(ServiceSlot slot)
    {
        if (_game == null)
            return;

        if (IsEmpty(slot.CorePlate))
        {
            _coreStatus = $"Slot {slot.Index + 1}'s boat is empty.";
            return;
        }

        if (_game.Stall.DiscardPlate(slot.CorePlate))
        {
            _flights.CancelToBoat(slot.Index);
            _coreStatus = $"Threw away slot {slot.Index + 1}'s plate.";
        }
    }

    /// <summary>Throws away the next siomai in the serving tray (the one used first).</summary>
    private void DiscardTraySiomai()
    {
        if (_game == null)
            return;

        _coreStatus = _game.Stall.DiscardTraySiomai(0)
            ? "Threw away a siomai from the serving tray."
            : "The serving tray is empty.";
    }

    // ------------------------------------------- ingredient animations
    // Cosmetic only: each one starts after the core has made the change,
    // and only when it did, so nothing is delayed, repeated or faked.

    /// <summary>
    /// Shows the picked-up ingredient under the cursor, if the station has
    /// one to give: an empty station gives nothing to drag.
    /// </summary>
    private void PickUpIngredient(Ingredient ingredient, Vector2 point)
    {
        if (_game == null)
            return;

        Stall stall = _game.Stall;

        bool available = ingredient switch
        {
            Ingredient.Siomai => stall.TraySiomaiCount > 0,
            Ingredient.Calamansi => stall.Calamansi.Quantity > 0,
            Ingredient.SoySauce => stall.SoySauce.Quantity > 0,
            _ => true,   // chili sauce never runs out
        };

        if (!available)
            return;

        // The tray gives its first siomai, so show that one's cooking.
        CookingState state = ingredient == Ingredient.Siomai
            ? stall.TraySiomai[0]
            : CookingState.Cooked;

        _flights.Hold(ingredient, state, point);
    }

    /// <summary>Ends a drag without using the ingredient: it goes back to its station.</summary>
    private void CancelIngredientDrag()
    {
        if (_dragIngredient is Ingredient ingredient)
            _flights.ReturnHeld(StallView.StationCentre(ingredient));

        _dragIngredient = null;
    }

    /// <summary>Removes every temporary ingredient at once (pause, panels, day end, new day).</summary>
    private void ClearIngredientMotion()
    {
        _dragIngredient = null;
        _flights.Clear();
        _stall.SetDropTargets(0, -1);
        _stall.SetFloating(Array.Empty<FloatingIngredient>());
    }

    private void UpdateIngredientMotion(float delta)
    {
        // A release that went elsewhere (a button, outside the window)
        // still ends the drag, without using the ingredient.
        if (_dragIngredient != null && !Input.IsMouseButtonPressed(MouseButton.Left))
            CancelIngredientDrag();

        _flights.MoveHeld(_stall.GetLocalMousePosition());
        _flights.Update(delta);
    }

    /// <summary>
    /// While an ingredient is held: the boats it can go on, one bit per
    /// slot. A boat qualifies if its customer is waiting for food and the
    /// plate can still take that ingredient (one soy, one chili each).
    /// </summary>
    private int DropTargets()
    {
        if (_dragIngredient is not Ingredient ingredient ||
            _flights.Held == null ||
            _game is not { DayManager.CanServeCustomers: true })
        {
            return 0;
        }

        int targets = 0;

        foreach (ServiceSlot slot in _slots)
        {
            Plate plate = slot.CorePlate;

            bool canTake =
                slot.IsRegistered &&
                slot.CoreCustomer is { IsWaiting: true } &&
                ingredient switch
                {
                    Ingredient.SoySauce => !plate.HasSoySauce,
                    Ingredient.ChiliSauce => !plate.HasChiliSauce,
                    _ => true,
                };

            if (canTake)
                targets |= 1 << slot.Index;
        }

        return targets;
    }

    /// <summary>
    /// After a click on a station added <paramref name="ingredient"/> to the
    /// slot's plate: it flies from the station to the boat.
    /// </summary>
    private void FlyToBoat(ServiceSlot slot, Ingredient ingredient)
    {
        Plate plate = slot.CorePlate;

        Vector2 to = ingredient == Ingredient.Siomai
            ? _stall.BoatSiomaiCentre(slot.Index, plate.SiomaiCount - 1, plate.SiomaiCount)
            : _stall.BoatCondimentCentre(slot.Index);

        if (_flights.LaunchHeld(to, slot.Index))
            return;

        // Nothing was held (it can't normally happen): start at the station.
        CookingState state = ingredient == Ingredient.Siomai
            ? plate.Siomai[plate.SiomaiCount - 1]
            : CookingState.Cooked;

        _flights.Launch(ingredient, state, StallView.StationCentre(ingredient), to,
                        FlightEnd.Boat, slot.Index, IngredientFlights.StationToBoatTime);
    }

    /// <summary>
    /// After the core moved <paramref name="moved"/> cooked siomai from the
    /// steamer (which held <paramref name="inSteamer"/>) to the tray (which
    /// held <paramref name="inTray"/>): each flies across in turn.
    /// </summary>
    private void FlySteamerBatchToTray(int inSteamer, int inTray, int moved)
    {
        if (_game == null || moved <= 0)
            return;

        System.Collections.Generic.IReadOnlyList<CookingState> tray = _game.Stall.TraySiomai;
        int trayCount = inTray + moved;

        for (int i = 0; i < moved; i++)
        {
            // The pieces that leave are the steamer's last ones (front row
            // first to go); each lands in its place at the end of the tray.
            Vector2 from = _stall.SteamerSiomaiCentre(inSteamer - 1 - i, inSteamer);
            Vector2 to = _stall.TraySiomaiCentre(inTray + i, trayCount);
            CookingState state = inTray + i < tray.Count ? tray[inTray + i] : CookingState.Cooked;

            _flights.Launch(Ingredient.Siomai, state, from, to, FlightEnd.Tray, -1,
                            IngredientFlights.SteamerToTrayTime,
                            delay: i * IngredientFlights.SteamerToTrayStagger);
        }
    }

    /// <summary>
    /// After the core put <paramref name="kind"/> back from the slot's plate:
    /// it flies from the boat (or from mid-air, if it hadn't landed yet) to
    /// its station.
    /// </summary>
    private void FlyBackToStation(ServiceSlot slot, Ingredient kind, Vector2 from, CookingState siomaiState)
    {
        if (_game == null)
            return;

        if (_flights.TryRecall(kind, slot.Index, out Vector2 inFlight))
            from = inFlight;

        Stall stall = _game.Stall;

        (Vector2 to, FlightEnd end) = kind switch
        {
            // Put back at the end of the serving tray.
            Ingredient.Siomai => (
                _stall.TraySiomaiCentre(stall.TraySiomaiCount - 1, stall.TraySiomaiCount),
                FlightEnd.Tray),
            Ingredient.Calamansi => (StallView.StationCentre(kind), FlightEnd.CalamansiBin),
            _ => (StallView.StationCentre(kind), FlightEnd.Station),
        };

        CookingState state = kind == Ingredient.Siomai ? siomaiState : CookingState.Cooked;

        _flights.Launch(kind, state, from, to, end, -1, IngredientFlights.ReturnTime);
    }

    private static bool IsEmpty(Plate plate) =>
        plate.SiomaiCount == 0 &&
        plate.CalamansiCount == 0 &&
        !plate.HasSoySauce &&
        !plate.HasChiliSauce;

    private static string DescribePlate(Plate plate)
    {
        if (IsEmpty(plate))
            return "empty";

        string description = $"{plate.SiomaiCount} siomai";

        if (plate.CalamansiCount > 0)
            description += $" + {plate.CalamansiCount} calamansi";

        if (plate.HasSoySauce)
            description += " + soy";

        if (plate.HasChiliSauce)
            description += " + chili";

        return description;
    }

    private static string DescribeReaction(CustomerReaction reaction) =>
        reaction switch
        {
            CustomerReaction.VerySatisfied => "Very satisfied!",
            CustomerReaction.Satisfied => "Satisfied.",
            CustomerReaction.IncorrectOrder => "Wrong order!",
            CustomerReaction.PoorCooking => "Badly cooked siomai!",
            CustomerReaction.IncorrectAndPoorCooking => "Wrong and badly cooked!",
            _ => "Too slow!",
        };



    
    private void UpdateCoreHud()
    {
        if (_game == null)
            return;

        var day = _game.DayManager;
        var stall = _game.Stall;

        // Top line: the day, the phase and, while open, the time left.
        string phase = day.CurrentPhase switch
        {
            DayPhase.Prep => "Preparing",
            DayPhase.Open when day.TimeRemaining > 0 =>
                $"Open · {FormatTime(day.TimeRemaining)} left",
            DayPhase.Open => "Open · last orders",
            _ => "Closed",
        };

        SetHudText(_hud,
            $"{DayName(day.CurrentDay)} · Day {day.CurrentDay} of {DayManager.TotalDays} · {phase}");

        // Dialogue and feedback.
        SetHudText(_interactionStatus, _coreStatus);

        // Raw supplies left. Prepared amounts are shown at the stations.
        SetHudText(_orderLabel,
            $"Stock: {stall.Inventory.GetQuantity("RawSiomai")} siomai · " +
            $"{stall.Inventory.GetQuantity("Calamansi")} calamansi · " +
            $"{stall.Inventory.GetQuantity("SoySauce")} soy sauce");

        SetHudText(_prepLabel,
            $"Wallet P{stall.Wallet.Balance:0} · Reputation {day.Reputation}/100");

        string hint = day.CurrentPhase switch
        {
            DayPhase.Prep => "Click the stations to prepare · Esc: pause",
            DayPhase.Open when day.TimeRemaining > 0 =>
                "Left: add or serve · Right: refill or put back",
            DayPhase.Open => "Serve the remaining orders",
            _ => "End of day",
        };

        if (_shopPanel.Visible)
            hint = "Buy supplies, then close the shop";

        SetHudText(_controlsHint, hint);

        // Open Stall button state.
        _openStallButton.Visible =
            day.CurrentPhase == DayPhase.Prep &&
            !day.IsGameOver;

        _openStallButton.Disabled =
            !stall.IsPrepComplete() ||
            day.IsGameOver;

        // The supplier only sells during Prep.
        _shopButton.Visible =
            stall.CanPurchaseSupplies &&
            !day.IsGameOver;

        if (day.CurrentPhase == DayPhase.Prep)
        {
            string unfinished = "";

            if (!stall.SliceTask.IsComplete())
                unfinished += "Calamansi, ";

            if (!stall.RefillTask.IsComplete())
                unfinished += "Soy sauce, ";

            if (!stall.SteamTask.IsComplete())
                unfinished += "Siomai, ";

            _openStallButton.TooltipText =
                unfinished.Length == 0
                    ? "Ready to open!"
                    : "Finish: " +
                    unfinished.TrimEnd(',', ' ');
        }

    }


    
    
    /// <summary>Minutes and seconds, rounded up: 2:45.</summary>
    private static string FormatTime(float seconds)
    {
        int whole = (int)Math.Ceiling(seconds);
        return $"{whole / 60}:{whole % 60:00}";
    }

#if DEBUG
    private readonly System.Collections.Generic.Dictionary<Label, float> _hudLabelWidths = new();
#endif

    /// <summary>
    /// Sets a HUD label's text. In debug builds, warns once if the text is
    /// wider than the label's box, so clipped or overlapping text shows up.
    /// </summary>
    private void SetHudText(Label label, string text)
    {
        if (label.Text == text)
            return;

        label.Text = text;

#if DEBUG
        // A label grows to fit its text, so compare with the size in the scene.
        if (!_hudLabelWidths.TryGetValue(label, out float box))
        {
            box = label.Size.X;
            _hudLabelWidths[label] = box;
        }

        Font font = label.GetThemeFont("font");
        int size = label.GetThemeFontSize("font_size");
        float width = font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;

        if (width > box)
            GD.PushWarning($"HUD text wider than its label ({width:0} > {box:0}): {text}");
#endif
    }

    private void UpdateCoreHoverCursor()
    {
        if (_game == null)
            return;

        Vector2 point =
            _stall.GetLocalMousePosition();

        bool serving = _game.DayManager.CanServeCustomers;

        bool hoveringStation =
            _game.Stall.CanPrepare &&
            (
                ((Rect2)StallView.SteamerRect)
                    .HasPoint(point) ||

                ((Rect2)StallView.CalamansiBinRect)
                    .HasPoint(point) ||

                ((Rect2)StallView.SoyBottleRect)
                    .HasPoint(point) ||

                // Ingredient-only stations during service.
                (serving && IngredientAt(point) != null)
            );

        bool hoveringCustomer =
            serving &&
            FindCustomerAt(
                GetGlobalMousePosition()) >= 0;

        bool hoveringBoat =
            serving && BoatAt(point) >= 0;

        // Nothing behind an open panel can be clicked.
        bool hovering =
            !IsPanelOpen &&
            (hoveringStation || hoveringCustomer || hoveringBoat);

        if (hovering == _isHovering)
            return;

        _isHovering = hovering;

        Input.SetDefaultCursorShape(
            hovering
                ? Input.CursorShape.PointingHand
                : Input.CursorShape.Arrow);
    }





    private void FillEmptySlots(bool force)
    {
        if (!force && !_autoRefill)
            return;

        foreach (ServiceSlot slot in _slots)
        {
            if (slot.State == SlotState.Empty)
                SpawnCustomer(slot);
        }
    }

    private void SpawnIntoFirstEmptySlot()
    {
        foreach (ServiceSlot slot in _slots)
        {
            if (slot.State == SlotState.Empty)
            {
                SpawnCustomer(slot);
                return;
            }
        }
    }

    private void SpawnCustomer(ServiceSlot slot)
    {
        if (slot.State != SlotState.Empty)
            return;

        var customer = new CustomerView
        {
            // Stagger the off-screen start points so the three initial arrivals
            // do not sit directly on top of one another in the upper lane.
            Position = new Vector2(ArrivalX + slot.Index * 38f, BackY),
        };
        customer.Setup(CustomerTexture,
                       speed: _rng.RandfRange(35f, 50f),
                       maxPatience: _rng.RandfRange(8f, 12f));
        customer.RanOutOfPatience += OnRanOutOfPatience;

        slot.Customer = customer;
        slot.State = SlotState.Arriving;
        slot.RequestedOrder = null;
        _people.AddChild(customer);

        customer.WalkTo(new Vector2(slot.Position.X, BackY), slot.Position);
        UpdateHud();
    }


    private static string DescribeCoreOrder(Order order)
    {
        string description =
            $"{order.SiomaiCount} siomai";

        if (order.CalamansiCount > 0)
        {
            description +=
                $" + {order.CalamansiCount} calamansi";
        }

        if (order.RequiresSoySauce)
            description += " + soy";

        if (order.RequiresChiliSauce)
            description += " + chili";

        return description;
    }



    
    private void HandleCoreCustomerClick(int slotIndex)
    {
        if (_game == null)
            return;

        ServiceSlot slot = _slots[slotIndex];

        Customer? customer = slot.CoreCustomer;

        if (!slot.IsRegistered || customer == null)
            return;

        if (customer.IsWaitingToOrder)
        {
            if (!_game.CustomerQueue.TakeOrder(customer))
            {
                _coreStatus =
                    "Cannot take this order anymore.";

                return;
            }

            slot.State = SlotState.WaitingForFood;

            _selectedSlotIndex = slotIndex;

            _coreStatus =
                $"{customer.Name}: {customer.GetDialogue()}";

            GD.Print(
                $"[Core] Slot {slotIndex + 1}: " +
                $"{DescribeCoreOrder(customer.CurrentOrder!)}");

            return;
        }

        if (customer.IsWaiting)
        {
            _selectedSlotIndex = slotIndex;

            // The card shows the order and the boat shows the plate.
            _coreStatus =
                $"Slot {slotIndex + 1} selected: " +
                $"{DescribeCoreOrder(customer.CurrentOrder!)}";
        }
    }




    /// <summary>
    /// The 1st, 3rd and 5th customers of each day are the regulars (a
    /// different one leads each day), so a normal day meets all three.
    /// Everyone else is a random Student, Manong or Rushed Worker.
    /// </summary>
    private Customer CreateNextCoreCustomer()
    {
        if (_game != null &&
            _coreSpawnsToday % 2 == 0 &&
            _game.Regulars.TakeNextVisitor(_game.DayManager.CurrentDay) is Regular regular)
        {
            return new RegularSuki(regular);
        }

        return CreateRandomCoreCustomer();
    }

    /// <summary>Each regular's own colour, so they are recognisable on every visit.</summary>
    private static Color RegularTint(Regular regular) => regular.Id switch
    {
        "joy" => new Color(1f, 0.78f, 0.85f),
        "ben" => new Color(0.72f, 0.84f, 1f),
        _ => new Color(0.86f, 0.78f, 1f),
    };

    private Customer CreateRandomCoreCustomer()
    {
        return _rng.RandiRange(0, 2) switch
        {
            0 => new StudentCustomer(),

            1 => new ManongCustomer(),

            _ => new RushedWorker()
        };
    }


    
    
    private bool SpawnCoreCustomer(ServiceSlot slot)
    {
        if (_game == null)
            return false;

        if (!_game.DayManager.CanAcceptCustomers)
            return false;

        if (slot.State != SlotState.Empty)
            return false;

        Vector2 startPosition = new Vector2(
            ArrivalX + slot.Index * 38f,
            BackY);

        Vector2 firstWaypoint = new Vector2(
            slot.Position.X,
            BackY);

        float speed = _rng.RandfRange(35f, 50f);

        float walkingDistance =
            startPosition.DistanceTo(firstWaypoint) +
            firstWaypoint.DistanceTo(slot.Position);

        // Conservative estimate, using base speed.
        float estimatedWalkTime =
            walkingDistance / speed;

        // Give the customer at least a little time
        // to place an order after arriving.
        const float minimumOrderBuffer = 3f;

        if (_game.DayManager.TimeRemaining <
            estimatedWalkTime + minimumOrderBuffer)
        {
            return false;
        }

        Customer coreCustomer =
            CreateNextCoreCustomer();

        _coreSpawnsToday++;

        var customerView = new CustomerView
        {
            Position = startPosition
        };

        customerView.Setup(
            CustomerTexture,
            speed: speed,
            maxPatience: coreCustomer.GetPatience(),
            tint: coreCustomer is RegularSuki suki
                ? RegularTint(suki.Regular)
                : null);

        slot.Customer = customerView;
        slot.CoreCustomer = coreCustomer;
        slot.IsRegistered = false;
        slot.RequestedOrder = null;
        slot.State = SlotState.Arriving;

        _people.AddChild(customerView);

        customerView.WalkTo(
            firstWaypoint,
            slot.Position);

        GD.Print(
            $"[Core] {coreCustomer.Name} approaching " +
            $"Slot {slot.Index + 1}");

        return true;
    }




    
    /// <summary>
    /// Seconds between customers on each day of the week: the stall gets
    /// busier from Monday to Friday.
    /// </summary>
    private static float CoreSpawnInterval(int day) => day switch
    {
        1 => 15f,
        2 => 13f,
        3 => 11f,
        4 => 9f,
        _ => 8f,
    };

    private void UpdateCoreSpawning(float delta)
    {
        if (_game == null)
            return;

        if (!_game.DayManager.CanAcceptCustomers)
        {
            _coreSpawnTimer = 0f;
            return;
        }

        _coreSpawnTimer = Math.Max(
            0f,
            _coreSpawnTimer - delta);

        if (_coreSpawnTimer > 0f)
            return;

        bool foundEmptySlot = false;

        foreach (ServiceSlot slot in _slots)
        {
            if (slot.State != SlotState.Empty)
                continue;

            foundEmptySlot = true;

            if (SpawnCoreCustomer(slot))
            {
                _coreSpawnTimer =
                    CoreSpawnInterval(_game.DayManager.CurrentDay);

                return;
            }
        }

        // Avoid repeatedly rerolling walking speeds
        // every frame when closing time is near.
        if (foundEmptySlot)
            _coreSpawnTimer = 1f;
    }





    private void UpdateArrivals()
    {
        foreach (ServiceSlot slot in _slots)
        {
            if (slot.State != SlotState.Arriving || slot.Customer is null)
                continue;

            if (slot.Customer.IsMoving)
                continue;

            slot.State = SlotState.WaitingToOrder;
            UpdateHud();
        }
    }


    private void UpdateCoreArrivals()
    {
        if (_game == null)
            return;

        foreach (ServiceSlot slot in _slots)
        {
            if (slot.State != SlotState.Arriving ||
                slot.Customer == null ||
                slot.CoreCustomer == null)
            {
                continue;
            }

            // Turn away approaching customers if the
            // stall is no longer accepting orders.
            if (!_game.DayManager.CanAcceptCustomers)
            {
                SendCoreCustomerAway(
                    slot,
                    neutral: true);

                continue;
            }

            // They haven't reached the counter yet.
            if (slot.Customer.IsMoving)
                continue;

            // Register the actual customer upon arrival.
            if (_game.CustomerQueue.TryAddCustomer(
                slot.CoreCustomer))
            {
                slot.IsRegistered = true;

                slot.State = SlotState.WaitingToOrder;

                GD.Print(
                    $"[Core] {slot.CoreCustomer.Name} " +
                    $"arrived at Slot {slot.Index + 1}");
            }
            else
            {
                SendCoreCustomerAway(
                    slot,
                    neutral: true);
            }
        }
    }


    
    
    private void SendCoreCustomerAway(
        ServiceSlot slot,
        bool happy = false,
        bool neutral = false)
    {
        CustomerView? customerView = slot.Customer;

        if (customerView != null)
        {
            bool wasArriving =
                slot.State == SlotState.Arriving &&
                !slot.IsRegistered;

            slot.State = SlotState.Leaving;

            if (wasArriving)
            {
                // Return through the arrival lane.
                customerView.LeaveNeutral(
                    new Vector2(
                        customerView.Position.X,
                        BackY),

                    new Vector2(
                        ArrivalX + 40f,
                        BackY));
            }
            else
            {
                // Registered customers use the
                // normal departure lane.
                Vector2[] path =
                {
                    new Vector2(
                        customerView.Position.X - 30f,
                        DepartureY),

                    new Vector2(
                        DepartureExitX,
                        DepartureY)
                };

                if (neutral)
                    customerView.LeaveNeutral(path);
                else
                    customerView.Leave(happy, path);
            }
        }

        // Stop describing a customer who has gone.
        if (_game != null &&
            _selectedSlotIndex == slot.Index &&
            slot.CoreCustomer != null &&
            _game.DayManager.CanServeCustomers)
        {
            _coreStatus = $"{slot.CoreCustomer.Name} left.";
        }

        ClearSelectionFor(slot.Index);

        slot.Customer = null;
        slot.CoreCustomer = null;
        slot.IsRegistered = false;
        slot.RequestedOrder = null;
        slot.State = SlotState.Empty;
    }


    private void DetectCoreDepartures()
    {
        if (_game == null)
            return;

        var queued = _game.CustomerQueue.Customers;

        foreach (ServiceSlot slot in _slots)
        {
            if (!slot.IsRegistered ||
                slot.CoreCustomer == null)
            {
                continue;
            }

            Customer coreCustomer = slot.CoreCustomer;

            // Still registered, so nothing to do.
            if (queued.Contains(coreCustomer))
                continue;

            string customerName = coreCustomer.Name;

            bool neutral = false;

            bool happy =
                coreCustomer.State == CustomerState.Served;

            if (coreCustomer.State == CustomerState.Left)
            {
                if (coreCustomer.CurrentOrder != null)
                {
                    GD.Print(
                        $"[Core] {customerName} left: " +
                        "food patience expired.");
                }
                else if (coreCustomer.RemainingOrderWait > 0f)
                {
                    neutral = true;

                    GD.Print(
                        $"[Core] {customerName} left: " +
                        "stall stopped accepting orders.");
                }
                else
                {
                    GD.Print(
                        $"[Core] {customerName} left: " +
                        "order wait expired.");
                }
            }
            else if (!happy)
            {
                // Game over can clear the queue without
                // changing individual customer states.
                neutral = true;
            }

            SendCoreCustomerAway(
                slot,
                happy: happy,
                neutral: neutral);
        }
    }




    private void UpdateOrderAndPreparation(float delta)
    {
        if (_orderingSlotIndex is int orderingIndex)
        {
            _orderingTimer -= delta;
            if (_orderingTimer <= 0)
            {
                ServiceSlot slot = _slots[orderingIndex];
                if (slot.State == SlotState.Ordering && slot.Customer is not null)
                    slot.State = SlotState.WaitingForFood;

                _orderingSlotIndex = null;
                UpdateInteractionHud();
            }
        }

        if (_preparingSlotIndex is int preparingIndex)
        {
            _preparationTimer -= delta;
            if (_preparationTimer <= 0)
            {
                ServiceSlot slot = _slots[preparingIndex];
                if (slot.State == SlotState.WaitingForFood && slot.RequestedOrder is OrderTicket order)
                {
                    _preparedSlotIndex = preparingIndex;
                    _preparedOrder = order;
                    GD.Print($"[Siomaian] Prepared Slot {preparingIndex + 1}: {order.Description}");
                }

                _preparingSlotIndex = null;
                _preparationTimer = 0;
                UpdateInteractionHud();
            }
        }

        if (_orderingSlotIndex is not null || _preparingSlotIndex is not null)
            UpdateInteractionHud();
    }


        
    private void UpdateCoreStall()
    {
        foreach (ServiceSlot slot in _slots)
        {
            StallView.CardStatus status =
                StallView.CardStatus.None;

            Customer? customer = slot.CoreCustomer;

            Order? order = null;

            if (slot.IsRegistered && customer != null)
            {
                if (customer.IsWaitingToOrder)
                {
                    status =
                        StallView.CardStatus.WantsToOrder;

                    slot.Customer?.ShowMeter(
                        customer.OrderWaitPercentage);
                }
                else if (customer.IsWaiting)
                {
                    // PREP once something is on their plate.
                    status = IsEmpty(slot.CorePlate)
                        ? StallView.CardStatus.Waiting
                        : StallView.CardStatus.Preparing;

                    order = customer.CurrentOrder;

                    slot.Customer?.ShowMeter(
                        customer.PatiencePercentage);
                }
                else
                {
                    slot.Customer?.HideMeter();
                }
            }
            else
            {
                slot.Customer?.HideMeter();
            }

            var card = new StallView.OrderCard(
                status,
                order?.SiomaiCount ?? 0,
                order?.RequiresSoySauce ?? false,
                (order?.CalamansiCount ?? 0) > 0,
                order?.RequiresChiliSauce ?? false,
                Regular: slot.IsRegistered && customer is RegularSuki);

            // The boat shows the actual plate, except what is still
            // flying onto it.
            Plate plate = slot.CorePlate;

            int Arriving(Ingredient kind) =>
                _flights.Arriving(FlightEnd.Boat, kind, slot.Index);

            _stall.SetSlot(
                slot.Index,
                slot.Position.X,
                card,
                boatSiomai: plate.SiomaiCount,
                boatSoy: plate.HasSoySauce && Arriving(Ingredient.SoySauce) == 0,
                boatCalamansi: plate.CalamansiCount > Arriving(Ingredient.Calamansi),
                boatChili: plate.HasChiliSauce && Arriving(Ingredient.ChiliSauce) == 0,
                boatSiomaiArriving: Arriving(Ingredient.Siomai));
        }

        _stall.SelectedSlot = _selectedSlotIndex ?? -1;

        // The stations show what the core holds: nothing is counted here.
        if (_game != null)
        {
            Stall stall = _game.Stall;
            Steamer steamer = stall.Steamer;

            _stall.SetStations(new StallView.StationDisplay(
                SteamerPieces: steamer.PieceCount,
                SteamerState: steamer.State,
                SteamerElapsed: steamer.ElapsedTime,
                CookingTime: steamer.CookingTime,
                OvercookTime: steamer.OvercookTime,
                TraySiomai: stall.TraySiomai,
                TrayCapacity: Stall.TrayCapacity,
                CalamansiHalves: Math.Max(0, stall.Calamansi.Quantity -
                    _flights.Arriving(FlightEnd.CalamansiBin, Ingredient.Calamansi)),
                CalamansiCapacity: stall.Calamansi.Capacity,
                SoyServings: stall.SoySauce.Quantity,
                SoyCapacity: stall.SoySauce.Capacity,
                TrayArriving: _flights.Arriving(FlightEnd.Tray, Ingredient.Siomai)));
        }

        _flights.Collect(_floating);
        _stall.SetFloating(_floating);
        _stall.SetDropTargets(DropTargets(), BoatAt(_stall.GetLocalMousePosition()));
    }

    private void HandleCustomerClick(int slotIndex)
    {
        ServiceSlot slot = _slots[slotIndex];
        if (slot.Customer is null || slot.State is SlotState.Arriving or SlotState.Leaving)
            return;

        _selectedSlotIndex = slotIndex;

        if (slot.State == SlotState.WaitingToOrder)
        {
            if (_orderingSlotIndex is not null)
            {
                _interactionStatus.Text = "Finish revealing the current order first.";
                return;
            }

            AcceptOrder(slot);
            return;
        }

        if (slot.State == SlotState.WaitingForFood && IsPreparedFor(slot))
        {
            TryServePreparedOrder();
            return;
        }

        UpdateInteractionHud();
    }

    private void AcceptOrder(ServiceSlot slot)
    {
        if (slot.Customer is null)
            return;

        OrderTicket order = CreateOrder();
        slot.RequestedOrder = order;
        slot.State = SlotState.Ordering;
        slot.Customer.BeginPatience();
        _orderingSlotIndex = slot.Index;
        _orderingTimer = OrderRevealDuration;

        GD.Print($"[Siomaian] Slot {slot.Index + 1} order: {order.Description}");
        UpdateInteractionHud();
    }

    private OrderTicket CreateOrder()
    {
        return _rng.RandiRange(0, 2) switch
        {
            0 => new OrderTicket(OrderKind.Soy, 3, "3 siomai + soy"),
            1 => new OrderTicket(OrderKind.Calamansi, 3, "3 siomai + calamansi"),
            _ => new OrderTicket(OrderKind.SoyAndChili, 4, "4 siomai + soy + chili"),
        };
    }

    private void BeginPreparation()
    {
        if (_preparingSlotIndex is not null)
        {
            _interactionStatus.Text = "Finish the current preparation first.";
            return;
        }

        if (_preparedOrder is not null)
        {
            _interactionStatus.Text = "Serve the prepared order before preparing another.";
            return;
        }

        if (_selectedSlotIndex is not int selectedIndex)
        {
            _interactionStatus.Text = "Click a customer who is waiting for food first.";
            return;
        }

        ServiceSlot slot = _slots[selectedIndex];
        if (slot.State != SlotState.WaitingForFood || slot.RequestedOrder is null)
        {
            _interactionStatus.Text = "That customer is not waiting for food.";
            return;
        }

        _preparingSlotIndex = selectedIndex;
        _preparationTimer = PreparationDuration;
        UpdateInteractionHud();
    }

    private bool IsPreparedFor(ServiceSlot slot) =>
        _preparedSlotIndex == slot.Index
        && _preparedOrder is not null
        && slot.RequestedOrder is OrderTicket requested
        && requested.Kind == _preparedOrder.Value.Kind;

    /// <summary>
    /// Serves the one prepared order to the customer it was made for. Uses the
    /// prepared order's slot, not the selection, so selecting another customer
    /// while food cooks does not block serving.
    /// </summary>
    private void TryServePreparedOrder()
    {
        if (_preparedSlotIndex is not int preparedIndex || _preparedOrder is null)
        {
            _interactionStatus.Text = "Prepare an order first.";
            return;
        }

        ServiceSlot slot = _slots[preparedIndex];
        if (slot.State != SlotState.WaitingForFood || !IsPreparedFor(slot))
            return;

        ServeSlot(slot);
    }

    private void ServeSlot(ServiceSlot slot)
    {
        CustomerView? customer = slot.Customer;
        if (customer is null)
            return;

        customer.RanOutOfPatience -= OnRanOutOfPatience;
        slot.State = SlotState.Leaving;
        customer.Leave(happy: true,
                       new Vector2(customer.Position.X - 30f, DepartureY),
                       new Vector2(DepartureExitX, DepartureY));

        _served++;
        ClearPreparedOrderFor(slot.Index);
        ClearSelectionFor(slot.Index);
        slot.Customer = null;
        slot.RequestedOrder = null;
        slot.State = SlotState.Empty;

        // The departing customer is already on the separate foreground lane,
        // so the slot can immediately begin refilling from the background.
        if (_autoRefill)
            SpawnCustomer(slot);

        UpdateHud();
        UpdateInteractionHud();
    }

    private void OnRanOutOfPatience(CustomerView customer)
    {
        int slotIndex = FindSlot(customer);
        if (slotIndex < 0)
            return;

        ServiceSlot slot = _slots[slotIndex];
        customer.RanOutOfPatience -= OnRanOutOfPatience;
        slot.State = SlotState.Leaving;
        customer.Leave(happy: false,
                       new Vector2(customer.Position.X - 30f, DepartureY),
                       new Vector2(DepartureExitX, DepartureY));

        ClearPreparedOrderFor(slotIndex);
        ClearSelectionFor(slotIndex);
        slot.Customer = null;
        slot.RequestedOrder = null;
        slot.State = SlotState.Empty;
        _leftAngry++;

        if (_autoRefill)
            SpawnCustomer(slot);

        UpdateHud();
        UpdateInteractionHud();
    }

    private int FindSlot(CustomerView customer)
    {
        for (int i = 0; i < _slots.Length; i++)
        {
            if (_slots[i].Customer == customer)
                return i;
        }

        return -1;
    }

    private void ClearPreparedOrderFor(int slotIndex)
    {
        if (_preparedSlotIndex != slotIndex)
            return;

        _preparedSlotIndex = null;
        _preparedOrder = null;
    }

    private void ClearSelectionFor(int slotIndex)
    {
        if (_selectedSlotIndex == slotIndex)
            _selectedSlotIndex = null;
        if (_orderingSlotIndex == slotIndex)
            _orderingSlotIndex = null;
        if (_preparingSlotIndex == slotIndex)
        {
            _preparingSlotIndex = null;
            _preparationTimer = 0;
        }
    }

    private int FindCustomerAt(Vector2 point)
    {
        // Only the part of a customer above the counter can be clicked. Their
        // hidden lower body overlaps the PREP and SERVE zones.
        if (point.Y >= CounterBackTopY)
            return -1;

        for (int i = 0; i < _slots.Length; i++)
        {
            CustomerView? customer = _slots[i].Customer;
            if (customer is not null && _slots[i].State is not SlotState.Arriving and not SlotState.Leaving
                && customer.ContainsGlobalPoint(point))
                return i;
        }

        return -1;
    }

    private bool CanPrepareAt(Vector2 point) =>
        PrepZone.HasPoint(point)
        && _preparingSlotIndex is null
        && _preparedOrder is null;

    private bool CanServeAt(Vector2 point) =>
        _preparedSlotIndex is int preparedIndex
        && IsPreparedFor(_slots[preparedIndex])
        && _stall.BoatRect(_slots[preparedIndex].Position.X).HasPoint(point);

    private void UpdateHoverCursor()
    {
        Vector2 mouse = GetGlobalMousePosition();
        bool hovering = CanPrepareAt(mouse) || CanServeAt(mouse) || FindCustomerAt(mouse) >= 0;
        if (hovering == _isHovering)
            return;

        _isHovering = hovering;
        Input.SetDefaultCursorShape(hovering ? Input.CursorShape.PointingHand : Input.CursorShape.Arrow);
    }

    private void UpdateInteractionHud()
    {
        if (_preparingSlotIndex is int preparingIndex)
        {
            ServiceSlot slot = _slots[preparingIndex];
            _interactionStatus.Text = $"Preparing Slot {preparingIndex + 1}'s order...";
            _orderLabel.Text = FormatOrder(slot, "Order: --");
            _prepLabel.Text = $"Prep: {_preparationTimer:0.0}s";
            return;
        }

        if (_preparedSlotIndex is int preparedIndex && _preparedOrder is OrderTicket prepared)
        {
            _interactionStatus.Text = $"Ready: click Slot {preparedIndex + 1}'s boat or press Enter to serve.";
            _orderLabel.Text = $"Prepared: {prepared.Description}";
            _prepLabel.Text = "Prep: ready to serve";
            return;
        }

        if (_orderingSlotIndex is int orderingIndex)
        {
            ServiceSlot slot = _slots[orderingIndex];
            _interactionStatus.Text = $"Slot {orderingIndex + 1} is placing an order...";
            _orderLabel.Text = FormatOrder(slot, "Order: revealing...");
            _prepLabel.Text = "Prep: waiting";
            return;
        }

        if (_selectedSlotIndex is int selectedIndex)
        {
            ServiceSlot slot = _slots[selectedIndex];
            _orderLabel.Text = FormatOrder(slot, "Order: --");

            switch (slot.State)
            {
                case SlotState.WaitingToOrder:
                    _interactionStatus.Text = $"Slot {selectedIndex + 1} is ready. Click again to take the order.";
                    _prepLabel.Text = "Prep: select an ordered customer";
                    break;
                case SlotState.WaitingForFood:
                    _interactionStatus.Text = $"Slot {selectedIndex + 1} is waiting for food. Click the tray or press Space.";
                    _prepLabel.Text = "Prep: ready to start";
                    break;
                default:
                    _interactionStatus.Text = "Click a customer with ! to take their order.";
                    _prepLabel.Text = "Prep: idle";
                    break;
            }

            return;
        }

        _interactionStatus.Text = "Click a customer with ! to take their order.";
        _orderLabel.Text = "Order: select a customer";
        _prepLabel.Text = "Prep: idle";
    }

    private static string FormatOrder(ServiceSlot slot, string fallback)
    {
        return slot.RequestedOrder is OrderTicket order
            ? $"Slot {slot.Index + 1}: {order.Description}"
            : fallback;
    }

    private void UpdateHud()
    {
        int occupied = 0;
        foreach (ServiceSlot slot in _slots)
        {
            if (slot.Customer is not null)
                occupied++;
        }

        _hud.Text = $"Served {_served}   Left angry {_leftAngry}   Slots {occupied}/{SlotCount}   "
                  + $"Auto-refill {(_autoRefill ? "on" : "off")}";
    }

    /// <summary>
    /// Tells the stall what each slot shows this frame: the customer's order
    /// card, and how many siomai are in the boat in front of them. The boat
    /// fills up one siomai at a time while the order is being prepared.
    /// </summary>
    private void UpdateStall()
    {
        foreach (ServiceSlot slot in _slots)
        {
            int boatSiomai = 0;
            if (slot.RequestedOrder is OrderTicket order)
            {
                if (_preparedSlotIndex == slot.Index)
                    boatSiomai = order.SiomaiCount;
                else if (_preparingSlotIndex == slot.Index)
                    boatSiomai = Mathf.FloorToInt(order.SiomaiCount * (1f - _preparationTimer / PreparationDuration));
            }

            _stall.SetSlot(slot.Index, slot.Position.X, CardFor(slot), boatSiomai);
        }
    }

    private StallView.OrderCard CardFor(ServiceSlot slot)
    {
        StallView.CardStatus status = slot.State switch
        {
            SlotState.WaitingToOrder => StallView.CardStatus.WantsToOrder,
            SlotState.Ordering => StallView.CardStatus.Ordering,
            SlotState.WaitingForFood when _preparedSlotIndex == slot.Index => StallView.CardStatus.Ready,
            SlotState.WaitingForFood when _preparingSlotIndex == slot.Index => StallView.CardStatus.Preparing,
            SlotState.WaitingForFood => StallView.CardStatus.Waiting,
            _ => StallView.CardStatus.None,
        };

        if (slot.RequestedOrder is not OrderTicket order)
            return new StallView.OrderCard(status, 0, false, false, false);

        return new StallView.OrderCard(status, order.SiomaiCount,
                                       Soy: order.Kind is OrderKind.Soy or OrderKind.SoyAndChili,
                                       Calamansi: order.Kind == OrderKind.Calamansi,
                                       Chili: order.Kind == OrderKind.SoyAndChili);
    }

    public override void _ExitTree()
    {
        if (_game != null)
        {
            _game.DayManager.PhaseChanged -=
                OnCorePhaseChanged;
        }
    }
}
