# Siomaian Class Diagram

**Proposed design for the design check, 23 November 2026.** These are planned
classes, not implemented gameplay. The repository currently contains setup
checks. Review this with the team and instructor, then update the diagram
as the implementation takes shape.

Based on `docs/pitch.md`, the Siomaian pitch and the CIS 2103 Final Project
Guidelines. The guidelines require fields, methods and relationships, with
roughly eight or more classes doing meaningful work. Repeated class names
across the diagrams refer to the same class.

## Start here

A class diagram answers: **what objects does the game have, what does each
object know or do, and how do the objects relate?** For example, `Wallet`
knows the balance and controls adding or spending money. `Customer` knows
the customer's order and patience. `Stall` uses them to complete a sale.

Read the overview first, then the detailed diagrams in order. The overview
omits fields and methods to keep the main relationships easy to see.

## 1. Overview

```mermaid
classDiagram
    direction TB
    DayManager "1" *-- "1" Stall : owns
    DayManager "1" *-- "3" PrepTask : schedules
    DayManager "1" --> "0..1" Customer : active customer
    DayManager --> DialogueManager : advances stories
    DayManager --> ISaveStore : saves and loads
    Stall "1" *-- "1" Inventory
    Stall "1" *-- "1" Steamer
    Stall "1" *-- "1" Wallet
    Stall "1" *-- "1" Reputation
    Customer "0..1" --> "0..1" RegularProfile : recurring identity
    ISaveStore <|.. SaveManager
```

`DayManager` coordinates the day and delegates rules to the other classes.
This proposed prototype serves one customer at a time. `DialogueManager`
keeps the three regulars' profiles even when they are off screen.

## 2. Stall, stock and money

```mermaid
classDiagram
    direction TB
    class Stall {
        +Inventory Inventory
        +Steamer Steamer
        +Wallet Wallet
        +Reputation Reputation
        +Serve(customer: Customer, plate: PreparedOrder) CustomerReaction
    }
    class Inventory {
        -int rawSiomai
        -int calamansiHalves
        -int soySauceUnits
        -List~SiomaiBatch~ preparedBatches
        +int RawSiomai
        +int CalamansiHalves
        +int SoySauceUnits
        +int SoySauceCapacity
        +IReadOnlyList~SiomaiBatch~ PreparedBatches
        +TakeRawSiomai(quantity: int) void
        +AddCalamansi(halves: int) void
        +RefillSoySauce(units: int) void
        +StoreBatch(batch: SiomaiBatch) void
        +CanSupply(plate: PreparedOrder) bool
        +Consume(plate: PreparedOrder) CookingState
    }
    class Wallet {
        -decimal balance
        +decimal Balance
        +Add(amount: decimal) void
        +Spend(amount: decimal) void
    }
    class Reputation {
        -int score
        +int Score
        +ApplyChange(delta: int, tutorial: bool) void
    }
    Stall "1" *-- "1" Inventory
    Stall "1" *-- "1" Wallet
    Stall "1" *-- "1" Reputation
    Stall "1" *-- "1" Steamer
    Inventory "0..1" o-- "0..*" SiomaiBatch : stores unloaded batches
    Stall ..> Customer
    Stall ..> PreparedOrder
    Stall ..> CustomerReaction
```

Live gameplay properties are read-only to callers unless stated otherwise.
For example, change money using `Add()` or `Spend()`, not by assigning
`Balance`. Constructors also validate starting values and required dependencies.

| Class | Responsibility and validation |
|---|---|
| `Stall` | Validates the visit and plate, consumes supplies, evaluates the reaction, credits payment and tips, changes reputation, and marks the customer served. |
| `Inventory` | Holds raw siomai, prepared batches, calamansi halves and soy sauce portions. Counts cannot go negative; sauce cannot exceed capacity. Chili is unlimited, as in the pitch. |
| `Wallet` | Accepts positive additions and spending amounts. Throws `InsufficientFundsException` if spending would make the balance negative. Uses `decimal` for money. |
| `Reputation` | Clamps the score to 0 through 100. During the Day 1 tutorial, negative changes cannot reduce it below 1. |

Before consuming stock, check every required supply. An unavailable
ingredient must not leave a half-completed deduction. A plate must contain
the requested siomai quantity; cooking quality and condiment choices affect
the reaction. Credit `Order.Total + reaction.Tip` once. A departed or served
customer cannot be served again, including on repeated button clicks.

