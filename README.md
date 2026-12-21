# PolishInterest
Biblioteka .NET do liczenia odsetek zgodnie z polskimi przepisami. Obecnie liczy odsetki ustawowe i maksymalne z Kodeksu cywilnego (domyślnie ustawowe za opóźnienie, art. 481 KC) oraz odsetki za opóźnienie w transakcjach handlowych na podstawie historii stóp referencyjnych NBP, a także odsetki za zwłokę od zaległości podatkowych (Ordynacja podatkowa) na podstawie stopy lombardowej NBP. Działa bez internetu (stopy są zaszyte w bibliotece), a na żądanie może pobrać aktualne stopy z NBP.

## Instalacja

```
dotnet add package PolishInterest
```

## Użycie

Odsetki liczy `IInterestCalculator`; gotowa implementacja to `LocalInterestCalculator`. Kalkulator warto utworzyć raz i używać ponownie (np. jako singleton), bo pobrane z NBP stopy są trzymane w pamięci instancji. Źródło stóp wybiera się raz, przy tworzeniu kalkulatora (zobacz niżej "Konstruktory kalkulatora").

```csharp
var calculator = new LocalInterestCalculator(); // stopy zaszyte w bibliotece, bez internetu

var input = new InterestCalculationInput
{
    Amount = 1000m,                             // kwota, od której liczymy odsetki
    DateStart = new DateTime(2024, 1, 10),      // termin płatności (odsetki od dnia następnego)
    DateEnd = new DateTime(2024, 2, 9),         // dzień wpłaty (odsetki włącznie z tym dniem)
    InterestType = InterestType.StatutoryDelay, // domyślnie: odsetki ustawowe za opóźnienie
    ShiftDeadlineForHolidays = true             // domyślnie: termin w dzień wolny przesuwamy na następny dzień roboczy
};

decimal interest = await calculator.CalculateInterestAsync(input);
```

Wynik to kwota odsetek zaokrąglona do groszy (dla odsetek podatkowych: do pełnych złotych). Godziny w datach są ignorowane (liczy się sama data).

### Przykłady dla poszczególnych rodzajów odsetek

Ten sam kalkulator liczy wszystkie rodzaje; zmienia się tylko `InterestType`.

Odsetki ustawowe za opóźnienie (Kodeks cywilny, wynik w groszach):

```csharp
var calculator = new LocalInterestCalculator();

var statutory = new InterestCalculationInput
{
    Amount = 1000m,
    DateStart = new DateTime(2024, 1, 10),
    DateEnd = new DateTime(2024, 2, 9),
    InterestType = InterestType.StatutoryDelay // można pominąć, to wartość domyślna
};

decimal interest = await calculator.CalculateInterestAsync(statutory); // np. 9,22
```

Pozostałe odsetki z Kodeksu cywilnego to `StatutoryCapital`, `MaximumCapital` i `MaximumDelay`.

Odsetki podatkowe (Ordynacja podatkowa, wynik w pełnych złotych):

```csharp
var tax = new InterestCalculationInput
{
    Amount = 100000m,
    DateStart = new DateTime(2024, 1, 10),
    DateEnd = new DateTime(2024, 2, 9),
    InterestType = InterestType.TaxBasic // albo TaxReduced / TaxIncreased
};

decimal taxInterest = await calculator.CalculateInterestAsync(tax); // pełne złote
```

Odsetki w transakcjach handlowych (ustawa o przeciwdziałaniu nadmiernym opóźnieniom w transakcjach handlowych, wynik w groszach):

```csharp
var commercial = new InterestCalculationInput
{
    Amount = 8000m,
    DateStart = new DateTime(2026, 7, 10),
    DateEnd = new DateTime(2026, 8, 9),
    InterestType = InterestType.CommercialTransaction // albo CommercialTransactionPublicHealthcare
};

decimal commercialInterest = await calculator.CalculateInterestAsync(commercial); // 90,41
```

Reguły i sposób wyznaczania `DateStart` opisuje sekcja "Odsetki w transakcjach handlowych".

### Co dzieje się podczas wywołania

`CalculateInterestAsync` robi kolejno:

