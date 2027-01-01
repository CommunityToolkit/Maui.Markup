### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|--------------------
MCTM001 | Usage    | Error    | Typed binding's BindingContext can never be the getter's type
MCTM002 | Usage    | Error    | DataTemplate subclass's typed binding can never take the items it's given
MCTM003 | Usage    | Warning  | Markup method sets a property that the control hides
MCTM007 | Usage    | Info     | Object initializer sets properties that have a Markup method
MCTM008 | Usage    | Error    | Typed binding call throws at run time
MCTM010 | Usage    | Warning  | Bind never writes back
MCTM011 | Usage    | Error    | Async handler for an event that doesn't wait for it
MCTM012 | Usage    | Warning  | BindTwoWay can't write to the source's property
MCTM013 | Usage    | Warning  | The control's property can't be bound two-way
MCTM014 | Usage    | Error    | Template creates a type that its control can't show
MCTM016 | Usage    | Warning  | Selector lambda creates a new template each time
MCTM017 | Usage    | Error    | Style for another control
MCTM018 | Usage    | Error    | Null for a Markup method that doesn't allow it
MCTM019 | Usage    | Error    | Shell call that makes .NET MAUI crash
MCTM020 | Usage    | Warning  | Shell setting that .NET MAUI ignores
MCTM021 | Usage    | Error    | StaticResource with a resource of the wrong type
MCTM022 | Usage    | Warning  | Call that does nothing on a platform
MCTM023 | Usage    | Error    | Item that .NET MAUI can't show in a menu