## 3. Cooking and order data

```mermaid
classDiagram
    direction TB
    class ICookable {
        <<interface>>
        +CookingState State
        +AdvanceCooking(seconds: float) void
    }
    class SiomaiBatch {
        -float cookingSeconds
        -int quantity
        +string Id
        +int Quantity
        +float CookingSeconds
        +CookingState State
        +AdvanceCooking(seconds: float) void
        +Take(quantity: int) void
    }
    class Steamer {
        -SiomaiBatch currentBatch
        +int Capacity
        +bool IsRunning
        +Load(batch: SiomaiBatch) void
        +Start() void
        +Update(seconds: float) void
        +Unload() SiomaiBatch
    }
    class Order {
        +int Quantity
        +int CalamansiHalves
        +int SoySauceUnits
        +bool WantsChili
        +decimal UnitPrice
        +decimal Total
    }
    class PreparedOrder {
        +string BatchId
        +int Quantity
        +int CalamansiHalves
        +int SoySauceUnits
        +bool HasChili
    }
    ICookable <|.. SiomaiBatch
    Steamer "0..1" o-- "0..1" SiomaiBatch : holds while steaming
    Steamer ..> ICookable : advances cooking
    Inventory "0..1" o-- "0..*" SiomaiBatch : holds after unloading
    Inventory ..> PreparedOrder
```

`Order` is what the customer requests. `PreparedOrder` is what the player
serves. Keeping them separate lets the game detect wrong sauces and cooking
quality without changing the original request. Both are validated,
read-only data objects. `Order.Total` is quantity multiplied by unit price.

`CookingState` is an enum: `Raw`, `Undercooked`, `Cooked`, `Overcooked`.
Each batch calculates its state from its own elapsed cooking time and
configured thresholds. `Steamer.Update()` advances cooking through
`ICookable` only while running. Reject negative time and invalid quantities.

A batch moves from steamer to inventory on unloading; it is never held by
both simultaneously. Hollow diamonds show independently existing objects
that can move between containers. After unloading, cooking time stops.
Each prototype plate uses one batch, so its quality is unambiguous. Remove
empty batches from inventory. The interface has one implementation for now;
the customer hierarchy supplies the main multiple-implementation example.

## 4. Customers

```mermaid
classDiagram
    direction TB
    class Customer {
        <<abstract>>
        -float patienceRemaining
        -bool hasLeft
        -bool isServed
        +string Name
        +float PatienceRemaining
        +bool HasLeft
        +bool IsServed
        +Order RequestedOrder
        +RegularProfile Regular
        +Wait(seconds: float) void
        +MarkServed() void
        +GetPatience() float*
        +PlaceOrder() Order*
        +ReactToOrder(plate: PreparedOrder, state: CookingState) CustomerReaction*
        +GetDialogue() string*
    }
    class StudentCustomer {
        +GetPatience() float
        +PlaceOrder() Order
        +ReactToOrder(plate: PreparedOrder, state: CookingState) CustomerReaction
        +GetDialogue() string
    }
    class ManongCustomer {
        +GetPatience() float
        +PlaceOrder() Order
        +ReactToOrder(plate: PreparedOrder, state: CookingState) CustomerReaction
        +GetDialogue() string
    }
    class RushedWorker {
        +GetPatience() float
        +PlaceOrder() Order
        +ReactToOrder(plate: PreparedOrder, state: CookingState) CustomerReaction
        +GetDialogue() string
    }
    class CustomerReaction {
        +bool Satisfied
        +int ReputationDelta
        +decimal Tip
        +string Message
    }
    Customer <|-- StudentCustomer
    Customer <|-- ManongCustomer
    Customer <|-- RushedWorker
    Customer "1" *-- "1" Order : one request per visit
    Customer "0..1" --> "0..1" RegularProfile : optional identity
    Customer ..> PreparedOrder
    Customer ..> CustomerReaction
```

Subclasses must change real behavior, not just names or sprites. These are
suggested tuning choices, not final values:

| Type | Patience | Order preference | Reaction behavior |
|---|---|---|---|
| `StudentCustomer` | Medium | Smaller portions | More forgiving of a small condiment mismatch; no tip for an unsatisfactory order. |
| `ManongCustomer` | Longer | Larger portions | Stronger preference for the requested condiments. |
| `RushedWorker` | Shorter | Quick, predictable portions | Stronger penalty for a long wait; tips only for prompt, satisfactory service. |