1. Sprawdza, że `input` nie jest `null` (inaczej `ArgumentNullException`).
2. Jeśli `ShiftDeadlineForHolidays = true` (domyślnie), a termin płatności wypada w dzień wolny od pracy, przesuwa go na następny dzień roboczy (na kopii; `input` nie jest zmieniany).
3. Jeśli termin płatności (po ewentualnym przesunięciu) nie jest wcześniejszy niż dzień wpłaty (wpłata w terminie), zwraca `0` i w ogóle nie odpytuje źródła stóp.
4. Pobiera od dostawcy stóp, wybranego przy tworzeniu kalkulatora, całą historię stóp (`IInterestRateProvider.GetRatesAsync`): z archiwum zaszytego w bibliotece (`EmbeddedRateProvider`) albo z NBP (`NbpRateProvider`, z pamięcią podręczną; pierwsze pobranie następuje przy pierwszym liczeniu, które potrzebuje stóp).
5. Przekazuje kwotę, daty, stopy i rodzaj odsetek do czystej arytmetyki odsetek (bez bazy i bez zależności): `StatutoryInterestMath.Calculate` dla odsetek z Kodeksu cywilnego, `CommercialInterestMath.Calculate` dla odsetek w transakcjach handlowych albo `TaxInterestMath.Calculate` dla odsetek podatkowych. Odsetki z Kodeksu cywilnego dzieli ona na odcinki w dniach zmiany stopy i na granicy lat, a odsetki handlowe na półrocza; liczy odsetki z podziałem na 365 lub 366 dni (podatkowe zawsze 365), zaokrągla osobno każdy okres o stałej stopie i sumuje (szczegóły w sekcjach "Zasady obliczeń", "Odsetki w transakcjach handlowych" i "Odsetki podatkowe").

`StatutoryInterestMath.Calculate(amount, dateStart, dateEnd, rates, interestType)` (przeciążenie bez rodzaju liczy odsetki ustawowe za opóźnienie) i `CommercialInterestMath.Calculate` (te same argumenty; przeciążenie bez rodzaju liczy `CommercialTransaction`) są publiczne, więc można ich użyć bezpośrednio, jeśli stopy masz już w pamięci.

### Konstruktory kalkulatora

- `new LocalInterestCalculator()` - stopy zaszyte w bibliotece, bez internetu.
- `new LocalInterestCalculator(new LocalInterestCalculatorOptions { UseOnlineRates = true })` - stopy pobierane z NBP. Pobranie następuje przy pierwszym liczeniu (nie w konstruktorze), a pobrane stopy są trzymane w pamięci przez `OnlineCacheDuration` (domyślnie godzinę; `TimeSpan.Zero` wyłącza pamięć podręczną), po czym są pobierane ponownie, więc długo działający kalkulator nie liczy po starych stawkach.
- `new LocalInterestCalculator(provider)` - własny dostawca (`IInterestRateProvider`), np. w testach.

```csharp
var calculator = new LocalInterestCalculator(new LocalInterestCalculatorOptions
{
    UseOnlineRates = true,
    OnlineCacheDuration = TimeSpan.FromMinutes(30) // opcjonalnie; domyślnie 1 godzina
});
```

`IInterestCalculator` można wstrzykiwać (DI) i podmieniać w testach logiki, która korzysta z odsetek.

`CalculateInterestAsync` i `GetRatesAsync` przyjmują opcjonalny `CancellationToken`. Przy stopach z NBP i włączonej pamięci podręcznej anulowanie kończy czekanie tego jednego wywołującego (`OperationCanceledException`), a wspólne pobranie trwa dalej dla pozostałych; przy `OnlineCacheDuration = TimeSpan.Zero` przerywa samo pobieranie.

### Błędy

