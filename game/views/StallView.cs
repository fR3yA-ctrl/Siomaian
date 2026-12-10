using System.Collections.Generic;

using Godot;

using Siomaian.Core;

namespace Siomaian.Views;

/// <summary>
/// Draws the stall in front of the customers: awning, counter, steamer, siomai
/// tray, condiments, ingredient bins, one paper boat per counter slot and each
/// customer's order card. Display only: MainView decides what each slot shows
/// and calls <see cref="SetSlot"/> every frame. In core mode it also calls
/// <see cref="SetStations"/>, so the steamer, tray, calamansi bin and soy
/// bottle show what the core holds; otherwise they keep a decorative look.
/// [Tool] makes Godot run this script in the editor too, so the stall shows
/// while you edit main.tscn, not only when the game runs.
/// </summary>
[Tool]
public partial class StallView : Node2D
{
    /// <summary>What a customer's card shows, from first arriving to being served.</summary>
    public enum CardStatus
    {
        None,
        WantsToOrder,
        Ordering,
        Waiting,
        Preparing,
        Ready,
    }

    /// <summary>
    /// One customer's card: their status and, once ordered, what they asked
    /// for. A regular's card has a gold band along the top.
    /// </summary>
    public readonly record struct OrderCard(CardStatus Status, int SiomaiCount, bool Soy, bool Calamansi, bool Chili,
                                            bool Regular = false);

    private static readonly Color RegularGold = new(0.93f, 0.72f, 0.15f);

    /// <summary>
    /// What the stations hold, copied from the core each frame. Only drawn,
    /// never changed here: the core decides cooking, stock and timing.
    /// </summary>
    public sealed record StationDisplay(
        int SteamerPieces,
        CookingState SteamerState,
        float SteamerElapsed,
        float CookingTime,
        float OvercookTime,
        IReadOnlyList<CookingState> TraySiomai,
        int TrayCapacity,
        int CalamansiHalves,
        int CalamansiCapacity,
        int SoyServings,
        int SoyCapacity,
        int TrayArriving = 0);

    // ---- Layout, in pixels of the 480x270 game screen ----
    public const int SlotCount = 3;
    private const int AwningHeight = 14;
    private const int AwningEdge = 3;
    private const int PostWidth = 6;
    private const int CounterBackEdgeY = 116;   // customer-facing edge; customers are hidden below it
    private const int CounterTopY = 120;        // countertop starts (after a 4 px lip)
    private const int CounterTopFrontY = 228;   // vendor-side edge: 108 px deep
    private const int CounterFrontY = 232;      // counter front with the ingredient bins: 38 px

    /// <summary>Open siomai tray. Clicking it starts preparing an order.</summary>
    public static readonly Rect2I TrayRect = new(176, 166, 120, 60);

    public static readonly Rect2I SteamerRect =
    new(12, 148, 96, 78);
    public static readonly Rect2I ChiliJarRect =
    new(382, 160, 48, 66);
    public static readonly Rect2I SoyBottleRect =
    new(440, 140, 30, 86);
    public static readonly Rect2I CalamansiBinRect =
    new(116, 235, 58, 32);
    private static readonly Rect2I PusoBinRect = new(302, 235, 58, 32);
    private static readonly Vector2I BoatStackCentre = new(339, 200);
    private const int BoatCentreY = 140;    // the boats sit along the customer-facing edge

    // Siomai packing: worked out from the visible size of the siomai sprite.
    private const int TrayGap = 2;            // gap between siomai side by side in the tray
    private const int BoatUsableWidth = 80;   // length of a boat that siomai can fill
    private const int BoatFrontRow = 24;      // boat sprite rows 24 down: front lip and outer wall
    private const int BoatSiomaiFootRow = 27; // siomai feet sit just behind the front lip

    // Order card, beside each customer's head.
    private const int CardOffsetX = 35;       // from the slot centre to the card's left edge
    private const int CardTopY = 52;
    private const int CardWidth = 32;
    private const int CardHeight = 60;

    // Drop shadow: the sprite's own shape in see-through black, nudged down and right.
    private static readonly Vector2 ShadowOffset = new(2, 3);
    private static readonly Color ShadowColour = new(0f, 0f, 0f, 0.2f);

    private static readonly Color Paper = new(0.98f, 0.97f, 0.93f);
    private static readonly Color Ink = new(0.35f, 0.2f, 0.12f);

    // Where each slot's boat and card go. MainView sets these when the game
    // runs; the starting values are for the editor, where MainView doesn't run.
    private readonly int[] _slotX = { 140, 240, 340 };
    private readonly OrderCard[] _cards = new OrderCard[SlotCount];
    private readonly int[] _boatSiomai = new int[SlotCount];
    // Condiments on each boat's plate, drawn with the order card's icons.
    private readonly OrderCard[] _boatExtras = new OrderCard[SlotCount];
    // The last siomai of each boat still flying there: laid out, not drawn yet.
    private readonly int[] _boatSiomaiArriving = new int[SlotCount];
    private int _selectedSlot = -1;

    // Ingredients held or flying above the stall (core mode), drawn last.
    private readonly List<FloatingIngredient> _floating = new();

    // While an ingredient is held: the boats it can go on (bit per slot)
    // and the one under the cursor, or -1.
    private int _dropTargets;
    private int _dropHover = -1;

    private static readonly Color DropTargetColour = new(0.55f, 0.92f, 0.45f);

    // Null until MainView passes core state (legacy mode and the editor):
    // the stations then keep their decorative look.
    private StationDisplay? _stations;

    // A cooked batch with this many seconds or fewer before it overcooks
    // is shown as burning soon.
    private const float BurningSoonSeconds = 10f;

    /// <summary>Slot whose boat is outlined as the order being prepared, or -1 for none.</summary>
    public int SelectedSlot
    {
        get => _selectedSlot;
        set
        {
            if (_selectedSlot == value)
                return;

            _selectedSlot = value;
            QueueRedraw();
        }
    }

    private Texture2D _siomai = null!;
    private Rect2I _siomaiVisible;
    private Texture2D _boat = null!;
    private Texture2D _boatStack = null!;
    private Texture2D _calamansiHalf = null!;
    private Texture2D _calamansiIcon = null!;
    private Font _font = null!;