Initialize patience once per visit. `PlaceOrder()` creates and caches that
visit's request; later calls return the same order. `Wait()` reduces
remaining patience to a minimum of zero and marks departure at zero.
`DayManager` registers the departure penalty once. Serving marks `IsServed`.

The stall uses a `Customer` reference and calls `ReactToOrder(...)`. C# runs
the override belonging to the actual customer type. That is **polymorphism**.

## 5. Regulars and dialogue

```mermaid
classDiagram
    direction TB
    class RegularProfile {
        -int friendship
        -int dialogueIndex
        -int lastTalkDay
        +string Id
        +string DisplayName
        +CustomerKind Kind
        +int Friendship
        +int DialogueIndex
        +int LastTalkDay
        +IncreaseFriendship(amount: int) void
        +AdvanceDialogue(day: int) void
    }
    class DialogueManager {
        -List~RegularProfile~ regulars
        -Dictionary storyLines
        +IReadOnlyList~RegularProfile~ Regulars
        +GetRegular(id: string) RegularProfile
        +GetLine(regular: RegularProfile) string
        +Talk(regular: RegularProfile, day: int) string
        +RecordService(regular: RegularProfile, reaction: CustomerReaction) void
    }
    DialogueManager "1" *-- "3" RegularProfile : persists across visits
    Customer "0..1" --> "0..1" RegularProfile : references during visit
    DialogueManager ..> CustomerReaction
```

`CustomerKind` is an enum: `Student`, `Manong`, `RushedWorker`. Each of the
three regulars has a stable ID and one of these types. A returning student
is a new `StudentCustomer` visit with the same persistent profile attached.

This refines the pitch's rough `RegularSuki` subclass idea: **being a regular
is information a customer has**, and can apply to any customer type. It
avoids student-regular, manong-regular and worker-regular subclasses. The
three regulars and their stories remain in scope.

`GetDialogue()` supplies ordinary lines; `DialogueManager` supplies the
story line when a regular profile is attached. Keep roughly six authored
lines per regular. `Talk()` advances at most once per regular per day, and
only when the next line's friendship threshold is met. Otherwise repeat the
current line. `LastTalkDay` prevents repeated clicks from skipping the story.
Clamp the index to the last line. Exact thresholds remain balance settings.

## 6. Prep tasks

```mermaid
classDiagram
    direction TB
    class PrepTask {
        <<abstract>>
        #bool completed
        +string Name
        +Perform() void*
        +IsComplete() bool
    }
    class SliceCalamansiTask {
        -Inventory inventory
        -int halvesPerAction
        +Perform() void
    }
    class RefillSoySauceTask {
        -Inventory inventory
        -int unitsPerAction
        +Perform() void
    }
    class SteamSiomaiTask {
        -Inventory inventory
        -Steamer steamer
        -int batchSize
        +Perform() void
        +Finish() void
    }
    PrepTask <|-- SliceCalamansiTask
    PrepTask <|-- RefillSoySauceTask
    PrepTask <|-- SteamSiomaiTask
    SliceCalamansiTask --> Inventory
    RefillSoySauceTask --> Inventory
    SteamSiomaiTask --> Inventory
    SteamSiomaiTask --> Steamer
```

Each day has a `List<PrepTask>` containing one instance of each task.
`Perform()` dispatches to the correct override. The shared `IsComplete()`
reads the completion flag and does not need an override just for inheritance.

Slicing and refilling complete after one successful action. Further actions
increase supplies within their limits. Steaming `Perform()` first checks
stock and capacity, removes raw stock, loads a batch and starts cooking.
`Finish()` unloads it into inventory and marks completion. Failed operations
must not change stock; restarting steaming resets that task's completion
until the new batch is unloaded.

If sauce is already full from the previous day, performing its prep task
confirms it is ready without adding beyond capacity. Refill actions must
fit the remaining space. Stock carries over between days as saved; the
initial raw-siomai quantity must cover the five-day prototype's prep needs.

Opening requires all tasks complete and an empty steamer. It does **not**
require perfect cooking: early or late unloading must still allow the
undercooked/overcooked consequences in the pitch. Reject unloading at zero
elapsed time. The proposed prototype cooks during prep, allowing weak prep
to cause shortages during service. Prep actions are disabled after opening.

