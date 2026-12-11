using Godot;

namespace Siomaian.Views;

/// <summary>
/// Display-only customer actor for the main service view.
/// </summary>
public partial class CustomerView : Node2D
{
    private const float BarWidth = 20f;
    private const int FrameWidth = 32;
    private const int FrameHeight = 48;

    /// <summary>Raised once when patience reaches 0 while waiting for service.</summary>
    public event Action<CustomerView>? RanOutOfPatience;

    private readonly Queue<Vector2> _waypoints = new();

    private Texture2D? _texture;
    private Color _tint = Colors.White;
    private float _speed = 40f;
    private float _maxPatience = 15f;

    private Sprite2D _sprite = null!;
    private ColorRect _barBack = null!;
    private ColorRect _barFill = null!;

    private float _patience;
    private float _walkTime;
    private bool _hasAcceptedOrder;
    private bool _isLeaving;

    /// <summary>True while the customer still has points to walk to.</summary>
    public bool IsMoving => _waypoints.Count > 0;

    /// <summary>
    /// Call before adding the customer to the scene. <paramref name="tint"/>
    /// colours the sprite, so a regular looks the same on every visit.
    /// </summary>
    public void Setup(Texture2D texture, float speed, float maxPatience, Color? tint = null)
    {
        _texture = texture;
        _speed = speed;
        _maxPatience = maxPatience;
        _tint = tint ?? Colors.White;
    }

    public override void _Ready()
    {
        _patience = _maxPatience;

        // The node's position is the customer's FEET (bottom centre of the
        // sprite), so growing and y-sorting both happen around the feet.
        // Sprite sheet: frame 0 = idle, frame 1 = happy.
        _sprite = new Sprite2D
        {
            Texture = _texture,
            Hframes = 2,
            Frame = 0,
            Centered = false,
            Offset = new Vector2(-FrameWidth / 2, -FrameHeight),
            SelfModulate = _tint,
        };
        AddChild(_sprite);

        _barBack = new ColorRect
        {
            Size = new Vector2(BarWidth + 2, 4),
            Color = new Color(0.1f, 0.1f, 0.1f),
            Visible = false,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _barFill = new ColorRect
        {
            Size = new Vector2(BarWidth, 2),
            Position = new Vector2(1, 1),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _barBack.AddChild(_barFill);
        AddChild(_barBack);

        UpdateDepth();
    }

    /// <summary>Replaces the current path with the given points, walked in order.</summary>
    public void WalkTo(params Vector2[] points)
    {
        _waypoints.Clear();
        foreach (Vector2 point in points)
            _waypoints.Enqueue(point);
    }

    /// <summary>Starts the customer's patience clock when their order is accepted.</summary>
    public void BeginPatience()
    {
        if (_isLeaving || _hasAcceptedOrder)
            return;

        _hasAcceptedOrder = true;
        _patience = _maxPatience;
        _barBack.Visible = true;
    }


    public void ShowMeter(int percentage)
    {
        if (_isLeaving)
            return;

        _barBack.Visible = true;

        float ratio = Mathf.Clamp(
            percentage / 100f,
            0f,
            1f);

        SetBarRatio(ratio);
    }

    public void HideMeter()
    {
        _barBack.Visible = false;
    }

    private void SetBarRatio(float ratio)
    {
        _barFill.Size = new Vector2(
            Mathf.Round(BarWidth * ratio), 2);

        _barFill.Color = ratio > 0.5f
            ? new Color(0.35f, 0.8f, 0.35f)
            : ratio > 0.25f
                ? new Color(0.95f, 0.8f, 0.25f)
                : new Color(0.9f, 0.3f, 0.25f);
    }

    /// <summary>Shows a reaction without starting the departure path yet.</summary>
    public void React(bool happy)
    {
        if (_isLeaving)
            return;

        _isLeaving = true;
        _barBack.Visible = false;

        if (happy)
            _sprite.Frame = 1;
        else
            Modulate = new Color(1f, 0.55f, 0.55f);
    }

    /// <summary>Walks away along the given path, then disappears.</summary>
    public void Leave(bool happy, params Vector2[] path)
    {
        React(happy);
        WalkTo(path);
    }

    
    public void LeaveNeutral(params Vector2[] path)
    {
        _isLeaving = true;

        _barBack.Visible = false;

        _sprite.Frame = 0;

        Modulate = Colors.White;

        WalkTo(path);
    }


    /// <summary>True if a screen point is on this customer's body.</summary>
    public bool ContainsGlobalPoint(Vector2 point) =>
        new Rect2(-FrameWidth / 2, -FrameHeight, FrameWidth, FrameHeight).HasPoint(ToLocal(point));

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        Move(dt);
        UpdateDepth();
        DrainPatience(dt);
    }

    private void Move(float dt)
    {
        if (!IsMoving)
        {
            _walkTime = 0;
            _sprite.Position = Vector2.Zero;
            return;
        }

        // Closer customers (bigger) cover more screen pixels per second.
        Vector2 target = _waypoints.Peek();
        Position = Position.MoveToward(target, _speed * Scale.X * dt);

        // Small hop while walking: 0 to 2 screen pixels, about 3 steps per second.
        _walkTime += dt;
        float hop = Mathf.Round(Mathf.Abs(Mathf.Sin(_walkTime * 10f)) * 2f);
        _sprite.Position = new Vector2(0, -hop / Scale.Y);

        if (Position.IsEqualApprox(target))
        {
            _waypoints.Dequeue();

            if (_isLeaving && !IsMoving)
                QueueFree();
        }
    }

    /// <summary>Size follows how far down the screen the feet are, which fakes depth.</summary>
    private void UpdateDepth()
    {
        float scale = MainView.DepthScale(Position.Y);
        Scale = new Vector2(scale, scale);

        // Keep the patience bar the same size on screen, just above the head.
        _barBack.Scale = Vector2.One / scale;
        _barBack.Position = new Vector2(-(BarWidth + 2) / 2 / scale, -FrameHeight - 7 / scale);
    }

    
    
    
    private void DrainPatience(float dt)
    {
        if (!_hasAcceptedOrder || _isLeaving)
            return;

        _patience = Mathf.Max(0, _patience - dt);

        float ratio = _patience / _maxPatience;

        SetBarRatio(ratio);

        if (_patience <= 0)
            RanOutOfPatience?.Invoke(this);
    }
}
