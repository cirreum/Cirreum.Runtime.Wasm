# Cirreum.Runtime.Wasm 5.0.3 — the theme selectors follow the theme

## Why this release exists

Three things that looked right and were not, each found by using the runtime the way an
application does.

The theme selectors showed the theme they had last been clicked to, not the theme in force. An
application that let the user change the theme anywhere else, a settings page for instance, left
the navbar selectors showing the old choice.

The route view recognised an authentication route by its whole address, so a route carrying a
query string or a fragment was not recognised as itself. An identity provider returns to the
callback routes with exactly that.

And the README named a component that does not exist.

## What's new

### `ThemeModeSelector` and `ThemeNameSelector` follow a change made anywhere

Both now subscribe to the theme state. Change the theme from a page, from code, or from the
other selector, and each one's icon and check mark follow.

That makes theme controls on a page of your own practical. The selectors render a navbar list
item, so they cannot be placed on a page or inside another dropdown. Build page controls from
the same public pieces:

```razor
@inherits StatePageBase
@inject IThemeState ThemeState
@inject IThemeStateManager ThemeManager

<select class="form-select" value="@ThemeState.Mode"
        @onchange="e => ThemeManager.SetMode(Enum.Parse<ThemeMode>((string)e.Value!, true))">
    @foreach (var mode in Enum.GetValues<ThemeMode>()) {
        <option value="@mode.ToShortName()">@mode.ToName()</option>
    }
</select>

@code {
    protected override void OnInitialized() {
        SubscribeToStateChanges<IThemeState>();
        base.OnInitialized();
    }
}
```

The page subscribes for the same reason the selectors now do: reading the state in markup shows
its value when the page last rendered, and nothing re-renders the page when the state changes.
The README has the full example, with the theme list as well.

### Authentication routes are recognised by their path

`AppRouteView` reads a route's action, `login-callback` or `logged-out`, from the path alone.
The query string and fragment are no longer part of it.

- The callback routes show "Signing in..." and "Logging out..." while they work. They showed
  "Starting application...", because `login-callback?code=…` was not `login-callback`.
- A route a flow finishes at ends the splash even when it carries a query string.

### The README's theme section is correct

It showed `<ThemeSelector />`. The components are `ThemeModeSelector` and `ThemeNameSelector`.

## Coordinated downstream work

`Cirreum.Components.WebAssembly` 2.5.0 arrives with this release, up from 2.3.0. The selectors'
check mark depends on the dropdown fix in 2.4.0, which also brought changes to `DataGrid` and
the dropdown that an application using either will notice. See the 2.4.0 release notes: one
behaviour there changed on purpose. 2.4.1 and 2.5.0 are about `NavListItemDivider`: it takes
the navbar's colour, takes less room in a collapsed navbar, and can be a horizontal line at
every width.

## Compatibility

Fixes only. No member was added, removed, or renamed.

## See also

- `docs/CHANGELOG.md`
- `Cirreum.Components.WebAssembly` 2.4.0 and 2.5.0 release notes
- The demo application's Dropdowns, Grid Controls, and Session pages, which exercise what the
  two releases changed