    public override void _Ready()
    {
        _siomai = GD.Load<Texture2D>("res://assets/sprites/food/siomai_32px.png");
        // The sprite has empty space around it; packing uses only the visible part.
        _siomaiVisible = _siomai.GetImage().GetUsedRect();
        _boat = GD.Load<Texture2D>("res://assets/sprites/food/paper_boat_empty_92x34.png");
        _boatStack = GD.Load<Texture2D>("res://assets/sprites/food/paper_boat_stack_80x34.png");
        _calamansiHalf = GD.Load<Texture2D>("res://assets/sprites/food/calamansi_half_16x14.png");
        _calamansiIcon = GD.Load<Texture2D>("res://assets/sprites/food/calamansi_half_12x10.png");
        _font = ThemeDB.FallbackFont;
    }

    /// <summary>
    /// Sets what one counter slot shows: its card, the siomai in its boat and,
    /// optionally, which condiments are on the boat's plate.
    /// </summary>
    public void SetSlot(int index, float centreX, OrderCard card, int boatSiomai,
                        bool boatSoy = false, bool boatCalamansi = false, bool boatChili = false,
                        int boatSiomaiArriving = 0)
    {
        _slotX[index] = Mathf.RoundToInt(centreX);
        _cards[index] = card;
        _boatSiomai[index] = boatSiomai;
        _boatSiomaiArriving[index] = Mathf.Clamp(boatSiomaiArriving, 0, Mathf.Max(0, boatSiomai));
        _boatExtras[index] = new OrderCard(CardStatus.None, 0, boatSoy, boatCalamansi, boatChili);
        QueueRedraw();
    }

    /// <summary>Shows the stations' real contents (core mode).</summary>
    public void SetStations(StationDisplay stations)
    {
        _stations = stations;
        QueueRedraw();
    }

    /// <summary>The ingredients held or in flight, drawn above everything else.</summary>
    public void SetFloating(IReadOnlyList<FloatingIngredient> items)
    {
        _floating.Clear();
        _floating.AddRange(items);
        QueueRedraw();
    }

    /// <summary>
    /// Outlines the boats a held ingredient can go on (bit i for slot i),
    /// the one under the cursor more strongly. 0 for none.
    /// </summary>
    public void SetDropTargets(int slots, int hovered)
    {
        _dropTargets = slots;
        _dropHover = hovered;
        QueueRedraw();
    }

    // ------------------------------------------------ where things are drawn
    // Centres of drawn ingredients, so a flight starts and lands where the
    // ingredient is (or will be) drawn. Same layout as the drawing code.

    /// <summary>Centre of the <paramref name="index"/>th of <paramref name="count"/> siomai in the steamer.</summary>
    public Vector2 SteamerSiomaiCentre(int index, int count) =>
        SiomaiCentre(SteamerSiomaiFoot(index, count));

    /// <summary>Centre of the <paramref name="index"/>th of <paramref name="count"/> siomai in the serving tray.</summary>
    public Vector2 TraySiomaiCentre(int index, int count) =>
        SiomaiCentre(TraySiomaiFoot(index, count));

    /// <summary>Centre of the <paramref name="index"/>th of <paramref name="count"/> siomai in a slot's boat.</summary>
    public Vector2 BoatSiomaiCentre(int slot, int index, int count) =>
        SiomaiCentre(BoatSiomaiFoot(_slotX[slot], index, count));

    /// <summary>Where the condiments sit on a slot's boat (its front lip).</summary>
    public Vector2 BoatCondimentCentre(int slot) =>
        new(_slotX[slot], BoatCentreY - _boat.GetHeight() / 2 + BoatFrontRow + 5);

    /// <summary>Where an ingredient is taken from, and goes back to.</summary>
    public static Vector2 StationCentre(Ingredient kind) => kind switch
    {
        Ingredient.Siomai => ((Rect2)TrayRect).GetCenter(),
        Ingredient.Calamansi => ((Rect2)CalamansiBinRect).GetCenter(),
        Ingredient.SoySauce => new Vector2(SoyBottleRect.Position.X + SoyBottleRect.Size.X / 2, SoyBottleRect.Position.Y + 24),
        _ => new Vector2(ChiliJarRect.Position.X + ChiliJarRect.Size.X / 2, ChiliJarRect.Position.Y + 12),
    };

    private Vector2 SiomaiCentre(Vector2I foot) => new(foot.X, foot.Y - _siomaiVisible.Size.Y / 2);

    /// <summary>X of the <paramref name="i"/>th of <paramref name="count"/> things in a row centred on <paramref name="cx"/>.</summary>
    private static int RowX(int cx, int count, int spacing, int i) =>
        cx - spacing * (count - 1) / 2 + i * spacing;

    private Vector2I BoatSiomaiFoot(int cx, int index, int count)
    {
        int w = _siomaiVisible.Size.X;
        int spacing = count <= 1 ? 0 : Mathf.Min(w - 1, (BoatUsableWidth - w) / (count - 1));
        int footY = (int)TopLeftFromCentre(_boat, new Vector2I(cx, BoatCentreY)).Y + BoatSiomaiFootRow;
        return new Vector2I(RowX(cx, count, spacing, index), footY);
    }

    private static Vector2I SteamerSiomaiFoot(int index, int count)
    {
        count = Mathf.Clamp(count, 1, SteamerPiecesPerRow * 2);
        int back = Mathf.Min(count, SteamerPiecesPerRow);
        Rect2I r = SteamerRect;
        int cx = r.Position.X + r.Size.X / 2, lidY = r.Position.Y + SteamerRimRadiusY;

        return index < back
            ? new Vector2I(RowX(cx, back, SteamerBackSpacing, index), lidY + 4)
            : new Vector2I(RowX(cx, count - back, SteamerFrontSpacing, index - back), lidY + 18);
    }

