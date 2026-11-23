# Class Diagram

Deliverable for the **design check** (check-in 1), then updated to match the
finished code for the final submission.

Diagrams are written in [Mermaid](https://mermaid.js.org/syntax/classDiagram.html),
which GitHub draws automatically when it shows this file.

## Notation cheat sheet

```mermaid
classDiagram
    class Parent {
        <<abstract>>
        -int privateField
        #int protectedField
        +int PublicProperty
        +DoSomething() void
        +MustOverride() string*
    }
    class Child {
        +MustOverride() string
    }
    class IContract {
        <<interface>>
        +Promise() bool
    }
    class Whole
    class Part

    Parent <|-- Child : inheritance
    IContract <|.. Child : implements
    Whole *-- Part : composition (owns)
    Whole --> Parent : association (uses)
```

| Symbol | Meaning |
|---|---|
| `-` / `#` / `+` | private / protected / public |
| `*` at the end of a method | abstract method |
| `<\|--` | inheritance (child extends parent) |
| `<\|..` | implements an interface |
| `*--` | composition: the whole owns the part |
| `-->` | association: one class uses another |
| `"1" --> "*"` | multiplicity (one to many) |

## Siomaian design

Add the design here, grouped by the folders in `src/Siomaian.Core/`.

```mermaid
classDiagram
    %% Write the Siomaian classes here
```
