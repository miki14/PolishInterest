# PolishInterest
Biblioteka do liczenia odsetek zgodnie z polskimi przepisami

## Użycie

OPISAĆ

## Zasady obliczeń

- Rok liczony jako 365 dni lub 366 jeśli rok jest przestępny
- Dni liczymy od pierwszego dnia po terminie zapłaty do dnia zapłaty włącznie
- Przesuwamy termin płatności jeśli wypada w święto
- Zaokrąglenie do groszy osobno dla każdego okresu o stałej stopie (połówki w górę), a dopiero potem sumowanie

Biblioteka nie zawiera jeszcze tabel stawek ani odrębnych zasad dla zaległości podatkowych.

## Platformy

`netstandard2.0` (m.in. .NET Framework 4.6.1 i nowszy, .NET Core 2.0 i nowszy, .NET 5 i nowsze, w tym .NET 11). Biblioteka jest wydawana tylko w jednej wersji.

## Budowanie

Wymagany .NET 11 SDK.

```
dotnet test
dotnet pack src/PolishInterest -c Release -o artifacts
```