## 7. Day cycle and outcomes

```mermaid
classDiagram
    direction TB
    class DayManager {
        -List~PrepTask~ prepTasks
        -Customer currentCustomer
        -float serviceSecondsRemaining
        -int customersServed
        -decimal dailySales
        -decimal dailyTips
        +int DayNumber
        +DayPhase Phase
        +GameOutcome Outcome
        +bool IsTutorial
        +Stall Stall
        +Customer CurrentCustomer
        +IReadOnlyList~PrepTask~ PrepTasks
        +float ServiceSecondsRemaining
        +StartNewWeek() void
        +StartNextDay() void
        +PerformPrep(task: PrepTask) void
        +FinishSteaming() void
        +OpenStall() void
        +Update(seconds: float) void
        +ServeCurrent(plate: PreparedOrder) CustomerReaction
        +TalkToCurrentRegular() string
        +CloseDay() DaySummary
        +CreateSaveData() GameSaveData
        +Restore(data: GameSaveData) void
        +RetrySave() void
    }
    class DaySummary {
        +int DayNumber
        +decimal Sales
        +decimal Tips
        +int CustomersServed
        +int Reputation
        +decimal RentPaid
        +GameOutcome Outcome
    }
    DayManager "1" *-- "1" Stall
    DayManager "1" *-- "3" PrepTask
    DayManager "1" --> "0..1" Customer
    DayManager --> DialogueManager
    DayManager --> ISaveStore
    DayManager ..> DaySummary
    DayManager ..> GameSaveData
```

| Enum | Values |
|---|---|
| `DayPhase` | `Prep`, `Open`, `Closed` |
| `GameOutcome` | `InProgress`, `Won`, `LostReputation`, `LostRent` |

`DayManager` creates and schedules customer visits, including the three
regulars on a fixed daily schedule. It initializes each order and patience,
then starts another visit after service or departure. Timing stays here,
outside Godot. During prep, `Update()` advances the steamer; during service,
it advances the countdown and customer patience.

Views call `PerformPrep()` and `FinishSteaming()` through `DayManager`, which
checks the phase and that the task belongs to the current day. The public
read-only properties expose status for labels, timers and buttons.
`CurrentCustomer` and a customer's `Regular` may be null, matching the
optional relationships in the diagrams.

| Trigger | Required behavior |
|---|---|
| New week | Initialize stock, balance, positive reputation and three regular profiles; start Monday in `Prep`. |
| Open | Require `Prep`, completed tasks and an unloaded steamer; start the service timer. |
| Serve | Delegate to `Stall`; record sales, tips and served count; update a regular's friendship. |
| Patience expires | Register the departure and its reputation penalty once. |
| Reputation reaches zero | End Days 2 to 5 with `LostReputation`. Day 1 uses the tutorial floor instead. Stop accepting sales. |
| Service time expires | Resolve the current customer's departure once, stop spawning and close. Preserve reputation loss if that penalty triggers it. |
| Close Monday to Thursday | Freeze a day summary and automatically save a checkpoint. |
| Close Friday | Preserve any reputation-loss outcome. Otherwise try to pay rent once: success gives `Won`; insufficient funds gives `LostRent`. Save the ending. |
| Next day | Allow only from a closed, nonterminal day; increment day, reset daily counters and tasks, start prep. Never advance beyond Friday. |

`CloseDay()` is safe to call repeatedly: return the existing summary without
charging rent or applying penalties again. If saving fails, preserve the
closed-day state and offer `RetrySave()`, which writes the same snapshot.

Tutorial departures and mistakes can still happen, but cannot trigger a
losing outcome. Starting supplies must allow its guided prep to complete.
Prices, rent, portion sizes and time limits are balance settings.

## 8. Saving and exceptions

