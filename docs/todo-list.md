# Propozycje zmian w projekcie PolishInterest - lista i status

Zrobione punkty są usuwane z listy (historia w gicie); poniżej zostaje tylko to, co jeszcze otwarte.
Legenda: `[ ]` czeka na kolejną iterację, `[x]` zrobione (przy porządkowaniu listy usuwamy je bez zmiany numeracji, więc w numeracji punktów i podpunktów są luki; historia w gicie), `[-]` zamierzone / rozwiązywane inaczej (nie ruszamy).
Zasada: zmiany duże lub ryzykowne najpierw rozpisujemy w planie i dopiero po akceptacji wprowadzamy.

Uwaga: Nie umieszczać w kodzie odwołań do punktów z tego pliku, ponieważ zamknięte punkty są podczas czyszczenia usuwane.

## Lista zmian

- [x] **1. Przeniesienie istniejącego kodu z ADM** (kod, testy i dostawcy stóp są w bibliotece, build i testy zielone 2026-12-15; podpięcie biblioteki do ADM i usunięcie kodu z ADM to osobna zmiana w ADM, szczegóły w sekcji "Plany")
- [ ] **2. Przesuwać termin płatności jeśli wypada w święto** (art. 115 KC: święto, a od 2017 r. także sobota; w 2016 r. sobota jeszcze nie przesuwała terminu; kalendarz świąt liczony w kodzie, z 6 stycznia od 2011 r. i 24 grudnia od 2025 r.; do rozstrzygnięcia, czy przesunięcie ma być domyślne, czy włączane flagą, bo zmienia wyniki względem ADM)
- [ ] **3. Dodać inne typy odsetek** (kolejność: odsetki ustawowe kapitałowe, stopa + 3,5 p.p., i maksymalne, czyli dwukrotność, na tym samym silniku; potem osobno odsetki podatkowe, które wymagają stopy lombardowej `lom` z XML, oraz odsetki w transakcjach handlowych, liczone w półroczach; zasady dni i zaokrąglania dla podatkowych sprawdzić w przepisach)
- [x] **4. Zmienić komunikat błędu o braku stopy** (zrobione razem ze zmianą pobierania stóp)
- [ ] **20. Publikacja na NuGet** (przed publikacją: sekcja "Użycie" w README, metadane w csproj: licencja, autorzy, adres repozytorium; `dotnet build` i `dotnet test` muszą przejść)
- [ ] **21. Automat aktualizacji zaszytych stóp** (zadanie w GitHub Actions uruchamiane codziennie: pobiera pliki NBP, porównuje z zaszytym archiwum, a przy różnicy podmienia plik (kopia bez zmian), ustawia `EmbeddedRateProvider.VerifiedUpTo` na dzień sprawdzenia, uruchamia testy i publikuje nową wersję poprawkową na NuGet; do rozważenia: daty wejścia w życie w pliku to czwartki, więc być może NBP ogłasza stopę dzień wcześniej i da się wydać paczkę przed jej wejściem w życie; opisać w README, że użytkownicy mogą używać wersji pływającej w `PackageReference` albo Dependabota)


## Plany (do akceptacji przed wdrożeniem)

### 1. Przeniesienie istniejącego kodu z ADM

**Stan (2026-12-15): kod i testy skopiowane i przeniesione na `DateTime`, dostawcy stóp (zaszyty i z NBP) dopisani razem z testami, build i testy zielone (sprawdzone przez użytkownika). ADM zostaje bez zmian (tylko kopiujemy); podpięcie biblioteki i usunięcie kodu z ADM dopiero, gdy biblioteka będzie gotowa.**

Zakres: kopiujemy z `ADM.Core/Services/Interest` pliki `StatutoryInterestMath`, `LocalInterestCalculator`, `IInterestCalculator`, `IInterestRateProvider`, `InterestRatePeriod`, `InterestCalculationInput` oraz testy `StatutoryInterestMathTests` i `LocalInterestCalculatorTests`. Źródło stóp z NBP (`IReferenceRateSource`, `NbpReferenceRateSource`, `NbpReferenceRateXmlParser`, `ReferenceRateEntry` i ich testy) też kopiujemy, patrz "Pobieranie stóp". Nie kopiujemy kodu związanego z bazą i programem ADM (`InterestRateProvider`, `InterestRateUpdater`, `InterestRateMails`, encje, migracja), `InterestStartDateType`, DTO wydruków ani `InterestCalculationOutput` (wygląda na model podziału wpłaty; do sprawdzenia).

Reguły liczenia bez zmian, wyniki co do grosza jak w ADM: odsetki od dnia po terminie do dnia wpłaty włącznie, stopa referencyjna NBP + 5,5 p.p., 365 albo 366 dni zależnie od roku, zaokrąglanie osobno dla każdej stopy (połówki w górę). Testy przenosimy 1:1 (te same przypadki i oczekiwane kwoty). Zmienia się tylko skąd biorą się stopy.

