# TraderControls

A code mod for [Meitou](https://github.com/VlcekM/MeitouClient), the open reimplementation of Kenshi's engine. It does nothing in the original game.

Four optional settings for what traders stock and how often. All are off by default.

## Settings

- Shop stock amount: x0.25 to x5 the goods a trader stocks at each restock
- Trader gold: x0.25 to x20 the money a trader has
- Trader restock time: x0.1 to x5 the time to the next restock
- Rare items in trader stock: Engineering Research, Ancient Science Books, AI Cores and top-grade gear, each with a chance per restock

Settings are in Settings > Mods > TraderControls. A change applies at once: every trader restocks with the new settings. Settings belong to the save: a new game starts from the defaults, and an imported save keeps the settings you have. In multiplayer the host's settings apply.

## Install

Subscribe on the Steam Workshop, or copy the built `TraderControls` folder (`TraderControls.dll`, `meitou.json`, `TraderControls.mod`) into `Kenshi/mods/`. Requires Meitou 0.31 or later.

## Build

Needs the .NET SDK and the `Meitou.References` NuGet package (version in `Directory.Build.props`). `dotnet build` copies the result into `Kenshi/mods/TraderControls` if the Kenshi folder is found (set `KENSHI_PATH` otherwise).

## Changes

See [CHANGELOG.md](CHANGELOG.md).

## Notes

Not heavily tested: please report bugs as issues. If you want to use this mod as part of a compilation, feel free to, with a credit.
