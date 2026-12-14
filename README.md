# PolishInterest
Biblioteka do liczenia odsetek zgodnie z polskimi przepisami

## Użycie

OPISAĆ

## Zasady obliczeń

- Rok liczony jako 365 dni lu8b 366 jeśli rok jest przestępny
- Dni liczymy od pierwszego dnia po terminie zapłaty do dnia zapłaty włącznie
- Przesuwamy termin płatności jeśli wypada w święto
- Zaokrąglenie do groszy dopiero na sumie

Biblioteka nie zawiera jeszcze tabel stawek ani odrębnych zasad dla zaległości podatkowych.

## Platformy

`netstandard2.0`, `net462`, `net8.0`, `net10.0` (z tego ostatniego korzysta też .NET 11).

## Budowanie

Wymagany .NET 11 SDK.

```
dotnet test
dotnet pack src/PolishInterest -c Release -o artifacts
```
