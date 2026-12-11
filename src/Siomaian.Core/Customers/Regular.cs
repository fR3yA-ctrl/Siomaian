using System;
using System.Collections.Generic;
using System.Linq;

namespace Siomaian.Core;

/// <summary>
/// A recurring customer who lasts the whole week: who they are, what they
/// like and how well they know the stall. One <see cref="RegularSuki"/> is
/// made for each visit; this object keeps their friendship between visits
/// and days, and is what the save file stores.
/// </summary>
public sealed class Regular
{
    /// <summary>Friendship goes from 0 (strangers) to this (good friends).</summary>
    public const int MaxFriendship = 5;

    private readonly string[] _lines;
    private readonly Func<Order> _favouriteOrder;

    /// <summary>Stable key used by the save file.</summary>
    public string Id { get; }

    public string Name { get; }

    /// <summary>One short line about who they are.</summary>
    public string Description { get; }

    public float Patience { get; }

    /// <summary>
    /// Raised by one for each visit that ends with a correct, well-cooked
    /// plate; never lowered.
    /// </summary>
    public int Friendship { get; private set; }

    /// <summary>How many times they have been served this week.</summary>
    public int Visits { get; private set; }

    /// <summary>Six lines, one per friendship level from 0 to 5.</summary>
    public IReadOnlyList<string> Lines => _lines;

    /// <summary>What they say at their current friendship level.</summary>
    public string CurrentLine => _lines[Friendship];

    public bool IsBestFriend => Friendship == MaxFriendship;

    public Regular(string id, string name, string description, float patience,
                   Func<Order> favouriteOrder, IReadOnlyList<string> lines)
    {
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("A regular needs an id and a name.");

        if (patience <= 0)
            throw new ArgumentOutOfRangeException(nameof(patience));

        if (lines.Count != MaxFriendship + 1)
            throw new ArgumentException(
                $"A regular needs {MaxFriendship + 1} dialogue lines.", nameof(lines));

        Id = id;
        Name = name;
        Description = description;
        Patience = patience;
        _favouriteOrder = favouriteOrder;
        _lines = lines.ToArray();
    }

    /// <summary>Their usual order: the same every visit, so players learn it.</summary>
    public Order CreateOrder() => _favouriteOrder();

    /// <summary>Counts a served visit; a good one raises friendship.</summary>
    internal void RecordVisit(bool satisfied)
    {
        Visits++;

        if (satisfied && Friendship < MaxFriendship)
            Friendship++;
    }

    /// <summary>Puts back saved progress.</summary>
    internal void Restore(int friendship, int visits)
    {
        if (friendship < 0 || friendship > MaxFriendship)
            throw new ArgumentOutOfRangeException(nameof(friendship));

        if (visits < 0)
            throw new ArgumentOutOfRangeException(nameof(visits));

        Friendship = friendship;
        Visits = visits;
    }
}

/// <summary>
/// One visit from a <see cref="Regular"/>. It is an ordinary customer to the
/// queue; it differs only in what it orders and says, and in remembering
/// how it was treated.
/// </summary>
public sealed class RegularSuki : Customer
{
    public Regular Regular { get; }

    /// <summary>True once this visit has raised the regular's friendship.</summary>
    public bool RaisedFriendship { get; private set; }

    public RegularSuki(Regular regular)
        : base(regular.Name)
    {
        Regular = regular;
    }

    public override float GetPatience() => Regular.Patience;

    public override Order PlaceOrder() => Regular.CreateOrder();

    public override string GetDialogue() => Regular.CurrentLine;

    /// <summary>
    /// Judged like any customer. A satisfied regular (correct, well-cooked
    /// plate) becomes a little friendlier. CustomerQueue.ServeCustomer calls
    /// this once per visit.
    /// </summary>
    public override ServiceResult ReactToOrder(Plate plate)
    {
        ServiceResult result = EvaluateOrder(plate);

        int before = Regular.Friendship;

        Regular.RecordVisit(
            result.Reaction is CustomerReaction.VerySatisfied
                            or CustomerReaction.Satisfied);

        RaisedFriendship = Regular.Friendship > before;

        return result;
    }
}

/// <summary>
/// The week's three regulars, and which of them have come by today. Each
/// regular visits once a day, so a full week gives each five visits.
/// </summary>
public sealed class RegularRoster
{
    private readonly List<Regular> _regulars;
    private readonly HashSet<string> _visitedToday = new();
    private int _scheduledDay;

    public IReadOnlyList<Regular> Regulars => _regulars.AsReadOnly();

    public RegularRoster(IEnumerable<Regular> regulars)
    {
        _regulars = regulars.ToList();

        if (_regulars.Select(r => r.Id).Distinct().Count() != _regulars.Count)
            throw new ArgumentException("Regulars need different ids.", nameof(regulars));
    }

    public Regular? Find(string id) =>
        _regulars.FirstOrDefault(r => r.Id == id);

    /// <summary>
    /// The next regular who hasn't come by on <paramref name="day"/>, marked
    /// as visiting, or null once all have. A different regular leads each day.
    /// </summary>
    public Regular? TakeNextVisitor(int day)
    {
        if (day != _scheduledDay)
        {
            _scheduledDay = day;
            _visitedToday.Clear();
        }

        for (int i = 0; i < _regulars.Count; i++)
        {
            Regular regular = _regulars[(Math.Max(day, 1) - 1 + i) % _regulars.Count];

            if (_visitedToday.Add(regular.Id))
                return regular;
        }

        return null;
    }

    /// <summary>The three regulars of a new game, all strangers.</summary>
    public static RegularRoster CreateDefault() => new(new[]
    {
        new Regular(
            "joy", "Ate Joy", "A cheerful nursing student who studies at the stall.",
            75f,
            () => new Order(3, 1, true, false),
            new[]
            {
                "Hi! First time here. Three siomai, calamansi and soy, please.",
                "Ate, you remembered my order! Exams this week, kapoy kaayo.",
                "I passed my anatomy quiz! I think your siomai helped.",
                "Duty at the hospital tomorrow. Save me a seat, okay?",
                "My classmates ask where I get my snacks. I said, 'secret!'",
                "When I graduate, I'm treating the whole ward to your siomai!",
            }),
        new Regular(
            "ben", "Kuya Ben", "The campus guard who never says no to chili.",
            90f,
            () => new Order(4, 1, true, true),
            new[]
            {
                "Bag-o ka diri? Four siomai. Extra anghang, ha.",
                "Night shift was long. Your chili wakes me up better than coffee.",
                "The students are behaving today. Must be your siomai.",
                "My wife asked why I come home smelling of calamansi. Ha!",
                "Anyone bothers your stall, you tell Kuya Ben. Okay?",
                "You're family now, Day. Same order, same time, every day.",
            }),
        new Regular(
            "cora", "Ma'am Cora", "A strict maths professor rushing between classes.",
            50f,
            () => new Order(2, 1, true, false),
            new[]
            {
                "Two siomai, calamansi, soy. Quickly, please. Class starts soon.",
                "Efficient. I appreciate that. Same order as yesterday.",
                "You keep your change box neater than my students' notebooks.",
                "I told my class about you: a perfect example of good planning.",
                "Between us, your stall is the best part of my schedule.",
                "If you ever study business, I'll write your recommendation.",
            }),
    });
}