- `BusinessException` - okres zaczyna się przed 1 stycznia 2016 r. albo w dostarczonych danych brakuje stopy na któryś dzień okresu.
- `InvalidOperationException` - dane o stopach są niewiarygodne (stopa poza zakresem 0-25%, zmiana o więcej niż 3 p.p. między kolejnymi wpisami, powtórzona data, pusta historia; stopa lombardowa poza zakresem 0-30% albo zmiana o więcej niż 4 p.p.).
- `BusinessException` dla odsetek podatkowych także wtedy, gdy w stopach brakuje stopy lombardowej na któryś dzień okresu.
- Przy `UseOnlineRates = true` awaria NBP kończy się wyjątkiem; biblioteka nie wraca po cichu do stóp zaszytych, a następne liczenie próbuje pobrać stopy ponownie. Możliwe wyjątki:
  - `HttpRequestException` - błąd połączenia albo odpowiedź HTTP z kodem błędu,
  - `TaskCanceledException` - przekroczony limit czasu pobierania (30 s na plik); to także `OperationCanceledException`, więc od anulowania przez wywołującego odróżnia je to, że przekazany token nie jest anulowany,
  - `XmlException` - pobrana treść nie jest poprawnym XML-em,
  - `FormatException` - XML ma nieoczekiwaną strukturę, brakuje w nim stopy referencyjnej albo ma złą datę lub liczbę,
  - `InvalidOperationException` - dane są niewiarygodne (zobacz wyżej) albo pliki NBP podają różne stopy dla tej samej daty.
- `ArgumentException` przy liczeniu - nie podano `DateEnd`; `ArgumentOutOfRangeException` - nieznany `InterestType` (także gdy wpłata jest w terminie).
- `ArgumentNullException` / `ArgumentOutOfRangeException` przy tworzeniu kalkulatora - brak opcji albo ujemny `OnlineCacheDuration`.

## Rodzaje odsetek

Rodzaj wybiera `InterestCalculationInput.InterestType`. Odsetki z Kodeksu cywilnego liczą się od stopy referencyjnej NBP i różnią się stałym dodatkiem do niej oraz mnożnikiem; odsetki w transakcjach handlowych też od stopy referencyjnej, ale z pierwszego dnia półrocza (sekcja "Odsetki w transakcjach handlowych"); odsetki podatkowe liczą się od stopy lombardowej NBP (sekcja "Odsetki podatkowe"):

| `InterestType` | Stopa roczna | Podstawa |
|---|---|---|
| `StatutoryDelay` (domyślny) | stopa referencyjna + 5,5 p.p. | odsetki ustawowe za opóźnienie, art. 481 § 2 KC |
| `StatutoryCapital` | stopa referencyjna + 3,5 p.p. | odsetki ustawowe (kapitałowe), art. 359 § 2 KC |
| `MaximumCapital` | 2 × (stopa referencyjna + 3,5 p.p.) | odsetki maksymalne, art. 359 § 2¹ KC |
| `MaximumDelay` | 2 × (stopa referencyjna + 5,5 p.p.) | odsetki maksymalne za opóźnienie, art. 481 § 2¹ KC |
| `TaxBasic` | 200% stopy lombardowej + 2 p.p., nie mniej niż 8% | odsetki za zwłokę od zaległości podatkowej, art. 56 OP |
| `TaxReduced` | 50% stopy podstawowej (`TaxBasic`) | stawka obniżona, art. 56a OP |
| `TaxIncreased` | 150% stopy podstawowej (`TaxBasic`) | stawka podwyższona (VAT i akcyza), art. 56b OP |
| `CommercialTransaction` | stopa referencyjna z pierwszego dnia półrocza + 10 p.p. (do końca 2019 r. + 8 p.p.) | odsetki za opóźnienie w transakcjach handlowych, art. 4 pkt 3 i art. 11b ustawy o przeciwdziałaniu nadmiernym opóźnieniom w transakcjach handlowych |
| `CommercialTransactionPublicHealthcare` | stopa referencyjna z pierwszego dnia półrocza + 8 p.p. | j.w., gdy dłużnikiem jest publiczny podmiot leczniczy (art. 4 pkt 3 lit. a) |

Rodzaje z Kodeksu cywilnego i odsetki w transakcjach handlowych mają wspólne zasady dni (365 albo 366), przesuwania terminu i zaokrąglania do groszy; odsetki podatkowe liczą się inaczej (zobacz niżej).

## Odsetki w transakcjach handlowych