    /// <summary>
    /// The serving tray's layout for <paramref name="count"/> siomai: two
    /// staggered rows. Up to 7 use the decorative tray's spacing; more
    /// squeeze closer together, so a full tray of 16 fits in two rows of 8.
    /// </summary>
    private (int Back, int Spacing, int BackFoot, int FrontFoot, int Cx) TrayLayout(int count)
    {
        Rect2I r = TrayRect;
        int w = r.Size.X, innerWidth = w - 6;
        int faceTop = r.End.Y - TraySideHeight;
        int spacing = _siomaiVisible.Size.X + TrayGap;
        int backCapacity = Mathf.Max(1, (innerWidth - _siomaiVisible.Size.X) / spacing + 1);
        int frontFoot = faceTop + 2, backFoot = frontFoot - _siomaiVisible.Size.Y + 2;

        int back;
        if (count <= backCapacity * 2 - 1)
        {
            back = Mathf.Min(count, backCapacity);
        }
        else
        {
            back = (count + 1) / 2;
            spacing = Mathf.Min(spacing, (innerWidth - _siomaiVisible.Size.X) / (back - 1));
        }

        return (back, spacing, backFoot, frontFoot, r.Position.X + w / 2);
    }

    private Vector2I TraySiomaiFoot(int index, int count)
    {
        (int back, int spacing, int backFoot, int frontFoot, int cx) = TrayLayout(Mathf.Max(1, count));

        return index < back
            ? new Vector2I(RowX(cx, back, spacing, index), backFoot)
            : new Vector2I(RowX(cx, count - back, spacing, index - back), frontFoot);
    }

    /// <summary>Screen area of the paper boat in front of the slot centred on <paramref name="centreX"/>.</summary>
    public Rect2 BoatRect(float centreX) =>
        new(TopLeftFromCentre(_boat, new Vector2I(Mathf.RoundToInt(centreX), BoatCentreY)), _boat.GetSize());

    public override void _Draw()
    {
        DrawAwning();
        DrawCounter();

        // Back to front, so nearer things cover farther ones.
        for (int i = 0; i < SlotCount; i++)
            DrawBoatWithSiomai(_slotX[i], _boatSiomai[i], _boatSiomaiArriving[i]);
        DrawSoyBottle();
        DrawBoatStack();
        DrawTray();
        DrawChiliJar();
        DrawSteamer();
        DrawBins();

        for (int i = 0; i < SlotCount; i++)
            DrawBoatExtras(_slotX[i], _boatExtras[i]);

        if (_stations != null)
            DrawStationIndicators(_stations);

        if (_selectedSlot >= 0 && _selectedSlot < SlotCount)
            DrawRect(BoatRect(_slotX[_selectedSlot]), new Color(1f, 0.85f, 0.2f), filled: false, width: 1f);

        DrawDropTargets();

        for (int i = 0; i < SlotCount; i++)
            DrawOrderCard(_slotX[i] + CardOffsetX, CardTopY, _cards[i]);

        // Above everything, so a moving ingredient is never hidden.
        foreach (FloatingIngredient item in _floating)
            DrawFloating(item);
    }

    /// <summary>
    /// Boats a held ingredient can go on: a green outline just outside the
    /// boat (clear of the selection outline), doubled under the cursor.
    /// </summary>
    private void DrawDropTargets()
    {
        if (_dropTargets == 0)
            return;

        for (int i = 0; i < SlotCount; i++)
        {
            if ((_dropTargets & (1 << i)) == 0)
                continue;

            var boat = new Rect2I((Vector2I)BoatRect(_slotX[i]).Position, (Vector2I)_boat.GetSize());
            Outline(boat.Grow(2), DropTargetColour);
            if (i == _dropHover)
                Outline(boat.Grow(3), DropTargetColour);
        }
    }

    /// <summary>
    /// A held or flying ingredient, centred on its position and snapped to
    /// whole pixels, with the same drop shadow as the stall's other sprites.
    /// Soy sauce and chili use the order card's icons at twice the size.
    /// </summary>
    private void DrawFloating(FloatingIngredient item)
    {
        var c = new Vector2I(Mathf.RoundToInt(item.Centre.X), Mathf.RoundToInt(item.Centre.Y));

        switch (item.Kind)
        {
            case Ingredient.Siomai:
            {
                var foot = new Vector2I(c.X, c.Y + _siomaiVisible.Size.Y / 2);
                DrawSiomai(foot + (Vector2I)ShadowOffset, ShadowColour);
                DrawSiomai(foot, SiomaiTint(item.State));
                break;
            }
            case Ingredient.Calamansi:
            {
                Vector2 topLeft = c - _calamansiHalf.GetSize() / 2;
                DrawTexture(_calamansiHalf, topLeft + ShadowOffset, ShadowColour);
                DrawTexture(_calamansiHalf, topLeft);
                break;
            }
            case Ingredient.SoySauce:
                DrawLargeIcon(new Vector2I(c.X - SoyIconWidth, c.Y - SoyIconHeight), DrawSoyIcon);
                break;
            default:
                DrawLargeIcon(new Vector2I(c.X - ChiliIconSize, c.Y - ChiliIconSize), DrawChiliIcon);
                break;
        }
    }

    /// <summary>Draws a card icon at twice its size (whole pixels), with a shadow.</summary>
    private void DrawLargeIcon(Vector2I topLeft, System.Action<int, int, Color?> draw)
    {
        DrawSetTransform(topLeft + ShadowOffset, 0f, new Vector2(2f, 2f));
        draw(0, 0, ShadowColour);
        DrawSetTransform(topLeft, 0f, new Vector2(2f, 2f));
        draw(0, 0, null);
        DrawSetTransform(Vector2.Zero);
    }

    /// <summary>A one-pixel outline inside <paramref name="r"/>, drawn as filled rows so it stays crisp.</summary>
    private void Outline(Rect2I r, Color colour)
    {
        Fill(r.Position.X, r.Position.Y, r.Size.X, 1, colour);
        Fill(r.Position.X, r.End.Y - 1, r.Size.X, 1, colour);
        Fill(r.Position.X, r.Position.Y + 1, 1, r.Size.Y - 2, colour);
        Fill(r.End.X - 1, r.Position.Y + 1, 1, r.Size.Y - 2, colour);
    }

    /// <summary>Condiment icons on a boat's front lip, using the order card's icons.</summary>
    private void DrawBoatExtras(int cx, OrderCard extras)
    {
        if (!extras.Soy && !extras.Calamansi && !extras.Chili)
            return;

        int frontY = BoatCentreY - _boat.GetHeight() / 2 + BoatFrontRow;
        DrawExtras(cx - CardWidth / 2, frontY, extras);
    }