```mermaid
classDiagram
    direction TB
    class ISaveStore {
        <<interface>>
        +Save(data: GameSaveData) void
        +Load() GameSaveData
        +Exists() bool
    }
    class SaveManager {
        -string filePath
        +Save(data: GameSaveData) void
        +Load() GameSaveData
        +Exists() bool
    }
    class GameSaveData {
        +int SchemaVersion
        +int CompletedDay
        +GameOutcome Outcome
        +decimal Balance
        +int Reputation
        +int RawSiomai
        +int CalamansiHalves
        +int SoySauceUnits
        +List~BatchSaveData~ PreparedBatches
        +List~RegularSaveData~ Regulars
    }
    class BatchSaveData {
        +string Id
        +int Quantity
        +float CookingSeconds
    }
    class RegularSaveData {
        +string Id
        +int Friendship
        +int DialogueIndex
        +int LastTalkDay
    }
    class OutOfStockException {
        +string ResourceName
    }
    class InsufficientFundsException {
        +decimal Required
        +decimal Available
    }
    ISaveStore <|.. SaveManager
    SaveManager ..> GameSaveData : serializes JSON
    GameSaveData "1" *-- "0..*" BatchSaveData
    GameSaveData "1" *-- "3" RegularSaveData
    Exception <|-- OutOfStockException
    Exception <|-- InsufficientFundsException
    Inventory ..> OutOfStockException
    Wallet ..> InsufficientFundsException
```

Save-data classes are plain snapshots with serializable properties. They
are not live gameplay objects. `Exception` is a .NET framework class.

Save at the closed-day boundary, with no active customer or cooking timer.
`CompletedDay` identifies the day just finished. Loading a nonterminal save
restores a closed-day resume state; `StartNextDay()` begins the following
day. A restored game can show a simple resume screen instead of recreating
the previous day's summary. Terminal saves restore their ending and never
charge Friday rent again. Store batch cooking time and regular progress;
authored names, types and story text are fixed content resolved by ID.

Validate schema version, day/outcome combination, money, stock, reputation,
batch IDs and capacities, and all three known regular IDs before replacing
live state. Corrupt saves produce a readable error without being overwritten.
Write JSON to a temporary file and replace the previous save only after a
successful write. Report file errors to the view so the player can retry.

`ISaveStore` refines the pitch's rough `ISaveable` idea: one contract owns
save/load operations instead of each object writing its own file.
`DayManager` uses the interface; `SaveManager` implements JSON persistence.
An in-memory implementation can be used when testing without a real file.

## 9. Folder, feature and OOP maps

All these classes belong in `src/Siomaian.Core/`, with no Godot references.
Constructors and routine getters are omitted. Required dependencies are
passed through constructors. Enums can live beside the classes using them.

| Folder | Planned classes and interfaces |
|---|---|
| `Stall/` | `Stall`, `Inventory`, `Wallet`, `Reputation`, `Steamer` |
| `Menu/` | `ICookable`, `SiomaiBatch`, `Order`, `PreparedOrder` |
| `Customers/` | `Customer`, `StudentCustomer`, `ManongCustomer`, `RushedWorker`, `CustomerReaction` |
| `Dialogue/` | `RegularProfile`, `DialogueManager` |
| `Prep/` | `PrepTask`, `SliceCalamansiTask`, `RefillSoySauceTask`, `SteamSiomaiTask` |
| `Days/` | `DayManager`, `DaySummary` |
| `Saving/` | `ISaveStore`, `SaveManager`, `GameSaveData`, `BatchSaveData`, `RegularSaveData` |
| `Exceptions/` | `OutOfStockException`, `InsufficientFundsException` |

| Must-have feature | Planned implementation |
|---|---|
| Prep and cooking quality | `PrepTask` hierarchy, `Steamer`, `SiomaiBatch` |
| Service and depleted supplies | `Order`, `PreparedOrder`, `Inventory`, `Stall.Serve()` |
| Three customer types | `Customer` hierarchy and different overrides |
| Three regulars and friendship stories | Three `RegularProfile` objects, `DialogueManager` |
| Day cycle and summary | `DayManager`, `DaySummary` |
| Tutorial, reputation loss and rent | `DayManager`, `Reputation`, `Wallet` |
| End-of-day JSON save/load | `ISaveStore`, `SaveManager`, snapshot classes |

| OOP concept | Planned evidence for the defense |
|---|---|
| Classes and objects | A wallet object holds money; customer objects represent separate visits. |
| Encapsulation | Private balance and stock counts change only through validated methods. |
| Inheritance | Three customer types inherit shared waiting behavior from `Customer`. |
| Polymorphism | `Stall.Serve()` calls `ReactToOrder()` through a `Customer` reference; each override evaluates the plate differently. |
| Abstraction | Abstract `Customer` and `PrepTask` define shared contracts; subclasses supply different behavior. |
| Interfaces | `SiomaiBatch` implements `ICookable`; `SaveManager` implements `ISaveStore`. |
| Composition | `Stall` owns its inventory, steamer, wallet and reputation. |
| Collections | `List<PrepTask>`, prepared batches and regular profiles. |
| Exceptions | Stock shortage and rent failure use custom exceptions. |
| Persistence | Serialize one consistent end-of-day snapshot to JSON. |

