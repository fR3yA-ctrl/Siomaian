using Godot;

namespace Siomaian.Views;

/// <summary>
/// Draws the stall in front of the customers: awning, counter, steamer, siomai
/// tray, condiments, ingredient bins, one paper boat per counter slot and each
/// customer's order card. Display only: MainView decides what each slot shows
/// and calls <see cref="SetSlot"/> every frame.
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

    /// <summary>One customer's card: their status and, once ordered, what they asked for.</summary>
    public readonly record struct OrderCard(CardStatus Status, int SiomaiCount, bool Soy, bool Calamansi, bool Chili);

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
    private int _selectedSlot = -1;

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
                        bool boatSoy = false, bool boatCalamansi = false, bool boatChili = false)
    {
        _slotX[index] = Mathf.RoundToInt(centreX);
        _cards[index] = card;
        _boatSiomai[index] = boatSiomai;
        _boatExtras[index] = new OrderCard(CardStatus.None, 0, boatSoy, boatCalamansi, boatChili);
        QueueRedraw();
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
            DrawBoatWithSiomai(_slotX[i], _boatSiomai[i]);
        DrawSoyBottle();
        DrawBoatStack();
        DrawTray();
        DrawChiliJar();
        DrawSteamer();
        DrawBins();

        for (int i = 0; i < SlotCount; i++)
            DrawBoatExtras(_slotX[i], _boatExtras[i]);

        if (_selectedSlot >= 0 && _selectedSlot < SlotCount)
            DrawRect(BoatRect(_slotX[_selectedSlot]), new Color(1f, 0.85f, 0.2f), filled: false, width: 1f);

        for (int i = 0; i < SlotCount; i++)
            DrawOrderCard(_slotX[i] + CardOffsetX, CardTopY, _cards[i]);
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
    private void DrawBoatWithSiomai(int cx, int siomaiCount)
    {
        Vector2 topLeft = TopLeftFromCentre(_boat, new Vector2I(cx, BoatCentreY));
        DrawTexture(_boat, topLeft + ShadowOffset, ShadowColour);
        DrawTexture(_boat, topLeft);
        if (siomaiCount <= 0)
            return;

        // Side by side if they fit, overlapping a little if not.
        int w = _siomaiVisible.Size.X;
        int spacing = siomaiCount == 1 ? 0 : Mathf.Min(w - 1, (BoatUsableWidth - w) / (siomaiCount - 1));
        DrawSiomaiRow(cx, (int)topLeft.Y + BoatSiomaiFootRow, siomaiCount, spacing);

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
        const int sideHeight = 14;
        int faceTop = bottom - sideHeight;

        Fill(x + 3, bottom, w, 3, new Color(0f, 0f, 0f, 0.2f));
        Fill(x, top, w, faceTop - top, new Color(0.9f, 0.91f, 0.93f));
        Fill(x + 3, top + 3, w - 6, faceTop - top - 4, new Color(0.45f, 0.47f, 0.5f));

        // As many as fit across the back, one fewer in front shifted half a
        // siomai. The front row's bottoms tuck behind the tray side.
        int spacing = _siomaiVisible.Size.X + TrayGap;
        int backCount = Mathf.Max(1, (w - 6 - _siomaiVisible.Size.X) / spacing + 1);
        int frontFoot = faceTop + 2, backFoot = frontFoot - _siomaiVisible.Size.Y + 2;
        int cx = x + w / 2;
        DrawSiomaiRow(cx, backFoot, backCount, spacing);
        DrawSiomaiRow(cx, frontFoot, backCount - 1, spacing);

        Fill(x, faceTop, w, sideHeight, new Color(0.78f, 0.8f, 0.84f));
        Fill(x, faceTop - 1, w, 2, new Color(0.93f, 0.94f, 0.96f));
        DrawCentredText("PREP", x, w, bottom - 3, new Color(0.45f, 0.47f, 0.5f));
    }

    private void DrawSteamer()
    {
        // Closed steamer seen from higher up: the lid takes most of the shape.
        Rect2I r = SteamerRect;
        int cx = r.Position.X + r.Size.X / 2, rx = r.Size.X / 2, ry = 26;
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

        FillEllipse(cx, lidY, rx, ry, metalLight);
        FillEllipse(cx, lidY, rx - 4, ry - 3, metal);
        FillEllipse(cx, lidY - 2, rx - 18, ry - 11, metalLight);
        FillEllipse(cx, lidY - 4, 5, 3, metalDark);           // knob
        FillEllipse(cx, lidY - 5, 3, 2, metalLight);
    }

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
        FillEllipse(cx, bottom - 7, rx, 7, body);
        Fill(r.Position.X, top + 18, r.Size.X, bottom - 7 - (top + 18), body);
        FillEllipse(cx, top + 18, rx, 7, body);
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

        for (int row = 0; row < rows; row++)
        {
            int shift = row % 2 == 0 ? 0 : columnStep / 2;
            for (int x = left + shift; x + w <= left + innerW; x += columnStep)
                DrawTexture(_calamansiHalf, new Vector2(x, top + row * rowStep));
        }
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

    // ---------------------------------------------------------- order cards

    private void DrawOrderCard(int x, int y, OrderCard card)
    {
        switch (card.Status)
        {
            case CardStatus.None:
                return;
            case CardStatus.WantsToOrder:
                DrawBubble(x, y, "!", new Color(0.85f, 0.45f, 0.1f));
                return;
            case CardStatus.Ordering:
                DrawBubble(x, y, "...", Ink);
                return;
        }

        DrawPaper(x, y, CardWidth, CardHeight);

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
    private void DrawBubble(int x, int y, string text, Color colour)
    {
        const int w = 18, h = 16;
        DrawPaper(x, y + 6, w, h);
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
            Fill(left + 1, y, 3, 2, new Color(0.8f, 0.2f, 0.15f));        // cap
            Fill(left, y + 2, soyW, 8, new Color(0.28f, 0.14f, 0.08f));   // bottle
            Fill(left, y + 5, soyW, 2, new Color(0.95f, 0.88f, 0.7f));    // label
            left += soyW + gap;
        }
        if (card.Calamansi)
        {
            DrawTexture(_calamansiIcon, new Vector2(left, y));
            left += calamansiW + gap;
        }
        if (card.Chili)
        {
            Fill(left + 6, y + 2, 2, 2, new Color(0.3f, 0.55f, 0.18f));   // stem
            Fill(left + 1, y + 4, 6, 3, new Color(0.82f, 0.18f, 0.1f));
            Fill(left, y + 6, 3, 2, new Color(0.82f, 0.18f, 0.1f));       // curled tip
        }
    }

    // -------------------------------------------------------------- helpers

    /// <summary>Draws one siomai with the bottom centre of its visible part on <paramref name="foot"/>.</summary>
    private void DrawSiomai(Vector2I foot)
    {
        DrawTexture(_siomai, new Vector2(foot.X - _siomaiVisible.Position.X - _siomaiVisible.Size.X / 2,
                                         foot.Y - _siomaiVisible.End.Y));
    }

    /// <summary>Draws <paramref name="count"/> siomai in a row centred on <paramref name="cx"/>.</summary>
    private void DrawSiomaiRow(int cx, int footY, int count, int spacing)
    {
        int startX = cx - spacing * (count - 1) / 2;
        for (int i = 0; i < count; i++)
            DrawSiomai(new Vector2I(startX + i * spacing, footY));
    }

    private static Vector2 TopLeftFromCentre(Texture2D texture, Vector2I centre) =>
        new(centre.X - texture.GetWidth() / 2, centre.Y - texture.GetHeight() / 2);

    private void Fill(int x, int y, int w, int h, Color color) =>
        DrawRect(new Rect2(x, y, w, h), color);

    private void DrawText(string text, int x, int baseline, Color color) =>
        DrawString(_font, new Vector2(x, baseline), text, HorizontalAlignment.Left, -1, 8, color);

    private void DrawCentredText(string text, int x, int width, int baseline, Color color) =>
        DrawString(_font, new Vector2(x, baseline), text, HorizontalAlignment.Center, width, 8, color);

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