    // ---------------------------------------------------------------- stall

    private void DrawAwning()
    {
        Fill(0, 0, 480, AwningHeight, new Color(0.78f, 0.22f, 0.2f));
        Fill(0, AwningHeight, 480, AwningEdge, new Color(0.58f, 0.14f, 0.13f));

        int postTop = AwningHeight + AwningEdge, postHeight = CounterBackEdgeY - postTop;
        Fill(0, postTop, PostWidth, postHeight, new Color(0.4f, 0.26f, 0.15f));
        Fill(480 - PostWidth, postTop, PostWidth, postHeight, new Color(0.4f, 0.26f, 0.15f));
    }

    private void DrawCounter()
    {
        Fill(0, CounterBackEdgeY, 480, CounterTopY - CounterBackEdgeY, new Color(0.44f, 0.28f, 0.16f));
        Fill(0, CounterTopY, 480, CounterTopFrontY - CounterTopY, new Color(0.78f, 0.59f, 0.38f));
        for (int y = CounterTopY + 18; y < CounterTopFrontY; y += 18)
            Fill(0, y, 480, 1, new Color(0.72f, 0.53f, 0.33f));   // board seams

        Fill(0, CounterTopFrontY, 480, CounterFrontY - CounterTopFrontY, new Color(0.72f, 0.52f, 0.32f));
        Fill(0, CounterTopFrontY, 480, 1, new Color(0.91f, 0.73f, 0.49f));
        Fill(0, CounterFrontY, 480, 270 - CounterFrontY, new Color(0.55f, 0.36f, 0.2f));
        for (int x = 40; x < 480; x += 40)
            Fill(x, CounterFrontY + 2, 1, 270 - CounterFrontY - 2, new Color(0.5f, 0.32f, 0.18f));
    }

    /// <summary>
    /// Draws a boat, the siomai in a row inside it, then the boat's front lip
    /// again on top, so the siomai look like they sit inside.
    /// </summary>
    private void DrawBoatWithSiomai(int cx, int siomaiCount, int arriving)
    {
        Vector2 topLeft = TopLeftFromCentre(_boat, new Vector2I(cx, BoatCentreY));
        DrawTexture(_boat, topLeft + ShadowOffset, ShadowColour);
        DrawTexture(_boat, topLeft);
        if (siomaiCount <= 0)
            return;

        // Side by side if they fit, overlapping a little if not. Siomai
        // still flying here keep their place but aren't drawn yet.
        for (int i = 0; i < siomaiCount - arriving; i++)
            DrawSiomai(BoatSiomaiFoot(cx, i, siomaiCount));

        int rows = _boat.GetHeight() - BoatFrontRow;
        DrawTextureRectRegion(_boat,
            new Rect2(topLeft.X, topLeft.Y + BoatFrontRow, _boat.GetWidth(), rows),
            new Rect2(0, BoatFrontRow, _boat.GetWidth(), rows));
    }

    private void DrawBoatStack()
    {
        Vector2 topLeft = TopLeftFromCentre(_boatStack, BoatStackCentre);
        DrawTexture(_boatStack, topLeft + ShadowOffset, ShadowColour);
        DrawTexture(_boatStack, topLeft);
    }

    private void DrawTray()
    {
        // Open holding tray seen from above, with two staggered rows of siomai.
        Rect2I r = TrayRect;
        int x = r.Position.X, w = r.Size.X, top = r.Position.Y, bottom = r.End.Y;
        int faceTop = bottom - TraySideHeight;

        Fill(x + 3, bottom, w, 3, new Color(0f, 0f, 0f, 0.2f));
        Fill(x, top, w, faceTop - top, new Color(0.9f, 0.91f, 0.93f));
        Fill(x + 3, top + 3, w - 6, faceTop - top - 4, new Color(0.45f, 0.47f, 0.5f));

        // As many as fit across the back, one fewer in front shifted half a
        // siomai. The front row's bottoms tuck behind the tray side.
        int spacing = _siomaiVisible.Size.X + TrayGap;
        int backCount = Mathf.Max(1, (w - 6 - _siomaiVisible.Size.X) / spacing + 1);
        int frontFoot = faceTop + 2, backFoot = frontFoot - _siomaiVisible.Size.Y + 2;
        int cx = x + w / 2;

        if (_stations == null)
        {
            // Decorative: a full tray.
            DrawSiomaiRow(cx, backFoot, backCount, spacing);
            DrawSiomaiRow(cx, frontFoot, backCount - 1, spacing);
        }
        else
        {
            // Core mode: exactly the siomai in the serving tray.
            DrawTraySiomai(_stations.TraySiomai, _stations.TrayArriving);
        }

        Fill(x, faceTop, w, TraySideHeight, new Color(0.78f, 0.8f, 0.84f));
        Fill(x, faceTop - 1, w, 2, new Color(0.93f, 0.94f, 0.96f));

        if (_stations == null)
        {
            DrawCentredText("PREP", x, w, bottom - 3, new Color(0.45f, 0.47f, 0.5f));
        }
        else
        {
            int count = _stations.TraySiomai.Count, capacity = _stations.TrayCapacity;
            bool full = count >= capacity;
            DrawCentredText(full ? $"Serving tray full: {count}/{capacity}" : $"Serving tray: {count}/{capacity}",
                x, w, bottom - 3,
                full ? new Color(0.75f, 0.2f, 0.12f) : count > 0 ? Ink : new Color(0.33f, 0.35f, 0.39f));
        }
    }

    // At most this many tray siomai are drawn (a full tray); the label gives the exact count.
    private const int MaxTraySiomaiDrawn = Stall.TrayCapacity;
    private const int TraySideHeight = 14;

    /// <summary>
    /// The serving tray's siomai (see <see cref="TrayLayout"/>), first back
    /// row then front row, each in its own cooking state. The last
    /// <paramref name="arriving"/> are still flying in: laid out, not drawn yet.
    /// </summary>
    private void DrawTraySiomai(IReadOnlyList<CookingState> pieces, int arriving)
    {
        int count = Mathf.Min(pieces.Count, MaxTraySiomaiDrawn);
        int shown = count - Mathf.Clamp(arriving, 0, count);

        for (int i = 0; i < shown; i++)
            DrawSiomai(TraySiomaiFoot(i, count), SiomaiTint(pieces[i]));
    }