Fill `docs/oop-map.md` with exact implemented files and methods once they
exist. The table above describes planned evidence, not completed code.

## 10. Design refinements and boundaries

The pitch labels its OOP ideas as rough. These implementation refinements
are for discussion at the design check and preserve the must-have features:

- Use `RegularProfile` instead of a fourth `RegularSuki` customer type,
  letting regulars belong to any of the three existing types.
- Track calamansi and sauce directly in `Inventory`. A `Condiment`
  hierarchy is unnecessary just to hold different units of stock.
- Use `SiomaiBatch` for the prototype's pork siomai. Defer `MenuItem` and
  its subclasses until more menu items with different behavior are in scope.
  An otherwise empty `PorkSiomai` subclass adds little value.
- Use one `ISaveStore` contract rather than per-object `ISaveable` methods.

Suggested prototype choices to confirm: one active customer, one batch per
plate, prep-only cooking, and friendship-gated dialogue progressing at most
once daily. Quantities, costs, timing and friendship thresholds remain
balance decisions. Extra weeks, menu items, weather and upgrades stay out.

Godot scripts in `game/views/` pass input to the core and show results.
They do not calculate stock deductions, patience, rent or outcomes. Add a
separate view diagram once those screens are designed. Confirm this core
design before coding most of the gameplay.

## 11. How to read and edit the diagrams

| Symbol | Meaning | Example |
|---|---|---|
| `-`, `#`, `+` | Private, protected, public | `-decimal balance` |
| `*` after a method return type | Abstract method | `+Perform() void*` |
| `Parent <\|-- Child` | Child is a kind of parent | `Customer <\|-- StudentCustomer` |
| `Interface <\|.. Class` | Implements an interface | `ICookable <\|.. SiomaiBatch` |
| `Whole *-- Part` | Composition: owns a part | `Stall *-- Wallet` |
| `Container o-- Item` | Aggregation: holds an independently existing item | `Inventory o-- SiomaiBatch` |
| `A --> B` | Association: keeps a reference | `Customer --> RegularProfile` |
| `A ..> B` | Dependency: uses in an operation | `Wallet ..> InsufficientFundsException` |
| `1`, `0..1`, `0..*`, `3` | Exactly one, optional one, any number, exactly three | Three regular profiles across the run. |

Mermaid writes C# `List<PrepTask>` as `List~PrepTask~`. Attributes use
`visibility type name`; methods show parameters followed by a return type.
This is UML notation, not copy-paste C# syntax. Save-data properties can be
writable for serialization; gameplay properties remain controlled.

Edit the text inside the `mermaid` fences in this file. GitHub renders them
when viewing the file. A VS Code Markdown preview with Mermaid support
can also display them.

To create or revise a class diagram:

1. **List responsibilities:** money, stock, cooking, customer visits,
   prep, dialogue, day progression and saving.
2. **Assign jobs to classes.** Avoid putting every rule in `DayManager`.
3. **Add state.** A wallet needs a balance; a customer needs patience.
4. **Add methods.** Decide how state can change, including validation.
5. **Add relationships.** Use inheritance for "is a kind of", composition
   for "owns", and association for "keeps a reference to".
6. **Walk through a real action.** On Serve: validate the visit and supplies,
   consume stock, get a reaction, update money and reputation, record stats.
7. **Check every must-have feature.** Missing responsibility means a gap;
   duplicated ownership of the same stock count means simplify.

After the design check, implement money and stock; cooking and orders;
customers and serving; prep; day cycle and outcomes; regular dialogue;
then saving and the Godot views. Update the diagrams alongside changes.

A short explanation for the defense:

> Our game rules live in plain C# classes. The stall owns the stock, steamer,
> wallet and reputation. The day manager controls prep, service and closing.
> Customer types share a parent class but override their patience, orders
> and reactions. The stall can serve any customer through the same method
> while getting different behavior. Regulars have a separate profile so
> friendship and dialogue survive between visits and saved games.
