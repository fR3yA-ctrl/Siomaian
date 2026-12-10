
# Class Diagram

Deliverable for the **design check** (check-in 1), updated to match the finished code for the final submission.

The first draft for the design check, written before the gameplay classes existed, is kept in the git history (commit `8d18a1a`, pull request #1). This file describes the finished code.

Diagrams are written in [Mermaid](https://mermaid.js.org/syntax/classDiagram.html), which GitHub renders automatically.

Each diagram shows the main public members of its classes, with parameters.
Small helpers, `internal` methods used only inside the core, and Godot's own
methods (`_Ready`, `_Process`, `_Draw`) are left out to keep the diagrams readable.
Core classes are in `src/Siomaian.Core/`; Godot classes are in `game/`.

## Notation Cheat Sheet

| Symbol | Meaning |
|---|---|
| `-` | Private member |
| `#` | Protected member |
| `+` | Public member |
| `*` at the end of a method | Abstract method |
| `$` at the end of a member | Static member (C# `static` or `const`) |
| `<<abstract>>`, `<<enumeration>>`, `<<record>>`, `<<static>>` | Kind of type |
| `<|--` | Inheritance |
| `*--` | Composition (the class creates and owns the other) |
| `o--` | Aggregation |
| `-->` | Association (keeps a reference) |
| `..>` | Dependency (uses it as a parameter or return value) |
| `1`, `0..3`, `*` | Multiplicity |

## 1. Customers and Order Management

```mermaid
classDiagram
    direction TB

    class Customer {
        <<abstract>>
        +float OrderWaitDuration$
        +string Name
        +Order CurrentOrder
        +CustomerState State
        +float RemainingOrderWait
        +float RemainingPatience
        +int PatiencePercentage
        +bool IsWaiting
        +bool HasLeft
        #Customer(string name)
        +GetPatience() float*
        +PlaceOrder() Order*
        +GetDialogue() string*
        +ReactToOrder(Plate plate) ServiceResult
        +TakeOrder() bool
        +UpdateOrderWait(float deltaTime) bool
        +Update(float deltaTime) bool
        #EvaluateOrder(Plate plate) ServiceResult
    }

    class StudentCustomer {
        +GetPatience() float
        +PlaceOrder() Order
        +GetDialogue() string
    }

    class ManongCustomer {
        +GetPatience() float
        +PlaceOrder() Order
        +GetDialogue() string
    }

    class RushedWorker {
        +GetPatience() float
        +PlaceOrder() Order
        +GetDialogue() string
    }

    class RegularSuki {
        +Regular Regular
        +bool RaisedFriendship
        +RegularSuki(Regular regular)
        +GetPatience() float
        +PlaceOrder() Order
        +GetDialogue() string
        +ReactToOrder(Plate plate) ServiceResult
    }

    class Regular {
        +int MaxFriendship$
        +string Id
        +string Name
        +string Description
        +float Patience
        +int Friendship
        +int Visits
        +string CurrentLine
        +bool IsBestFriend
        +CreateOrder() Order
    }

    class RegularRoster {
        +IReadOnlyList~Regular~ Regulars
        +Find(string id) Regular
        +TakeNextVisitor(int day) Regular
        +CreateDefault() RegularRoster$
    }

    class MenuItem {
        <<abstract>>
        +string Name*
        +decimal Price*
    }

    class PorkSiomai

    class Order {
        +IReadOnlyList~MenuItem~ Items
        +int SiomaiCount
        +int CalamansiCount
        +bool RequiresSoySauce
        +bool RequiresChiliSauce
        +decimal TotalPrice
        +Order(int siomaiCount, int calamansiCount, bool requiresSoySauce, bool requiresChiliSauce)
        +MatchesPlate(Plate plate) bool
    }

    class CustomerQueue {
        +int MaximumCustomers$
        -List~Customer~ _customers
        +IReadOnlyList~Customer~ Customers
        +int Count
        +bool IsFull
        +CustomerQueue(DayManager dayManager, Stall stall)
        +TryAddCustomer(Customer customer) bool
        +TakeOrder(Customer customer) bool
        +ServeCustomer(Customer customer, Plate plate) ServiceResult
        +Update(float deltaTime) void
    }

    class ServiceResult {
        <<record>>
        +CustomerReaction Reaction
        +decimal Payment
        +decimal Tip
        +int ReputationChange
    }

    class CustomerState {
        <<enumeration>>
        Arrived
        Waiting
        Served
        Left
    }

    class CustomerReaction {
        <<enumeration>>
        VerySatisfied
        Satisfied
        IncorrectOrder
        PoorCooking
        IncorrectAndPoorCooking
        Impatient
    }

    class Plate
    class Stall
    class DayManager

    Customer <|-- StudentCustomer
    Customer <|-- ManongCustomer
    Customer <|-- RushedWorker
    Customer <|-- RegularSuki

    RegularRoster "1" *-- "3" Regular
    RegularSuki --> "1" Regular : represents a visit

    Customer --> "0..1" Order : current order
    Customer --> CustomerState
    Customer ..> Plate : evaluates
    Customer ..> ServiceResult : creates
    ServiceResult --> CustomerReaction
    Order "1" *-- "2..4" MenuItem
    MenuItem <|-- PorkSiomai
    Order ..> Plate : checks contents

    CustomerQueue "1" o-- "0..3" Customer
    CustomerQueue --> Stall
    CustomerQueue --> DayManager
```

`ServeCustomer` returns `ServiceResult?` (null when the plate can't be served),
and `Find` and `TakeNextVisitor` return `Regular?`. Mermaid can't show C#'s `?`.

## 2. Inventory, Wallet and Supplier Shop

```mermaid
classDiagram
    direction TB

    class Stall {
        +decimal SiomaiPrice$
        +Inventory Inventory
        +Wallet Wallet
        +SupplyShop SupplyShop
        +bool CanPurchaseSupplies
        +Stall(Inventory inventory, Wallet wallet)
        +CreateNewGame() Stall$
        +CalculatePrice(int siomaiCount) decimal
    }

    class SupplyShop {
        -Dictionary~SupplyType, SupplyItem~ _catalog
        +IReadOnlyCollection~SupplyItem~ Catalog
        +bool IsOpen
        +GetSupply(SupplyType type) SupplyItem
        +GetTotalCost(SupplyType type, int bundleCount) decimal
        +Purchase(SupplyType type, int bundleCount) PurchaseResult
    }

    class SupplyItem {
        +SupplyType Type
        +string Name
        +string InventoryKey
        +int BundleQuantity
        +decimal BundlePrice
        +decimal UnitPrice
    }

    class Inventory {
        -Dictionary~string, int~ _stock
        +GetQuantity(string item) int
        +AddStock(string item, int amount) void
        +TryConsume(string item, int amount) bool
    }

    class Wallet {
        +decimal Balance
        +Wallet(decimal startingMoney)
        +Deposit(decimal amount) void
        +TrySpend(decimal amount) bool
    }

    class SupplyType {
        <<enumeration>>
        RawSiomai
        Calamansi
        SoySauce
    }

    class PurchaseResult {
        <<enumeration>>
        Success
        ShopClosed
        InvalidSupply
        InvalidQuantity
        InsufficientFunds
        StockLimitExceeded
    }

    Stall *-- SupplyShop
    Stall *-- Inventory
    Stall *-- Wallet
    SupplyShop "1" *-- "3" SupplyItem
    SupplyShop --> Stall : spends from Wallet, adds to Inventory
    SupplyItem --> SupplyType
    SupplyShop ..> PurchaseResult : returns
```

The `Stall` constructor takes an `Inventory` and a `Wallet`; `Stall.CreateNewGame()`
creates them with the starting stock and ₱500, so in the game the stall owns them.

## 3. Preparation, Cooking and Plate Assembly

```mermaid
classDiagram
    direction TB

    class Stall {
        +int TrayCapacity$
        +Steamer Steamer
        +Calamansi Calamansi
        +SoySauce SoySauce
        +IReadOnlyList~Condiment~ Condiments
        +IReadOnlyList~PrepTask~ PrepTasks
        +SliceCalamansiTask SliceTask
        +RefillSoySauceTask RefillTask
        +SteamSiomaiTask SteamTask
        -Queue~CookingState~ _servingTray
        +IReadOnlyList~CookingState~ TraySiomai
        +int TraySiomaiCount
        +bool CanPrepare
        +bool CanAssemblePlates
        +IsPrepComplete() bool
        +PerformPrepTask(PrepTask task) void
        +Update(float deltaTime) void
        +DiscardOvercookedSiomai() bool
        +TransferCookedSiomaiToTray() int
        +AddSiomaiToPlate(Plate plate) bool
        +AddTraySiomaiToPlate(Plate plate) bool
        +AddCalamansiToPlate(Plate plate) bool
        +AddSoySauceToPlate(Plate plate) bool
        +AddChiliSauceToPlate(Plate plate) bool
        +ReturnSiomaiFromPlate(Plate plate) bool
        +ReturnCalamansiFromPlate(Plate plate) bool
        +ReturnSoySauceFromPlate(Plate plate) bool
        +ReturnChiliSauceFromPlate(Plate plate) bool
        +DiscardTraySiomai(int index) bool
        +DiscardPlate(Plate plate) bool
        +ResetPreparation() void
    }

    class PrepTask {
        <<abstract>>
        +string Name
        #PrepTask(string name)
        +Perform() void*
        +IsComplete() bool*
        +Update(float deltaTime) void
    }

    class SliceCalamansiTask {
        +SliceCalamansiTask(Inventory inventory, Calamansi calamansi)
        +Perform() void
        +IsComplete() bool
    }

    class RefillSoySauceTask {
        +bool IsRefilling
        +RefillSoySauceTask(Inventory inventory, SoySauce soySauce)
        +Perform() void
        +Update(float deltaTime) void
        +StopRefilling() void
        +IsComplete() bool
    }

    class SteamSiomaiTask {
        +SteamSiomaiTask(Inventory inventory, Steamer steamer, Func~int~ traySiomaiCount)
        +Perform() void
        +IsComplete() bool
    }

    class Condiment {
        <<abstract>>
        +string Name
        +int Capacity
        +int Quantity
        +int AvailableSpace
        +bool IsFull
        +bool IsEmpty
        #Condiment(string name, int capacity)
        +Add(int amount) void
        +TryConsume(int amount) bool
        +Clear() void
    }

    class Calamansi
    class SoySauce

    class Steamer {
        +int DefaultCapacity$
        +float DefaultCookingTime$
        +float DefaultOvercookTime$
        +int Capacity
        +int PieceCount
        +float CookingTime
        +float OvercookTime
        +float ElapsedTime
        +bool IsRunning
        +CookingState State
        +Start(int amount) void
        +Update(float deltaTime) void
        +TryTake(out CookingState state) bool
        +TryDiscardOvercooked() bool
        +Clear() void
    }

    class CookingState {
        <<enumeration>>
        Raw
        Cooked
        Overcooked
    }

    class Plate {
        -List~CookingState~ _siomai
        +IReadOnlyList~CookingState~ Siomai
        +int SiomaiCount
        +int CalamansiCount
        +bool HasSoySauce
        +bool HasChiliSauce
        +bool IsServed
        +bool IsProperlyCooked
        +MatchesOrder(int requiredSiomai, int requiredCalamansi, bool requiresSoySauce, bool requiresChiliSauce) bool
    }

    class Inventory

    PrepTask <|-- SliceCalamansiTask
    PrepTask <|-- RefillSoySauceTask
    PrepTask <|-- SteamSiomaiTask

    Condiment <|-- Calamansi
    Condiment <|-- SoySauce

    Stall "1" *-- "3" PrepTask
    Stall *-- Calamansi
    Stall *-- SoySauce
    Stall *-- Steamer
    Stall *-- Inventory
    Stall ..> Plate : adds and returns ingredients

    SliceCalamansiTask --> Calamansi
    SliceCalamansiTask --> Inventory
    RefillSoySauceTask --> SoySauce
    RefillSoySauceTask --> Inventory
    SteamSiomaiTask --> Steamer
    SteamSiomaiTask --> Inventory
    Steamer --> CookingState
    Plate --> CookingState
```

Plates are created by `MainView`, one per service slot; `Stall` only changes
them through its `Add…ToPlate` and `Return…FromPlate` methods, so every
ingredient on a plate is taken from, or returned to, the stall's stock.
Chili sauce is unlimited, so it has no `Condiment` class.

## 4. Day Progression and Game Persistence

```mermaid
classDiagram
    direction TB

    class DayManager {
        +int TotalDays$
        +decimal FridayRent$
        +int CurrentDay
        +DayPhase CurrentPhase
        +GameResult Result
        +float TimeRemaining
        +int Reputation
        +int CustomersServed
        +decimal DailyEarnings
        +decimal DailyTips
        +int WeekCustomersServed
        +decimal WeekEarnings
        +decimal WeekTips
        +decimal RentPaid
        +bool IsTutorial
        +bool IsFinalDay
        +bool IsGameOver
        +bool CanAcceptCustomers
        +bool CanServeCustomers
        +event PhaseChanged
        +event DayEnded
        +DayManager(Stall stall, float serviceDuration)
        +OpenStall() bool
        +Update(float deltaTime, int pendingCustomers) void
        +RecordSale(decimal earnings, decimal tip) void
        +ChangeReputation(int amount) void
        +NextDay() bool
    }

    class Reputation {
        +int Maximum$
        +int Value
        +bool IsDepleted
        +Change(int amount, bool protectedMode) void
        +Reset() void
    }

    class DayPhase {
        <<enumeration>>
        Prep
        Open
        Close
    }

    class GameResult {
        <<enumeration>>
        InProgress
        Won
        LostReputation
        LostRent
    }

    class GameCheckpoint {
        +int CurrentVersion$
        +int Day
        +GameResult Result
        +decimal Wallet
        +int Reputation
        +IReadOnlyDictionary~string, int~ Inventory
        +int WeekCustomersServed
        +decimal WeekEarnings
        +decimal WeekTips
        +IReadOnlyList~RegularProgress~ Regulars
        +bool CanResume
        +FromClosedDay(DayManager day, Stall stall, RegularRoster regulars) GameCheckpoint$
        +Restore(float serviceDuration) RestoredGame
        +ToJson() string
        +TryParse(string json, out GameCheckpoint checkpoint, out string error) bool$
    }

    class RegularProgress {
        <<record>>
        +string Id
        +int Friendship
        +int Visits
    }

    class RestoredGame {
        <<record>>
        +Stall Stall
        +DayManager DayManager
        +RegularRoster Regulars
    }

    class CheckpointFile {
        <<static>>
        +TryRead(string path, out GameCheckpoint checkpoint, out string error) bool$
        +Write(string path, GameCheckpoint checkpoint, out string error) bool$
        +Delete(string path, out string error) bool$
    }

    class SaveStore {
        <<static>>
        -string SavePath$
        +Load() GameCheckpoint$
        +LoadResumable() GameCheckpoint$
        +Save(GameCheckpoint checkpoint) bool$
        +Delete() bool$
    }

    class RegularRoster
    class Stall

    DayManager *-- Reputation
    DayManager --> Stall : sets its phase, updates it
    DayManager --> DayPhase
    DayManager --> GameResult

    GameCheckpoint ..> DayManager : reads progress
    GameCheckpoint ..> Stall : reads money and stock
    GameCheckpoint ..> RegularRoster : reads friendships
    GameCheckpoint *-- RegularProgress
    GameCheckpoint ..> RestoredGame : creates
    CheckpointFile ..> GameCheckpoint : reads and writes JSON
    SaveStore ..> CheckpointFile : one save file
```

`SaveStore` is in the Godot project (`game/controllers/SaveStore.cs`); it only
supplies the save path and reports problems. `CheckpointFile` is in the core and
does the safe write (a temporary file, then a replace), so a failed save keeps
the previous one.

## 5. Godot Controllers and Views

```mermaid
classDiagram
    direction TB

    class GameController {
        +Stall Stall
        +DayManager DayManager
        +CustomerQueue CustomerQueue
        +RegularRoster Regulars
        +GameController()
        +Resume(GameCheckpoint checkpoint) GameController$
        +CreateCheckpoint() GameCheckpoint
        +Update(float deltaTime) void
    }

    class MainView {
        -GameController _game
        -IngredientFlights _flights
        -StallView _stall
        -ShopPanel _shopPanel
        -DayEndPanel _dayEndPanel
        -MainMenuPanel _mainMenu
        -HowToPlayPanel _howToPlay
        -PausePanel _pausePanel
    }

    class StallView {
        +int SelectedSlot
        +SetSlot(int index, float centreX, OrderCard card, int boatSiomai, ...) void
        +SetStations(StationDisplay stations) void
        +SetFloating(IReadOnlyList~FloatingIngredient~ items) void
        +SetDropTargets(int slots, int hovered) void
        +BoatRect(float centreX) Rect2
    }

    class StationDisplay {
        <<record>>
    }

    class OrderCard {
        <<record>>
    }

    class CustomerView {
        +bool IsMoving
        +event RanOutOfPatience
        +Setup(Texture2D texture, float speed, float maxPatience, Color tint) void
        +WalkTo(Vector2[] points) void
        +BeginPatience() void
        +ShowMeter(int percentage) void
        +HideMeter() void
        +React(bool happy) void
        +Leave(bool happy, Vector2[] path) void
    }

    class IngredientFlights {
        +FloatingIngredient Held
        +Hold(Ingredient kind, CookingState state, Vector2 at) void
        +Launch(Ingredient kind, CookingState state, Vector2 from, Vector2 to, ...) void
        +Arriving(FlightEnd end, Ingredient kind, int slot) int
        +Update(float delta) void
        +Clear() void
    }

    class ModalPanel {
        +ModalPanel()
        #BuildContent() void
    }

    class ShopPanel {
        +event Closed
        +Open(Stall stall) void
        +Close() void
    }

    class DayEndPanel {
        +event NextDayPressed
        +event RestartPressed
        +event MainMenuPressed
        +ShowSummary(DayManager day, Stall stall, string dayName, ...) void
    }

    class MainMenuPanel {
        +event NewGamePressed
        +event ContinuePressed
        +event HowToPlayPressed
        +Open(GameCheckpoint resumable, string note) void
    }

    class HowToPlayPanel {
        +event Closed
        +Open(bool tutorial) void
    }

    class PausePanel {
        +event ResumePressed
        +event HowToPlayPressed
        +event MainMenuPressed
        +Open(GameCheckpoint autosave) void
    }

    class SaveStore
    class GameCheckpoint
    class Stall
    class DayManager
    class CustomerQueue
    class RegularRoster

    GameController *-- Stall
    GameController *-- DayManager
    GameController *-- CustomerQueue
    GameController *-- RegularRoster

    MainView *-- GameController
    MainView *-- IngredientFlights
    MainView --> StallView
    MainView --> "*" CustomerView
    MainView ..> SaveStore : autosave, continue
    MainView ..> StationDisplay : builds from Stall
    MainView ..> OrderCard : builds from Order and Plate

    StallView ..> StationDisplay : draws
    StallView ..> OrderCard : draws

    ShopPanel ..> Stall : buys through SupplyShop
    DayEndPanel ..> DayManager : reads totals
    DayEndPanel ..> RegularRoster : reads friendships
    MainMenuPanel ..> GameCheckpoint : shows the saved day

    ModalPanel <|-- ShopPanel
    ModalPanel <|-- DayEndPanel
    ModalPanel <|-- MainMenuPanel
    ModalPanel <|-- HowToPlayPanel
    ModalPanel <|-- PausePanel

    MainView *-- ShopPanel
    MainView *-- DayEndPanel
    MainView *-- MainMenuPanel
    MainView *-- HowToPlayPanel
    MainView *-- PausePanel
```

`StallView` and `CustomerView` never read the core directly: `MainView` reads
`Stall`, `CustomerQueue` and the customers each frame and passes plain values
(`StationDisplay`, `OrderCard`, patience percentages) to them. `MainView`
turns the player's clicks and drags into core calls; the panels that need core
data get it passed in (`ShopPanel.Open(stall)` buys through `SupplyShop.Purchase`,
`DayEndPanel.ShowSummary` reads the day's totals). `ModalPanel` is not abstract; each
panel overrides `BuildContent()` to add its own buttons and text.

## Design Overview

Siomaian separates its gameplay logic from its graphical interface.

- **Core:** Handles customers, orders, ingredients, preparation, cooking, inventory, payments, reputation, day progression and persistence.
- **Controller:** Coordinates updates between the core systems and the Godot interface.
- **Views:** Display game state and translate player interactions into core operations.
- **Tests:** Verify gameplay rules independently of the Godot interface.

This separation allows gameplay rules to be tested without running the game engine and allows interface changes without rewriting the underlying business logic.
