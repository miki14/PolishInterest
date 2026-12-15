# PolishInterest
Biblioteka .NET do liczenia odsetek zgodnie z polskimi przepisami. Obecnie liczy odsetki ustawowe za opóźnienie (art. 481 KC) na podstawie historii stóp referencyjnych NBP. Działa bez internetu (stopy są zaszyte w bibliotece), a na żądanie może pobrać aktualne stopy z NBP.

## Użycie

Odsetki liczy `IInterestCalculator`; gotowa implementacja to `LocalInterestCalculator`. Kalkulator warto utworzyć raz i używać ponownie (np. jako singleton), bo pobrane z NBP stopy są trzymane w pamięci instancji.

```csharp
var calculator = new LocalInterestCalculator();

var input = new InterestCalculationInput
{
    Amount = 1000m,                        // kwota, od której liczymy odsetki
    DateStart = new DateTime(2024, 1, 10), // termin płatności (odsetki od dnia następnego)
    DateEnd = new DateTime(2024, 2, 9),    // dzień wpłaty (odsetki włącznie z tym dniem)
    UseOnlineRates = false                 // domyślnie: stopy zaszyte w bibliotece, bez internetu
};

decimal interest = await calculator.CalculateInterestAsync(input);
```

Wynik to kwota odsetek zaokrąglona do groszy. Godziny w datach są ignorowane (liczy się sama data).

### Co dzieje się podczas wywołania

`CalculateInterestAsync` robi kolejno:

1. Sprawdza, że `input` nie jest `null` (inaczej `ArgumentNullException`).
2. Jeśli termin płatności nie jest wcześniejszy niż dzień wpłaty (wpłata w terminie), zwraca `0` i w ogóle nie odpytuje źródła stóp.
3. Wybiera dostawcę stóp: `EmbeddedRateProvider` (stopy zaszyte), a gdy `UseOnlineRates = true`, `NbpRateProvider` (stopy z NBP).
4. Pobiera od dostawcy całą historię stóp (`IInterestRateProvider.GetRatesAsync`).
5. Przekazuje kwotę, daty i stopy do `StatutoryInterestMath.Calculate`, czyli czystej arytmetyki odsetek (bez bazy i bez zależności). Dzieli ona okres na odcinki w dniach zmiany stopy i na granicy lat, liczy odsetki z podziałem na 365 lub 366 dni, zaokrągla osobno każdy okres o stałej stopie i sumuje (szczegóły w sekcji "Zasady obliczeń").

`StatutoryInterestMath.Calculate(amount, dateStart, dateEnd, rates)` jest publiczna, więc można jej użyć bezpośrednio, jeśli stopy masz już w pamięci.

### Konstruktory kalkulatora

- `new LocalInterestCalculator()` - stopy zaszyte oraz, na żądanie (`UseOnlineRates`), stopy z NBP.
- `new LocalInterestCalculator(provider)` - jeden własny dostawca (`IInterestRateProvider`) używany zawsze, niezależnie od `UseOnlineRates`.
- `new LocalInterestCalculator(embeddedProvider, onlineProvider)` - osobni dostawcy dla obu trybów.

`IInterestCalculator` można wstrzykiwać (DI) i podmieniać w testach logiki, która korzysta z odsetek.

### Błędy

- `BusinessException` - okres zaczyna się przed 1 stycznia 2016 r. albo w dostarczonych danych brakuje stopy na któryś dzień okresu.
- `InvalidOperationException` - dane o stopach są niewiarygodne (stopa poza zakresem 0-25%, zmiana o więcej niż 3 p.p. między kolejnymi wpisami, powtórzona data, pusta historia).
- Przy `UseOnlineRates = true` awaria NBP kończy się wyjątkiem; biblioteka nie wraca po cichu do stóp zaszytych.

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

## Struktura biblioteki

- `IInterestCalculator` / `LocalInterestCalculator` - punkt wejścia, liczenie odsetek dla jednej kwoty i okresu.
- `InterestCalculationInput` - dane wejściowe (kwota, daty, `UseOnlineRates`).
- `StatutoryInterestMath` - arytmetyka odsetek ustawowych za opóźnienie.
- `IInterestRateProvider` - źródło historii stóp; implementacje: `EmbeddedRateProvider` (zaszyte archiwum) i `NbpRateProvider` (NBP, z pamięcią podręczną).
- `InterestRatePeriod` - stopa referencyjna obowiązująca od danego dnia.
- `IReferenceRateSource`, `NbpReferenceRateSource`, `NbpReferenceRateXmlParser` - pobieranie i parsowanie plików NBP.
- `RateHistory` - sprawdzanie wiarygodności stóp (wewnętrzne).
- `BusinessException` - błędy wynikające z danych (np. brak stopy).

## Platformy

`netstandard2.0` (m.in. .NET Framework 4.6.1 i nowszy, .NET Core 2.0 i nowszy, .NET 5 i nowsze, w tym .NET 11). Biblioteka jest wydawana tylko w jednej wersji.

## Budowanie

Wymagany .NET 11 SDK.

```
dotnet test
dotnet pack PolishInterest -c Release -o artifacts
```
