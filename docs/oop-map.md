
# OOP Map

Siomaian applies object-oriented programming to separate
gameplay rules, resource management, customer behavior
and the graphical interface.

## Required Concepts

Core files are under `src/Siomaian.Core/`; Godot files are under `game/`.

| Concept | Class (File) | Method or Property | How It Is Used |
|---|---|---|---|
| Classes and Objects | `Plate` (`Plates/Plate.cs`) | `SiomaiCount`, `CalamansiCount`, `HasSoySauce`, `HasChiliSauce` | Each plate is an independent object containing the ingredients assembled for a customer. `MainView` creates one `new Plate()` for each of the three service slots, and a fresh one after every serve and at the start of each day. |
| Encapsulation | `Wallet` (`Stall/Wallet.cs`) | `Balance { get; private set; }`, `Deposit()`, `TrySpend()` | Money is managed through controlled operations that prevent invalid transactions. `Balance` can only change through these methods: `TrySpend()` refuses an amount larger than the balance, and `Deposit()` rejects zero or negative amounts. |
| Inheritance | `Customer` (`Customers/Customer.cs`); `StudentCustomer`, `ManongCustomer`, `RushedWorker` (`Customers/CustomerTypes.cs`); `RegularSuki` (`Customers/Regular.cs`) | `GetPatience()`, `PlaceOrder()`, `GetDialogue()` | Specialized customer classes inherit common customer behavior while providing their own characteristics. |
| Polymorphism | `CustomerQueue` (`Customers/CustomerQueue.cs`), `Customer` | `TakeOrder()` → `PlaceOrder()`; `ServeCustomer()` → `ReactToOrder()` | Customers are handled through the common Customer type, but generate different orders depending on their subclass. The queue stores a `List<Customer>` and never checks the type: `Customer.TakeOrder()` calls the overridden `PlaceOrder()`, and `ServeCustomer()` calls `ReactToOrder()`, which `RegularSuki` overrides to also record the visit and raise the regular's friendship when they are satisfied. |
| Abstraction | `Customer` (`Customers/Customer.cs`) | `GetPatience()`, `PlaceOrder()`, `GetDialogue()` | The abstract Customer class defines the behavior required from every customer type without specifying its individual implementation. |

## Strongly Recommended Concepts

| Concept | Class (File) | Method or Property | How It Is Used |
|---|---|---|---|
| Composition | `Stall` (`Stall/Stall.cs`) | `Inventory`, `Wallet`, `Steamer`, `Calamansi`, `SoySauce`, `SupplyShop`, `PrepTasks` | The stall combines several independent objects to manage its resources and business operations. |
| Collections | `CustomerQueue` (`Customers/CustomerQueue.cs`) | `List<Customer>`, exposed as `IReadOnlyList<Customer> Customers` | A collection manages active customers (at most three) and their service lifecycle. |
| Collections | `Stall` (`Stall/Stall.cs`) | `Queue<CookingState>` serving tray, `TraySiomai`, `AddTraySiomaiToPlate()` | A queue stores siomai in the serving tray and retrieves them in first-in, first-out order. `Inventory` also keeps its stock in a `Dictionary<string, int>`. |
| Exception Handling | `CheckpointFile` (`Saving/CheckpointFile.cs`), `GameCheckpoint` (`Saving/GameCheckpoint.cs`) | `TryRead()`, `Write()`, `Delete()`, `TryParse()` | Invalid or corrupted save data is handled safely instead of allowing the game to crash. `CheckpointFile` catches file errors (`IOException`, `UnauthorizedAccessException`) and `TryParse()` catches `JsonException`; both return `false` with a message, which `SaveStore` reports. Core methods throw `ArgumentOutOfRangeException` or `InvalidOperationException` for invalid arguments, such as a negative deposit or saving a day that is still open. |
| File Persistence | `GameCheckpoint` (`Saving/GameCheckpoint.cs`), `CheckpointFile`, `SaveStore` (`game/controllers/SaveStore.cs`) | `ToJson()`, `TryParse()`, `SaveStore.Save()` / `Load()` | Game progress, inventory, money and friendships are saved automatically at the end of each day. |

## Additional OOP Applications

| Concept | Example | How It Is Used |
|---|---|---|
| Inheritance | `ModalPanel`, `ShopPanel`, `DayEndPanel`, `MainMenuPanel`, `HowToPlayPanel`, `PausePanel` | Specialized panels reuse common interface functionality and styling. |
| Abstraction | `PrepTask` and its subclasses | Preparation tasks share a common contract while implementing different preparation procedures. |
| Composition | `RegularRoster`, `Regular` | The roster manages persistent regular-customer identities and friendship progress. |
| Separation of Responsibilities | `GameController`, `MainView`, `StallView` | Gameplay coordination and visual presentation are separated from the core business rules. |

## Architecture

The core contains the gameplay and business rules,
while Godot handles player input and visual presentation.

This separation allows the core logic to be tested
independently of the game engine and makes the system
easier to maintain and extend.

## Changes From the Pitch

The pitch listed some OOP ideas that the finished code does not use:

- **Interfaces** (`ICookable`, `ISaveable`): not used. A siomai's cooking
  state is the `CookingState` enumeration in `Steamer.cs`, and saving is handled
  by one class, `GameCheckpoint`, instead of an interface on each saved class.
- **Custom exceptions** (`OutOfStockException`, `InsufficientFundsException`):
  not used. Running out of stock or money is a normal part of play, so methods
  such as `Inventory.TryConsume()`, `Wallet.TrySpend()` and `SupplyShop.Purchase()`
  return `false` or a `PurchaseResult` instead of throwing. Failing to pay Friday's
  rent ends the game through `GameResult.LostRent`.
- **`DialogueManager` and `SaveManager`**: dialogue lines belong to each `Regular`,
  and saving is split between `GameCheckpoint`, `CheckpointFile` and `SaveStore`.