Szkielet: pliki `InterestCalculator`, `InterestResult`, `InterestSegment`, `RateChange` i `InterestCalculatorTests` zostały przemianowane na `*.do-usuniecia` i skasowane przez użytkownika. Liczyły zawsze przez 365 dni, więc dawały inne wyniki niż ADM.

Decyzje:

1. **Platformy docelowe (zdecydowane).** Biblioteka tylko w jednej wersji, `netstandard2.0` (bez utrzymywania równoległych bibliotek), a testy tylko na `net11.0` (bez osobnego przebiegu na .NET Framework). W publicznym API zamiast `DateOnly` używamy `DateTime` (data bez godziny, normalizowana przez `.Date`). Przy kopiowaniu zamienione: `ArgumentNullException.ThrowIfNull` na ręczne sprawdzenie, `ReadAsStringAsync()` bez tokena, a `record` zostaje dzięki polyfillowi `IsExternalInit`. Wyniki mają zostać co do grosza takie same, co pilnują przeniesione testy.
2. **Wyjątek (zdecydowane).** Własny `BusinessException` tylko w PolishInterest (same komunikaty, bez pól `Description`, `Code`, `ShouldSendEmail` z ADM), z tymi samymi komunikatami co dziś. Po podpięciu do ADM będą dwa typy o tej nazwie w różnych przestrzeniach nazw, więc trzeba będzie to rozstrzygnąć przy podpinaniu.
3. **Przestrzeń nazw (zdecydowane).** `PolishInterest` zamiast `ADM.Core.Services.Interest`; nazwy typów bez zmian.

Przyjęte domyślnie (do sprzeciwu): testy na samym xunit, bez Moq i FluentAssertions (ręczny fałszywy dostawca stóp zamiast Moq), te same przypadki.

**Pobieranie stóp** (zrobione 2026-12-15, build i testy zielone):

- Archiwum stóp NBP (od 1998-02-26) jest zaszyte w pakiecie jako zasób wbudowany. `EmbeddedRateProvider` czyta je i sprawdza raz. Publiczna data `EmbeddedRateProvider.VerifiedUpTo` mówi, do kiedy stopy sprawdzono z NBP; ustawiamy ją przy każdej aktualizacji zaszytych stóp.
- `InterestCalculationInput.UseOnlineRates` (domyślnie `false`) wybiera dostawcę. Dla `false` liczymy ze stóp zaszytych, bez internetu. Dla `true` `NbpRateProvider` pobiera stopy z NBP (archiwum i plik z bieżącymi stopami, scalone przez `NbpReferenceRateSource`) i liczy z pobranych.
- `NbpRateProvider` trzyma pobrane stopy w pamięci przez godzinę (konfigurowalne, zero wyłącza pamięć podręczną). Przy awarii NBP albo błędnych danych rzuca wyjątek; nie wraca po cichu do stóp zaszytych.
- Walidacja stóp (zaszytych i pobranych): stopa 0-25%, zmiana najwyżej 3 p.p. między kolejnymi wpisami, brak powtórzonych dat, niepusta historia. Sprawdzone ręcznie na archiwum: największa stopa to 24,00%, a największa zmiana 2,5 p.p. (potwierdzi to test na zaszytym pliku).
- `LocalInterestCalculator` ma konstruktor domyślny (zaszyty plus NBP), konstruktor z jednym dostawcą (używany w obu trybach) i konstruktor z dwoma dostawcami.
- Komunikat o braku stopy nie odsyła już do aktualizacji stóp: mówi, że w dostarczonych danych brakuje stopy na dany dzień.
- Powtórzone stopy w archiwum (2001-11-29 i 2001-12-01 oraz 2009-06-25 i 2010-01-01) nie mają znaczenia, bo są sprzed pierwszej obsługiwanej daty, więc ich nie scalamy.
- **Pierwsza obsługiwana data (zdecydowane 2026-12-15).** `FirstSupportedDate` zostaje 2016-01-01. Do końca 2015 r. odsetki ustawowe ustalała stałą stawką Rada Ministrów rozporządzeniami (nie wzorem ze stopy NBP), więc dla wcześniejszych okresów wzór "stopa referencyjna + 5,5 p.p." dałby błędne wyniki. Obsługa okresów sprzed 2016 wymagałaby osobnej tabeli stawek z rozporządzeń.
- Stopa obowiązująca 1.01.2016 zaczyna się jeszcze w 2015 r., więc zaszyte dane muszą zawierać wpisy sprzed 2016 (zawierają całe archiwum).