    private void DrawSteamer()
    {
        // Closed steamer seen from higher up: the lid takes most of the shape.
        // In core mode it is drawn open, showing the batch inside.
        Rect2I r = SteamerRect;
        int cx = r.Position.X + r.Size.X / 2, rx = r.Size.X / 2, ry = SteamerRimRadiusY;
        int lidY = r.Position.Y + ry, baseY = r.End.Y - ry;
        var metal = new Color(0.72f, 0.74f, 0.78f);
        var metalDark = new Color(0.56f, 0.58f, 0.63f);
        var metalLight = new Color(0.88f, 0.9f, 0.93f);

        FillEllipse(cx + 3, baseY + 4, rx + 3, ry, new Color(0f, 0f, 0f, 0.2f));
        FillEllipse(cx, baseY, rx, ry, metalDark);
        Fill(r.Position.X, lidY, r.Size.X, baseY - lidY, metal);
        FillEllipseFrontRim(cx, lidY + (baseY - lidY) / 2, rx, ry, 1, metalDark);
        Fill(r.Position.X - 4, lidY + 6, 4, 6, metalDark);   // handles
        Fill(r.End.X, lidY + 6, 4, 6, metalDark);

        if (_stations != null)
        {
            DrawOpenSteamerTop(_stations, cx, lidY, rx, ry, metalLight);
            return;
        }

        FillEllipse(cx, lidY, rx, ry, metalLight);
        FillEllipse(cx, lidY, rx - 4, ry - 3, metal);
        FillEllipse(cx, lidY - 2, rx - 18, ry - 11, metalLight);
        FillEllipse(cx, lidY - 4, 5, 3, metalDark);           // knob
        FillEllipse(cx, lidY - 5, 3, 2, metalLight);
    }

    /// <summary>
    /// The steamer without its lid: the rim, the basket and exactly the
    /// pieces in the batch (up to 8, back row of 4 first), tinted by their
    /// cooking state. The front of the rim is drawn again on top so the
    /// pieces sit inside. Steam rises while the batch is still raw.
    /// </summary>
    private void DrawOpenSteamerTop(StationDisplay s, int cx, int lidY, int rx, int ry, Color rim)
    {
        FillEllipse(cx, lidY, rx, ry, rim);
        FillEllipse(cx, lidY, rx - 4, ry - 3, new Color(0.55f, 0.44f, 0.28f));   // bamboo basket
        for (int dy = -14; dy <= 14; dy += 7)
        {
            int half = HalfWidth(rx - 6, ry - 4, dy);
            if (half > 0)
                Fill(cx - half, lidY + dy, half * 2, 1, new Color(0.47f, 0.37f, 0.23f));   // slats
        }

        int count = Mathf.Clamp(s.SteamerPieces, 0, SteamerPiecesPerRow * 2);
        int back = Mathf.Min(count, SteamerPiecesPerRow);
        Color tint = SiomaiTint(s.SteamerState);
        DrawSiomaiRow(cx, lidY + 4, back, SteamerBackSpacing, tint);
        DrawSiomaiRow(cx, lidY + 18, count - back, SteamerFrontSpacing, tint);

        FillEllipseFrontRim(cx, lidY, rx, ry, 4, rim);

        if (count > 0 && s.SteamerState == CookingState.Raw)
        {
            var steam = new Color(1f, 1f, 1f, 0.45f);
            FillEllipse(cx - 20, lidY - ry - 2, 6, 3, steam);
            FillEllipse(cx, lidY - ry - 5, 7, 3, steam);
            FillEllipse(cx + 20, lidY - ry - 2, 6, 3, steam);
        }
    }

    // A full batch of 8: two rows of 4, the back row a little narrower.
    private const int SteamerRimRadiusY = 26;
    private const int SteamerPiecesPerRow = 4;
    private const int SteamerBackSpacing = 18;
    private const int SteamerFrontSpacing = 17;

    /// <summary>Raw siomai look pinker, overcooked ones dark brown.</summary>
    private static Color SiomaiTint(CookingState state) => state switch
    {
        CookingState.Raw => new Color(1f, 0.8f, 0.78f),
        CookingState.Overcooked => new Color(0.55f, 0.4f, 0.32f),
        _ => Colors.White,
    };

    private void DrawChiliJar()
    {
        Rect2I r = ChiliJarRect;
        int cx = r.Position.X + r.Size.X / 2, rx = r.Size.X / 2, ry = 12;
        int topY = r.Position.Y + ry, baseY = r.End.Y - ry;

        FillEllipse(cx + 2, baseY + 3, rx + 2, ry, new Color(0f, 0f, 0f, 0.2f));
        FillEllipse(cx, baseY, rx, ry, new Color(0.62f, 0.16f, 0.1f));
        Fill(r.Position.X, topY, r.Size.X, baseY - topY, new Color(0.72f, 0.18f, 0.1f));
        Fill(r.Position.X, topY + 18, r.Size.X, 10, new Color(0.95f, 0.88f, 0.7f));     // label
        Fill(r.Position.X + 4, topY + 2, 2, baseY - topY, new Color(1f, 1f, 1f, 0.3f)); // glass shine
        FillEllipse(cx, topY, rx, ry, new Color(0.9f, 0.86f, 0.8f));
        FillEllipse(cx, topY, rx - 3, ry - 2, new Color(0.82f, 0.25f, 0.12f));
        foreach (Vector2I speck in new Vector2I[] { new(-10, -3), new(-4, 2), new(5, -4), new(11, 1), new(0, -1), new(-14, 3) })
            Fill(cx + speck.X, topY + speck.Y, 1, 1, new Color(0.98f, 0.65f, 0.22f));
        DrawLine(new Vector2(cx + 6, topY), new Vector2(cx + 18, topY - 20), new Color(0.82f, 0.84f, 0.87f), 2); // spoon
    }