Odsetki w transakcjach handlowych (`CommercialTransaction`, `CommercialTransactionPublicHealthcare`) różnią się od odsetek z Kodeksu cywilnego tym, że stopa referencyjna NBP nie zmienia się w dniu zmiany stopy, tylko jest brana z pierwszego dnia półrocza i obowiązuje przez całe półrocze (art. 11b ustawy): dla odsetek za okres 1.01-30.06 stopa z 1 stycznia, a dla odsetek za okres 1.07-31.12 stopa z 1 lipca. Okres od terminu do wpłaty dzielimy więc na części w granicach półroczy, a każdej części liczymy odsetki od stawki tego półrocza. Stopa, która zaczyna obowiązywać dokładnie 1 stycznia albo 1 lipca, jest stopą tego półrocza.

Dodatek do stopy referencyjnej zależy od dnia, za który naliczamy odsetki (a nie od daty zawarcia umowy): do końca 2019 r. wynosił 8 p.p. dla każdego dłużnika, od 1 stycznia 2020 r. wynosi 10 p.p., a gdy dłużnikiem jest publiczny podmiot leczniczy, zawsze 8 p.p. Dla transakcji zawartych przed 2020 r., w których odsetki biegną po 1 stycznia 2020 r., przepisy przejściowe (art. 20 ustawy z 19.07.2019) dopuszczają też odczytanie, że do całego okresu stosuje się dawny dodatek 8 p.p.; biblioteka tego nie rozróżnia, bo nie zna daty umowy.

Przykład: 8000 zł, termin 10.07.2026, wpłata 9.08.2026. Stopa referencyjna z 1.07.2026 to 3,75%, więc stawka wynosi 13,75%: 8000 × 13,75% × 30 / 365 = 90,41 zł.

```csharp
var input = new InterestCalculationInput
{
    Amount = 8000m,
    DateStart = new DateTime(2026, 7, 10),
    DateEnd = new DateTime(2026, 8, 9),
    InterestType = InterestType.CommercialTransaction
};
```

`DateStart` to ostatni dzień terminu płatności, a odsetki naliczamy od dnia następnego. Biblioteka nie wyznacza, kiedy odsetki zaczynają biec; to musi zrobić wywołujący:

| Sytuacja | `DateStart` |
|---|---|
| termin zapłaty z umowy (art. 7 ust. 1) | ostatni dzień terminu z umowy |
| brak terminu w umowie albo termin zapłaty dłuższy niż 30 dni i wierzyciel nie jest dużym przedsiębiorcą (art. 5, art. 6 ust. 1) | dzień spełnienia świadczenia (i doręczenia faktury) + 30 dni |
| termin z umowy dłuższy niż dopuszczalny (art. 7 ust. 3) | dzień doręczenia faktury + 60 dni |
| dłużnik to podmiot publiczny (art. 8) | doręczenie faktury + 30 dni (dla podmiotu leczniczego + 60 dni), jeśli umowny termin jest dłuższy |

Poza zakresem biblioteki: odsetki umowne wyższe od ustawowych (art. 7 ust. 1), rekompensata za koszty odzyskiwania należności 40/70/100 euro (art. 10), wyłączenia z art. 3 ustawy (m.in. upadłość, restrukturyzacja, umowy bankowe) oraz płatności częściowe (art. 11: każdą niezapłaconą część licz osobno). Ustawa nie określa podstawy roku ani zaokrąglania, więc stosujemy te same zasady co w odsetkach z Kodeksu cywilnego (365 albo 366 dni, zaokrąglenie do groszy osobno dla każdego półrocza). Okresy liczymy od 1 stycznia 2016 r.

## Zasady obliczeń

- Odsetki ustawowe za opóźnienie (art. 481 KC): stopa referencyjna NBP + 5,5 p.p. (pozostałe rodzaje: zobacz sekcję "Rodzaje odsetek"); liczymy okresy od 1 stycznia 2016 r. (wcześniej stawkę ustalała Rada Ministrów rozporządzeniami, więc wcześniejszych okresów biblioteka nie liczy)
- Rok liczony jako 365 dni lub 366 jeśli rok jest przestępny
- Dni liczymy od pierwszego dnia po terminie zapłaty do dnia zapłaty włącznie
- Termin płatności, który wypada w dzień wolny od pracy, przesuwamy na następny dzień roboczy (art. 115 KC), chyba że wyłączono `ShiftDeadlineForHolidays`; szczegóły w sekcji "Przesuwanie terminu płatności"
- Zaokrąglenie do groszy osobno dla każdego okresu o stałej stopie (połówki w górę), a dopiero potem sumowanie

