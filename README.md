# PolishInterest
Biblioteka do liczenia odsetek zgodnie z polskimi przepisami

## Użycie

OPISAĆ

## Zasady obliczeń

- Odsetki ustawowe za opóźnienie (art. 481 KC): stopa referencyjna NBP + 5,5 p.p.; liczymy okresy od 1 stycznia 2016 r. (wcześniej stawkę ustalała Rada Ministrów rozporządzeniami, więc wcześniejszych okresów biblioteka nie liczy)
- Rok liczony jako 365 dni lub 366 jeśli rok jest przestępny
- Dni liczymy od pierwszego dnia po terminie zapłaty do dnia zapłaty włącznie
- Przesuwamy termin płatności jeśli wypada w święto (jeszcze niezaimplementowane)
- Zaokrąglenie do groszy osobno dla każdego okresu o stałej stopie (połówki w górę), a dopiero potem sumowanie

Biblioteka nie zawiera jeszcze odrębnych zasad dla zaległości podatkowych.

## Stopy procentowe NBP

Biblioteka ma zaszyte archiwum stóp NBP (od 1998 r.), więc działa bez internetu. Zna jednak tylko stopy z chwili wydania wersji.
Dzień, do którego zaszyte stopy zostały sprawdzone, podaje `EmbeddedRateProvider.VerifiedUpTo`. Okres liczony po tej dacie
może pominąć zmianę stopy, którą ta wersja biblioteki jeszcze nie zna.

Żeby liczyć z aktualnymi stopami, ustaw `InterestCalculationInput.UseOnlineRates = true` (domyślnie `false`). Biblioteka pobierze wtedy
stopy z plików NBP na `static.nbp.pl` (archiwum i plik z bieżącymi stopami), sprawdzi je i użyje zamiast zaszytych.
Jeśli NBP jest niedostępne albo poda błędne dane, liczenie kończy się wyjątkiem (biblioteka nie wraca po cichu do stóp zaszytych).
Pobrane stopy są trzymane w pamięci przez godzinę (pamięć należy do instancji, więc kalkulator `LocalInterestCalculator` warto utworzyć raz i używać ponownie).

## Platformy

`netstandard2.0` (m.in. .NET Framework 4.6.1 i nowszy, .NET Core 2.0 i nowszy, .NET 5 i nowsze, w tym .NET 11). Biblioteka jest wydawana tylko w jednej wersji.

## Budowanie

Wymagany .NET 11 SDK.

```
dotnet test
dotnet pack PolishInterest -c Release -o artifacts
```