    private void DrawSoyBottle()
    {
        Rect2I r = SoyBottleRect;
        int cx = r.Position.X + r.Size.X / 2, rx = r.Size.X / 2;
        int top = r.Position.Y, bottom = r.End.Y;
        var body = new Color(0.28f, 0.14f, 0.08f);
        var cap = new Color(0.8f, 0.2f, 0.15f);

        FillEllipse(cx + 2, bottom - 3, rx + 3, 6, new Color(0f, 0f, 0f, 0.2f));

        if (_stations == null)
        {
            // Decorative: a full bottle.
            FillEllipse(cx, bottom - 7, rx, 7, body);
            Fill(r.Position.X, top + 18, r.Size.X, bottom - 7 - (top + 18), body);
            FillEllipse(cx, top + 18, rx, 7, body);
        }
        else
        {
            // Core mode: see-through bottle filled to the servings poured in.
            var glass = new Color(0.66f, 0.6f, 0.54f);
            FillEllipse(cx, bottom - 7, rx, 7, glass);
            Fill(r.Position.X, top + 18, r.Size.X, bottom - 7 - (top + 18), glass);
            FillEllipse(cx, top + 18, rx, 7, glass);

            int servings = _stations.SoyServings, capacity = _stations.SoyCapacity;
            if (servings > 0 && capacity > 0)
            {
                float level = Mathf.Clamp((float)servings / capacity, 0f, 1f);
                int bodyHeight = bottom - 7 - (top + 18);
                int liquidTop = bottom - 7 - Mathf.RoundToInt(bodyHeight * level);
                FillEllipse(cx, bottom - 7, rx, 7, body);
                Fill(r.Position.X, liquidTop, r.Size.X, bottom - 7 - liquidTop, body);
                if (servings >= capacity)
                    FillEllipse(cx, top + 18, rx, 7, body);
            }
        }
        Fill(cx - 7, top + 10, 14, 8, cap);
        DrawColoredPolygon(new[] { new Vector2(cx - 4, top + 10), new Vector2(cx + 4, top + 10),
                                   new Vector2(cx + 1, top), new Vector2(cx - 1, top) }, cap);
        Fill(r.Position.X + 2, top + 34, r.Size.X - 4, 18, new Color(0.95f, 0.88f, 0.7f));
        DrawText("SOY", cx - 9, top + 47, new Color(0.6f, 0.15f, 0.1f));
        Fill(r.Position.X + 3, top + 20, 2, 50, new Color(1f, 1f, 1f, 0.25f));
    }

    private void DrawBins()
    {
        // Open ingredient bins set into the counter front, seen from above.
        DrawBin(CalamansiBinRect);
        DrawCalamansiHalves(CalamansiBinRect);

        DrawBin(PusoBinRect);
        for (int col = 0; col < 3; col++)
            DrawPuso(PusoBinRect.Position.X + 13 + col * 16, PusoBinRect.Position.Y + 20);
        for (int col = 0; col < 2; col++)
            DrawPuso(PusoBinRect.Position.X + 21 + col * 16, PusoBinRect.Position.Y + 12);
    }

    private void DrawBin(Rect2I r)
    {
        Fill(r.Position.X, r.Position.Y, r.Size.X, r.Size.Y, new Color(0.82f, 0.84f, 0.87f));
        Fill(r.Position.X + 2, r.Position.Y + 2, r.Size.X - 4, r.Size.Y - 4, new Color(0.36f, 0.3f, 0.26f));
    }

