# Propozycje zmian w projekcie PolishInterest - lista i status

Zrobione punkty są usuwane z listy (historia w gicie); poniżej zostaje tylko to, co jeszcze otwarte.
Legenda: `[ ]` czeka na kolejną iterację, `[x]` zrobione (przy porządkowaniu listy usuwamy je bez zmiany numeracji, więc w numeracji punktów i podpunktów są luki; historia w gicie), `[-]` zamierzone / rozwiązywane inaczej (nie ruszamy).
Zasada: zmiany duże lub ryzykowne najpierw rozpisujemy w planie i dopiero po akceptacji wprowadzamy.

Uwaga: Nie umieszczać w kodzie odwołań do punktów z tego pliku, ponieważ zamknięte punkty są podczas czyszczenia usuwane.

## Lista zmian

- [ ] **1. Przeniesienie istniejącego kodu z ADM** (plan do akceptacji, szczegóły w sekcji "Plany")
- [ ] **2. Przesuwać termin płatności jeśli wypada w święto**
- [ ] **3. Dodać inne typy odsetek**
- [ ] **4. Zmienić komunikat błędu o braku stopy** (obecny kończy się słowami "Uruchom aktualizację stóp odsetek", co w bibliotece nic nie znaczy; zmienić razem ze zmianą pobierania stóp)
- [ ] **20. Publikacja na NuGet**


## Plany (do akceptacji przed wdrożeniem)

### 1. Przeniesienie istniejącego kodu z ADM

**Stan (2026-12-14): kod i testy skopiowane i przeniesione na `DateTime`, ale bez uruchomienia `dotnet build` i `dotnet test` (nie mam jak ich uruchomić, do sprawdzenia przez użytkownika). Nie zrobione: zmiana pobierania stóp (sekcja poniżej). ADM zostaje bez zmian (tylko kopiujemy); podpięcie biblioteki i usunięcie kodu z ADM dopiero, gdy biblioteka będzie gotowa.**

Zakres: kopiujemy z `ADM.Core/Services/Interest` pliki `StatutoryInterestMath`, `LocalInterestCalculator`, `IInterestCalculator`, `IInterestRateProvider`, `InterestRatePeriod`, `InterestCalculationInput` oraz testy `StatutoryInterestMathTests` i `LocalInterestCalculatorTests`. Źródło stóp z NBP (`IReferenceRateSource`, `NbpReferenceRateSource`, `NbpReferenceRateXmlParser`, `ReferenceRateEntry` i ich testy) też kopiujemy, patrz "Zmiana pobierania stóp". Nie kopiujemy kodu związanego z bazą i programem ADM (`InterestRateProvider`, `InterestRateUpdater`, `InterestRateMails`, encje, migracja), `InterestStartDateType`, DTO wydruków ani `InterestCalculationOutput` (wygląda na model podziału wpłaty; do sprawdzenia).

Reguły liczenia bez zmian, wyniki co do grosza jak w ADM: odsetki od dnia po terminie do dnia wpłaty włącznie, stopa referencyjna NBP + 5,5 p.p., 365 albo 366 dni zależnie od roku, zaokrąglanie osobno dla każdej stopy (połówki w górę). Testy przenosimy 1:1 (te same przypadki i oczekiwane kwoty). Zmienia się tylko skąd biorą się stopy.

Szkielet: pliki `InterestCalculator`, `InterestResult`, `InterestSegment`, `RateChange` i `InterestCalculatorTests` zostały przemianowane na `*.do-usuniecia` i skasowane przez użytkownika. Liczyły zawsze przez 365 dni, więc dawały inne wyniki niż ADM.

Decyzje:

1. **Platformy docelowe (zdecydowane).** Biblioteka tylko w jednej wersji, `netstandard2.0` (bez utrzymywania równoległych bibliotek), a testy tylko na `net11.0` (bez osobnego przebiegu na .NET Framework). W publicznym API zamiast `DateOnly` używamy `DateTime` (data bez godziny, normalizowana przez `.Date`). Przy kopiowaniu zamienione: `ArgumentNullException.ThrowIfNull` na ręczne sprawdzenie, `ReadAsStringAsync()` bez tokena, a `record` zostaje dzięki polyfillowi `IsExternalInit`. Wyniki mają zostać co do grosza takie same, co pilnują przeniesione testy.
2. **Wyjątek (zdecydowane).** Własny `BusinessException` tylko w PolishInterest (same komunikaty, bez pól `Description`, `Code`, `ShouldSendEmail` z ADM), z tymi samymi komunikatami co dziś. Po podpięciu do ADM będą dwa typy o tej nazwie w różnych przestrzeniach nazw, więc trzeba będzie to rozstrzygnąć przy podpinaniu.
3. **Przestrzeń nazw (zdecydowane).** `PolishInterest` zamiast `ADM.Core.Services.Interest`; nazwy typów bez zmian.

Przyjęte domyślnie (do sprzeciwu): testy na samym xunit, bez Moq i FluentAssertions (ręczny fałszywy dostawca stóp zamiast Moq), te same przypadki.

**Zmiana pobierania stóp** (dopisane 2026-12-14):

- Dziś w ADM: stopy referencyjne pobiera nocą tryb headless do bazy (`InterestRateUpdater`) i tylko od 2016 roku; liczenie czyta je z bazy przez `IInterestRateProvider`.
- W bibliotece: stopy od początku historii udostępnianej przez NBP (w pobranym archiwum od 1998-02-26, ostatnia pozycja z 2026-03-05), bez bazy i bez procesu nocnego.
- Stawki znane w dniu wydania wersji zaszywamy w bibliotece (jako zasób wbudowany w pakiet). Sposób odświeżania zaszytych stóp przy kolejnych wydaniach do ustalenia.
- Przy liczeniu odsetek dochodzi parametr `bool` (nazwa do ustalenia). Gdy `true`, biblioteka pobiera stopy ze strony NBP na to jedno liczenie (bez zapisu i bez pamięci podręcznej między wywołaniami) i liczy z pobranych. Gdy `false`, używa zaszytych.
- Z ADM bierzemy gotowe pobieranie: archiwum i plik bieżący z `static.nbp.pl`, scalanie obu, zgłaszanie rozbieżności, ścisły parser (to kod bez bazy, już w `ADM.Core`). `IInterestRateProvider` zostaje jako punkt rozszerzenia, a biblioteka dostaje dwóch wbudowanych dostawców: zaszyty i z NBP.
- Do rozważenia: walidacja pobranych danych jak w `InterestRateUpdater` (stopa 0-25%, skok najwyżej 3 p.p., brak powtórzonych dat). Przy błędach wyjątek zamiast liczenia. Progi sprawdzone ręcznie na pobranym archiwum: największa stopa referencyjna to 24,00%, a największa zmiana między kolejnymi wpisami 2,5 p.p., więc stara historia mieści się w progach (do potwierdzenia testem na całym pliku).
- W archiwum są dwie pary kolejnych wpisów z tą samą stopą referencyjną (2001-11-29 i 2001-12-01 oraz 2009-06-25 i 2010-01-01). Skoro zaokrąglamy osobno każdy okres o stałej stopie, trzeba zdecydować, czy takie wpisy scalać przy wczytywaniu.
- **Pierwsza obsługiwana data (zdecydowane).** `FirstSupportedDate` ma być równe pierwszej stopie, jaką mamy w bibliotece (w pobranym archiwum 1998-02-26), a nie sztywne 2016-01-01. Do sprawdzenia przed publikacją: ADM odmawia dziś okresów sprzed 2016, bo według komentarza w jego kodzie obowiązywała wtedy inna reguła ustalania stopy. Po zmianie daty dla tamtych okresów liczymy wzorem "stopa NBP + 5,5 p.p.", który może nie odpowiadać przepisom. Testy `FirstSupportedDay_IsAllowed` i `PeriodStartingBeforeFirstSupportedDate_Throws` trzeba będzie dostosować.