## Odsetki podatkowe

Rodzaje `TaxBasic`, `TaxReduced` i `TaxIncreased` liczą odsetki za zwłokę od zaległości podatkowych (`TaxInterestMath`):

- stopa podstawowa to 200% podstawowej stopy lombardowej NBP + 2 p.p., ale nie mniej niż 8% w skali roku; stawka obniżona to 50%, a podwyższona 150% stopy podstawowej,
- stopa zmienia się od dnia zmiany stopy lombardowej, a odsetki liczymy osobno dla każdego okresu o stałej stopie: kwota × stopa × liczba dni / 365,
- rok zawsze liczy się jako 365 dni, także przestępny (inaczej niż w odsetkach cywilnych),
- odsetki liczymy za dni od następnego po terminie do dnia zapłaty włącznie,
- suma odsetek za wszystkie okresy jest zaokrąglana raz, do pełnych złotych: końcówki poniżej 50 groszy odrzucamy, a 50 groszy i więcej zaokrąglamy w górę (art. 63 § 1 OP); wynik jest więc w pełnych złotych, nie w groszach,
- termin płatności w sobotę lub inny dzień wolny przesuwa się na następny dzień roboczy we wszystkich latach (art. 12 § 5 OP), także w 2016 r., gdy w prawie cywilnym sobota jeszcze terminu nie przesuwała,
- potrzebna jest stopa lombardowa na każdy dzień okresu; zaszyte archiwum ją zawiera, a przy własnym dostawcy stóp brak stopy lombardowej kończy się `BusinessException`.

Poza zakresem biblioteki: próg, poniżej którego odsetek się nie nalicza (art. 54 OP, powiązany z opłatą pocztową), warunki stosowania stawki obniżonej i podwyższonej (wybiera je wywołujący), odsetki od zaliczek i opłata prolongacyjna.

## Przesuwanie terminu płatności

Zgodnie z art. 115 KC, jeśli koniec terminu przypada na dzień ustawowo wolny od pracy, termin upływa następnego dnia, który nie jest dniem wolnym. Odsetki liczymy wtedy od dnia następnego po przesuniętym terminie, a wpłata w przesuniętym terminie jest wpłatą w terminie (odsetki `0`).

Za dzień wolny uznajemy (kalendarz liczony w kodzie, bez internetu i bez zależności):

- niedziele oraz soboty od 1 stycznia 2017 r. (w 2016 r. sobota jeszcze terminu nie przesuwała),
- święta stałe: 1.01, 6.01 (od 2011 r.), 1.05, 3.05, 15.08, 1.11, 11.11, 24.12 (od 2025 r.), 25.12, 26.12,
- jednorazowo 12.11.2018 (setna rocznica odzyskania niepodległości),
- święta ruchome: niedziela i poniedziałek wielkanocny, Zielone Świątki (niedziela), Boże Ciało.

Gdy dni wolne następują po sobie, termin przesuwa się za cały ciąg, np. termin 24.12.2025 daje poniedziałek 29.12.2025.

Przesuwanie jest domyślnie włączone. Żeby liczyć odsetki od terminu podanego dosłownie, ustaw `InterestCalculationInput.ShiftDeadlineForHolidays = false`.

Kalendarz dni wolnych jest wewnętrzną częścią biblioteki i nie należy do jej publicznego API. Dla odsetek podatkowych sobota jest dniem wolnym we wszystkich latach (tak jak w prawie podatkowym), także przed 2017 r.

## Stopy procentowe NBP

Biblioteka ma zaszyte archiwum stóp NBP (od 1998 r.), więc działa bez internetu. Zna jednak tylko stopy z chwili wydania wersji.
Dzień, do którego zaszyte stopy zostały sprawdzone, podaje `EmbeddedRateProvider.VerifiedUpTo`. Okres liczony po tej dacie
może pominąć zmianę stopy, którą ta wersja biblioteki jeszcze nie zna.