    /// <summary>
    /// Heaps calamansi halves in a bin: three overlapping rows, back row first,
    /// every other row shifted by half a calamansi so they don't line up.
    /// </summary>
    private void DrawCalamansiHalves(Rect2I bin)
    {
        int w = _calamansiHalf.GetWidth(), h = _calamansiHalf.GetHeight();
        int left = bin.Position.X + 2, top = bin.Position.Y + 2;
        int innerW = bin.Size.X - 4, innerH = bin.Size.Y - 4;
        const int rows = 3, columnStep = 12;
        int rowStep = (innerH - h) / (rows - 1);

        // Every place a half can go, back row first.
        var places = new List<Vector2I>();
        for (int row = 0; row < rows; row++)
        {
            int shift = row % 2 == 0 ? 0 : columnStep / 2;
            for (int x = left + shift; x + w <= left + innerW; x += columnStep)
                places.Add(new Vector2I(x, top + row * rowStep));
        }

        if (_stations == null)
        {
            // Decorative: a full bin.
            foreach (Vector2I place in places)
                DrawTexture(_calamansiHalf, place);
            return;
        }

        // Core mode: exactly the prepared halves. They fill the front row
        // first, so a few halves are easy to see; drawn back to front.
        int count = Mathf.Clamp(_stations.CalamansiHalves, 0, places.Count);
        var filled = new List<Vector2I>(places);
        filled.Sort((a, b) => a.Y != b.Y ? b.Y.CompareTo(a.Y) : a.X.CompareTo(b.X));   // front row first
        filled = filled.GetRange(0, count);
        filled.Sort((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
        foreach (Vector2I place in filled)
            DrawTexture(_calamansiHalf, place);
    }

    /// <summary>One puso: a woven diamond, 14 wide and 16 tall, centred on (cx, cy).</summary>
    private void DrawPuso(int cx, int cy)
    {
        var edge = new Color(0.5f, 0.45f, 0.22f);
        var leaf = new Color(0.82f, 0.78f, 0.48f);
        var weave = new Color(0.68f, 0.63f, 0.34f);

        for (int dy = -8; dy < 8; dy++)
        {
            int half = 7 - Mathf.FloorToInt(Mathf.Abs(dy + 0.5f) * 7f / 8f);
            if (half <= 0)
                continue;
            Fill(cx - half, cy + dy, half * 2, 1, edge);
            if (half > 1)
                Fill(cx - half + 1, cy + dy, half * 2 - 2, 1, leaf);
            for (int dx = -half + 1; dx < half - 1; dx++)
                if (((dx + dy) & 3) == 0 || ((dx - dy) & 3) == 0)
                    Fill(cx + dx, cy + dy, 1, 1, weave);
        }
        Fill(cx, cy - 12, 1, 4, edge);   // leaf tail
    }

    // ------------------------------------------------------ station labels
    // Drawn, not Controls, so they never catch the mouse.

    private enum SteamerLook
    {
        Empty,
        Cooking,
        Ready,
        BurningSoon,
        Burnt,
    }

    /// <summary>
    /// How the steamer label reads, from the core's state and times: the look,
    /// whole seconds left (to cooked, or to overcooked) and how full the bar is.
    /// </summary>
    private static (SteamerLook Look, int SecondsLeft, float Bar) DescribeSteamer(StationDisplay s)
    {
        if (s.SteamerPieces <= 0)
            return (SteamerLook.Empty, 0, 0f);

        switch (s.SteamerState)
        {
            case CookingState.Raw:
            {
                float left = Mathf.Max(0f, s.CookingTime - s.SteamerElapsed);
                return (SteamerLook.Cooking, Mathf.CeilToInt(left),
                        Mathf.Clamp(s.SteamerElapsed / s.CookingTime, 0f, 1f));
            }
            case CookingState.Cooked:
            {
                // The bar empties as the safe serving time runs out.
                float left = Mathf.Max(0f, s.OvercookTime - s.SteamerElapsed);
                float window = s.OvercookTime - s.CookingTime;
                float bar = window > 0f ? Mathf.Clamp(left / window, 0f, 1f) : 0f;
                return (left <= BurningSoonSeconds ? SteamerLook.BurningSoon : SteamerLook.Ready,
                        Mathf.CeilToInt(left), bar);
            }
            default:
                return (SteamerLook.Burnt, 0, 1f);
        }
    }

    private void DrawStationIndicators(StationDisplay s)
    {
        // Steamer: a coloured status strip and a bar, under the steamer.
        (SteamerLook look, int secondsLeft, float bar) = DescribeSteamer(s);
        (string text, Color colour, Color textColour) = look switch
        {
            SteamerLook.Cooking => ($"COOKING {secondsLeft} s", new Color(0.93f, 0.78f, 0.2f), Ink),
            SteamerLook.Ready => ("READY - Click to transfer", new Color(0.4f, 0.72f, 0.36f), Ink),
            SteamerLook.BurningSoon => ($"BURNING SOON {secondsLeft} s", new Color(0.95f, 0.55f, 0.15f), Ink),
            SteamerLook.Burnt => ("BURNT", new Color(0.8f, 0.18f, 0.12f), Colors.White),
            _ => ("EMPTY", new Color(0.42f, 0.42f, 0.42f), Colors.White),
        };

        // What a click on the steamer does now, under the bar.
        string action = look switch
        {
            SteamerLook.Empty => "Click to steam",
            SteamerLook.Cooking => $"{s.SteamerPieces} siomai cooking",
            SteamerLook.Ready => $"{s.SteamerPieces} siomai ready",
            SteamerLook.BurningSoon => "Click to transfer",
            _ => "Click to throw away",
        };

        const int stripX = 6, stripY = 235, stripW = 108, stripH = 11;
        Fill(stripX, stripY, stripW, stripH, colour);
        DrawCentredText(text, stripX, stripW, stripY + 9, textColour);

        const int barY = stripY + 14, barH = 4;
        Fill(stripX, barY, stripW, barH, new Color(0.3f, 0.19f, 0.1f));
        int filled = Mathf.RoundToInt(stripW * bar);
        if (filled > 0)
            Fill(stripX, barY, filled, barH, colour);

        DrawCentredText(action, stripX, stripW, barY + barH + 10, new Color(0.98f, 0.95f, 0.85f));

        // Calamansi: beside its bin. Soy sauce: under the bottle, at the right edge.
        var tagBack = new Color(0.25f, 0.15f, 0.08f, 0.85f);
        var tagText = new Color(0.98f, 0.95f, 0.85f);
        DrawTag($"Calamansi: {s.CalamansiHalves}/{s.CalamansiCapacity}",
                CalamansiBinRect.End.X + 4, 237, tagBack, tagText, alignRight: false);
        DrawTag($"Soy sauce: {s.SoyServings}/{s.SoyCapacity}",
                476, 237, tagBack, tagText, alignRight: true);
    }

    /// <summary>A small text tag on a dark backing, sized to its text.</summary>
    private void DrawTag(string text, int x, int y, Color background, Color textColour, bool alignRight)
    {
        int w = Mathf.CeilToInt(_font.GetStringSize(text, HorizontalAlignment.Left, -1, 8).X) + 6;
        int left = alignRight ? x - w : x;
        Fill(left, y, w, 11, background);
        DrawText(text, left + 3, y + 9, textColour);
    }

    // ---------------------------------------------------------- order cards

    private void DrawOrderCard(int x, int y, OrderCard card)
    {
        switch (card.Status)
        {
            case CardStatus.None:
                return;
            case CardStatus.WantsToOrder:
                DrawBubble(x, y, "!", new Color(0.85f, 0.45f, 0.1f), card.Regular);
                return;
            case CardStatus.Ordering:
                DrawBubble(x, y, "...", Ink, card.Regular);
                return;
        }

        DrawPaper(x, y, CardWidth, CardHeight);
        if (card.Regular)
            Fill(x + 1, y, CardWidth - 2, 3, RegularGold);

        // Siomai icon, count and extras.
        DrawSiomai(new Vector2I(x + CardWidth / 2, y + 26));
        DrawCentredText($"x{card.SiomaiCount}", x, CardWidth, y + 36, Ink);
        DrawExtras(x, y + 39, card);

        // Status strip along the bottom.
        (string text, Color colour) = card.Status switch
        {
            CardStatus.Preparing => ("PREP", new Color(0.95f, 0.75f, 0.25f)),
            CardStatus.Ready => ("OK", new Color(0.4f, 0.75f, 0.4f)),
            _ => ("WAIT", new Color(0.75f, 0.72f, 0.66f)),
        };
        Fill(x + 2, y + CardHeight - 11, CardWidth - 4, 9, colour);
        DrawCentredText(text, x, CardWidth, y + CardHeight - 4, new Color(1f, 1f, 1f));
    }

    /// <summary>Small speech bubble with one word, before the order is on a card.</summary>
    private void DrawBubble(int x, int y, string text, Color colour, bool regular)
    {
        const int w = 18, h = 16;
        DrawPaper(x, y + 6, w, h);
        if (regular)
            Fill(x + 1, y + 6, w - 2, 3, RegularGold);
        DrawCentredText(text, x, w, y + 18, colour);
    }

    /// <summary>A rectangle of card paper with cut corners and a pointer towards the customer.</summary>
    private void DrawPaper(int x, int y, int w, int h)
    {
        Fill(x + 1, y, w - 2, h, Paper);
        Fill(x, y + 1, w, h - 2, Paper);
        Fill(x - 3, y + 6, 3, 4, Paper);
    }

    /// <summary>Tiny icons for the condiments in an order, centred in a row.</summary>
    private void DrawExtras(int x, int y, OrderCard card)
    {
        const int soyW = 5, chiliW = 8, gap = 2;
        int calamansiW = _calamansiIcon.GetWidth();
        int total = (card.Soy ? soyW + gap : 0) + (card.Calamansi ? calamansiW + gap : 0) + (card.Chili ? chiliW + gap : 0) - gap;
        int left = x + (CardWidth - total) / 2;

        if (card.Soy)
        {
            DrawSoyIcon(left, y, null);
            left += soyW + gap;
        }
        if (card.Calamansi)
        {
            DrawTexture(_calamansiIcon, new Vector2(left, y));
            left += calamansiW + gap;
        }
        if (card.Chili)
            DrawChiliIcon(left, y, null);
    }

    private const int SoyIconWidth = 5, SoyIconHeight = 10, ChiliIconSize = 8;

    /// <summary>A tiny soy sauce bottle, 5x10, in one colour when <paramref name="shade"/> is given.</summary>
    private void DrawSoyIcon(int left, int y, Color? shade)
    {
        Fill(left + 1, y, 3, 2, shade ?? new Color(0.8f, 0.2f, 0.15f));                 // cap
        Fill(left, y + 2, SoyIconWidth, 8, shade ?? new Color(0.28f, 0.14f, 0.08f));    // bottle
        if (shade == null)
            Fill(left, y + 5, SoyIconWidth, 2, new Color(0.95f, 0.88f, 0.7f));          // label
    }

    /// <summary>A tiny chili, 8x8, in one colour when <paramref name="shade"/> is given.</summary>
    private void DrawChiliIcon(int left, int y, Color? shade)
    {
        Fill(left + 6, y + 2, 2, 2, shade ?? new Color(0.3f, 0.55f, 0.18f));   // stem
        Fill(left + 1, y + 4, 6, 3, shade ?? new Color(0.82f, 0.18f, 0.1f));
        Fill(left, y + 6, 3, 2, shade ?? new Color(0.82f, 0.18f, 0.1f));       // curled tip
    }

    // -------------------------------------------------------------- helpers

    /// <summary>Draws one siomai with the bottom centre of its visible part on <paramref name="foot"/>.</summary>
    private void DrawSiomai(Vector2I foot) => DrawSiomai(foot, Colors.White);

    private void DrawSiomai(Vector2I foot, Color tint)
    {
        DrawTexture(_siomai, new Vector2(foot.X - _siomaiVisible.Position.X - _siomaiVisible.Size.X / 2,
                                         foot.Y - _siomaiVisible.End.Y), tint);
    }

    /// <summary>Draws <paramref name="count"/> siomai in a row centred on <paramref name="cx"/>.</summary>
    private void DrawSiomaiRow(int cx, int footY, int count, int spacing) =>
        DrawSiomaiRow(cx, footY, count, spacing, Colors.White);

    private void DrawSiomaiRow(int cx, int footY, int count, int spacing, Color tint)
    {
        int startX = cx - spacing * (count - 1) / 2;
        for (int i = 0; i < count; i++)
            DrawSiomai(new Vector2I(startX + i * spacing, footY), tint);
    }

    private static Vector2 TopLeftFromCentre(Texture2D texture, Vector2I centre) =>
        new(centre.X - texture.GetWidth() / 2, centre.Y - texture.GetHeight() / 2);

    private void Fill(int x, int y, int w, int h, Color color) =>
        DrawRect(new Rect2(x, y, w, h), color);

    private void DrawText(string text, int x, int baseline, Color color) =>
        DrawString(_font, new Vector2(x, baseline), text, HorizontalAlignment.Left, -1, 8, color);

    private void DrawCentredText(string text, int x, int width, int baseline, Color color)
    {
#if DEBUG
        WarnIfTooWide(text, width);
#endif
        DrawString(_font, new Vector2(x, baseline), text, HorizontalAlignment.Center, width, 8, color);
    }

#if DEBUG
    private readonly HashSet<string> _tooWideReported = new();

    /// <summary>Warns once per text that is wider than the space it is centred in.</summary>
    private void WarnIfTooWide(string text, int width)
    {
        float textWidth = _font.GetStringSize(text, HorizontalAlignment.Left, -1, 8).X;
        if (textWidth > width && _tooWideReported.Add(text))
            GD.PushWarning($"Stall text wider than its space ({textWidth:0} > {width}): {text}");
    }
#endif

    /// <summary>Half the width of an ellipse's pixel row, measured at the row's centre.</summary>
    private static int HalfWidth(int rx, int ry, int dy)
    {
        if (rx <= 0 || ry <= 0)
            return 0;
        float t = (dy + 0.5f) / ry;
        return Mathf.Abs(t) >= 1f ? 0 : Mathf.RoundToInt(rx * Mathf.Sqrt(1f - t * t));
    }

    /// <summary>Filled ellipse drawn as one-pixel rows, so edges stay crisp.</summary>
    private void FillEllipse(int cx, int cy, int rx, int ry, Color color)
    {
        for (int dy = -ry; dy < ry; dy++)
        {
            int half = HalfWidth(rx, ry, dy);
            if (half > 0)
                Fill(cx - half, cy + dy, half * 2, 1, color);
        }
    }

    /// <summary>The front (lower) half of an ellipse ring, e.g. a seam around a round container.</summary>
    private void FillEllipseFrontRim(int cx, int cy, int rx, int ry, int thickness, Color color)
    {
        for (int dy = 0; dy < ry; dy++)
        {
            int outer = HalfWidth(rx, ry, dy);
            int inner = HalfWidth(rx - thickness, ry - thickness, dy);
            if (outer <= 0)
                continue;
            if (inner <= 0)
                Fill(cx - outer, cy + dy, outer * 2, 1, color);
            else
            {
                Fill(cx - outer, cy + dy, outer - inner, 1, color);
                Fill(cx + inner, cy + dy, outer - inner, 1, color);
            }
        }
    }
}
