using Godot;

namespace Siomaian.Views;

/// <summary>
/// Main behind-the-counter service view.
/// Three fixed counter slots can each hold an independent customer order.
/// Game rules remain in Siomaian.Core; this view currently provides the
/// playable interaction shell for implementing the real service systems.
/// </summary>
public partial class MainView : Node2D
{
    private enum CustomerState
    {
        Empty,
        Arriving,
        WaitingToOrder,
        Ordering,
        WaitingForFood,
        Leaving,
    }

    private enum OrderKind
    {
        Soy,
        Calamansi,
        SoyAndChili,
    }

    private readonly record struct OrderTicket(OrderKind Kind, int SiomaiCount, string Description);

    private sealed class ServiceSlot
    {
        public ServiceSlot(int index, Vector2 position)
        {
            Index = index;
            Position = position;
            State = CustomerState.Empty;
        }

        public int Index { get; }
        public Vector2 Position { get; }
        public CustomerView? Customer { get; set; }
        public CustomerState State { get; set; }
        public OrderTicket? RequestedOrder { get; set; }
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

    public override void _Ready()
    {
        _people = GetNode<Node2D>("People");
        _stall = GetNode<StallView>("Stall");
        _hud = GetNode<Label>("Hud");
        _interactionStatus = GetNode<Label>("InteractionStatus");
        _orderLabel = GetNode<Label>("OrderLabel");
        _prepLabel = GetNode<Label>("PrepLabel");
        _rng.Randomize();

        FillEmptySlots(force: true);
        UpdateHud();
        UpdateInteractionHud();
    }

    public override void _Process(double delta)
    {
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

    private void FillEmptySlots(bool force)
    {
        if (!force && !_autoRefill)
            return;

        foreach (ServiceSlot slot in _slots)
        {
            if (slot.State == CustomerState.Empty)
                SpawnCustomer(slot);
        }
    }

    private void SpawnIntoFirstEmptySlot()
    {
        foreach (ServiceSlot slot in _slots)
        {
            if (slot.State == CustomerState.Empty)
            {
                SpawnCustomer(slot);
                return;
            }
        }
    }

    private void SpawnCustomer(ServiceSlot slot)
    {
        if (slot.State != CustomerState.Empty)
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
        slot.State = CustomerState.Arriving;
        slot.RequestedOrder = null;
        _people.AddChild(customer);

        customer.WalkTo(new Vector2(slot.Position.X, BackY), slot.Position);
        UpdateHud();
    }

    private void UpdateArrivals()
    {
        foreach (ServiceSlot slot in _slots)
        {
            if (slot.State != CustomerState.Arriving || slot.Customer is null)
                continue;

            if (slot.Customer.IsMoving)
                continue;

            slot.State = CustomerState.WaitingToOrder;
            UpdateHud();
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
                if (slot.State == CustomerState.Ordering && slot.Customer is not null)
                    slot.State = CustomerState.WaitingForFood;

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
                if (slot.State == CustomerState.WaitingForFood && slot.RequestedOrder is OrderTicket order)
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

    private void HandleCustomerClick(int slotIndex)
    {
        ServiceSlot slot = _slots[slotIndex];
        if (slot.Customer is null || slot.State is CustomerState.Arriving or CustomerState.Leaving)
            return;

        _selectedSlotIndex = slotIndex;

        if (slot.State == CustomerState.WaitingToOrder)
        {
            if (_orderingSlotIndex is not null)
            {
                _interactionStatus.Text = "Finish revealing the current order first.";
                return;
            }

            AcceptOrder(slot);
            return;
        }

        if (slot.State == CustomerState.WaitingForFood && IsPreparedFor(slot))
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
        slot.State = CustomerState.Ordering;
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
        if (slot.State != CustomerState.WaitingForFood || slot.RequestedOrder is null)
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
        if (slot.State != CustomerState.WaitingForFood || !IsPreparedFor(slot))
            return;

        ServeSlot(slot);
    }

    private void ServeSlot(ServiceSlot slot)
    {
        CustomerView? customer = slot.Customer;
        if (customer is null)
            return;

        customer.RanOutOfPatience -= OnRanOutOfPatience;
        slot.State = CustomerState.Leaving;
        customer.Leave(happy: true,
                       new Vector2(customer.Position.X - 30f, DepartureY),
                       new Vector2(DepartureExitX, DepartureY));

        _served++;
        ClearPreparedOrderFor(slot.Index);
        ClearSelectionFor(slot.Index);
        slot.Customer = null;
        slot.RequestedOrder = null;
        slot.State = CustomerState.Empty;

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
        slot.State = CustomerState.Leaving;
        customer.Leave(happy: false,
                       new Vector2(customer.Position.X - 30f, DepartureY),
                       new Vector2(DepartureExitX, DepartureY));

        ClearPreparedOrderFor(slotIndex);
        ClearSelectionFor(slotIndex);
        slot.Customer = null;
        slot.RequestedOrder = null;
        slot.State = CustomerState.Empty;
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
            if (customer is not null && _slots[i].State is not CustomerState.Arriving and not CustomerState.Leaving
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
                case CustomerState.WaitingToOrder:
                    _interactionStatus.Text = $"Slot {selectedIndex + 1} is ready. Click again to take the order.";
                    _prepLabel.Text = "Prep: select an ordered customer";
                    break;
                case CustomerState.WaitingForFood:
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
            CustomerState.WaitingToOrder => StallView.CardStatus.WantsToOrder,
            CustomerState.Ordering => StallView.CardStatus.Ordering,
            CustomerState.WaitingForFood when _preparedSlotIndex == slot.Index => StallView.CardStatus.Ready,
            CustomerState.WaitingForFood when _preparingSlotIndex == slot.Index => StallView.CardStatus.Preparing,
            CustomerState.WaitingForFood => StallView.CardStatus.Waiting,
            _ => StallView.CardStatus.None,
        };

        if (slot.RequestedOrder is not OrderTicket order)
            return new StallView.OrderCard(status, 0, false, false, false);

        return new StallView.OrderCard(status, order.SiomaiCount,
                                       Soy: order.Kind is OrderKind.Soy or OrderKind.SoyAndChili,
                                       Calamansi: order.Kind == OrderKind.Calamansi,
                                       Chili: order.Kind == OrderKind.SoyAndChili);
    }
}