Żeby liczyć z aktualnymi stopami, utwórz kalkulator z `LocalInterestCalculatorOptions.UseOnlineRates = true` (domyślnie `false`). Biblioteka pobierze wtedy
stopy z plików NBP na `static.nbp.pl` (archiwum i plik z bieżącymi stopami), sprawdzi je i użyje zamiast zaszytych.
Jeśli NBP jest niedostępne albo poda błędne dane, liczenie kończy się wyjątkiem (biblioteka nie wraca po cichu do stóp zaszytych).
Pobrane stopy są trzymane w pamięci przez `OnlineCacheDuration` (domyślnie godzinę; pamięć należy do instancji, więc kalkulator `LocalInterestCalculator` warto utworzyć raz i używać ponownie).

### Automatyczna aktualizacja zaszytych stóp

Zadanie w GitHub Actions codziennie porównuje archiwum NBP z zaszytym w bibliotece. Gdy NBP zmieni stopę, archiwum jest podmieniane, a nowa wersja poprawkowa paczki trafia na NuGet. Raz w miesiącu wychodzi też wersja z samym podbitym `EmbeddedRateProvider.VerifiedUpTo`, żeby ta data nie starzała się między zmianami stóp. Dzięki temu wystarczy aktualizować pakiet: można użyć wersji pływającej w `PackageReference` (np. `Version="1.*"`) albo włączyć Dependabota dla NuGet.

## Struktura biblioteki

- `IInterestCalculator` / `LocalInterestCalculator` - punkt wejścia, liczenie odsetek dla jednej kwoty i okresu.
- `InterestCalculationInput` - dane wejściowe (kwota, daty, `InterestType`, `ShiftDeadlineForHolidays`).
- `LocalInterestCalculatorOptions` - ustawienia kalkulatora (`UseOnlineRates`, `OnlineCacheDuration`).
- `InterestType` - rodzaj odsetek (ustawowe za opóźnienie, ustawowe kapitałowe, maksymalne kapitałowe, maksymalne za opóźnienie, podatkowe: podstawowe, obniżone, podwyższone, w transakcjach handlowych).
- `StatutoryInterestMath` - arytmetyka odsetek ustawowych i maksymalnych z Kodeksu cywilnego.
- `CommercialInterestMath` - arytmetyka odsetek w transakcjach handlowych (stopa z pierwszego dnia półrocza).
- `TaxInterestMath` - arytmetyka odsetek podatkowych.
- Kalendarz polskich dni wolnych od pracy i przesuwanie terminu na następny dzień roboczy (klasa wewnętrzna, nie jest częścią publicznego API).
- `IInterestRateProvider` - źródło historii stóp; implementacje: `EmbeddedRateProvider` (zaszyte archiwum) i `NbpRateProvider` (NBP, z pamięcią podręczną).
- `InterestRatePeriod` - stopa referencyjna (i opcjonalnie lombardowa) obowiązująca od danego dnia.
- Pobieranie i parsowanie plików NBP (klasy wewnętrzne, nie są częścią publicznego API).
- `RateHistory` - sprawdzanie wiarygodności stóp (wewnętrzne).
- `BusinessException` - błędy wynikające z danych (np. brak stopy).

## Platformy

`netstandard2.0` (m.in. .NET Framework 4.6.1 i nowszy, .NET Core 2.0 i nowszy, .NET 5 i nowsze, w tym .NET 11). Biblioteka jest wydawana tylko w jednej wersji.

### Pobieranie stóp z NBP na .NET Framework

Domyślny tryb (zaszyte archiwum stóp, bez internetu) działa na wszystkich wymienionych platformach. Pobieranie stóp z NBP (`UseOnlineRates = true` albo `NbpRateProvider`) wymaga jednak TLS 1.2. Aplikacje na .NET Framework 4.7 i nowszym używają domyślnych ustawień systemu, więc nie trzeba nic robić. Aplikacje celujące w starszą wersję .NET Framework (4.6.x) mogą mieć TLS 1.2 domyślnie wyłączony; wtedy należy włączyć go raz, na starcie aplikacji:

```csharp
ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
```

Biblioteka sama tego nie robi, bo to ustawienie dotyczy całego procesu, a nie tylko tej biblioteki.

## Licencja

MIT (zobacz plik `LICENSE`).

## Budowanie

Wymagany .NET 11 SDK.

```
dotnet test
dotnet pack PolishInterest -c Release -o artifacts
```
