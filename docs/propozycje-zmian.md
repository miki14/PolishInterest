# Propozycje zmian w projekcie PolishInterest - lista i status

Zrobione punkty są usuwane z listy (historia w gicie); poniżej zostaje tylko to, co jeszcze otwarte.
Legenda: `[ ]` czeka na kolejną iterację, `[x]` zrobione (przy porządkowaniu listy usuwamy je bez zmiany numeracji, więc w numeracji punktów i podpunktów są luki; historia w gicie), `[-]` zamierzone / rozwiązywane inaczej (nie ruszamy).
Zasada: zmiany duże lub ryzykowne najpierw rozpisujemy w planie i dopiero po akceptacji wprowadzamy.

Uwaga: Nie umieszczać w kodzie odwołań do punktów z tego pliku, ponieważ zamknięte punkty są podczas czyszczenia usuwane.

## Lista zmian

- [ ] **1. Przeniesienie istniejącego kodu z ADM** (plan do akceptacji, szczegóły w sekcji "Plany")
- [ ] **2. Przesuwać termin płatności jeśli wypada w święto**
- [ ] **3. Dodać inne typy odsetek**
- [ ] **4. Publikacja na NuGet**


## Plany (do akceptacji przed wdrożeniem)

### 1. Przeniesienie istniejącego kodu z ADM

**Plan do akceptacji, nic nie wdrożone. ADM zostaje bez zmian (tylko kopiujemy); podpięcie biblioteki i usunięcie kodu z ADM dopiero, gdy biblioteka będzie gotowa.**

Zakres: kopiujemy z `ADM.Core/Services/Interest` pliki `StatutoryInterestMath`, `LocalInterestCalculator`, `IInterestCalculator`, `IInterestRateProvider`, `InterestRatePeriod`, `InterestCalculationInput` oraz testy `StatutoryInterestMathTests` i `LocalInterestCalculatorTests`. Źródło stóp z NBP (`IReferenceRateSource`, `NbpReferenceRateSource`, `NbpReferenceRateXmlParser`, `ReferenceRateEntry` i ich testy) też kopiujemy, patrz "Zmiana pobierania stóp". Nie kopiujemy kodu związanego z bazą i programem ADM (`InterestRateProvider`, `InterestRateUpdater`, `InterestRateMails`, encje, migracja), `InterestStartDateType`, DTO wydruków ani `InterestCalculationOutput` (wygląda na model podziału wpłaty; do sprawdzenia).

Reguły liczenia bez zmian, wyniki co do grosza jak w ADM: odsetki od dnia po terminie do dnia wpłaty włącznie, stopa referencyjna NBP + 5,5 p.p., 365 albo 366 dni zależnie od roku, zaokrąglanie osobno dla każdej stopy (połówki w górę). Testy przenosimy 1:1 (te same przypadki i oczekiwane kwoty). Zmienia się tylko skąd biorą się stopy.

Szkielet: pliki `InterestCalculator`, `InterestResult`, `InterestSegment`, `RateChange` i `InterestCalculatorTests` zostały 2026-12-14 przemianowane na `*.do-usuniecia` (użytkownik je skasuje). Liczyły zawsze przez 365 dni, więc dawały inne wyniki niż ADM.

Decyzje:

1. **Platformy docelowe (propozycja, do potwierdzenia).** W publicznym API zamiast `DateOnly` używamy `DateTime` (data bez godziny, normalizowana przez `.Date`), dzięki czemu zostają cele szkieletu `netstandard2.0;net462;net8.0;net10.0`. Do zamiany przy kopiowaniu: `record` na zwykłą klasę (brak `IsExternalInit` na `netstandard2.0`), `ArgumentNullException.ThrowIfNull` na ręczne sprawdzenie, indeksy `[^1]`, `ReadAsStringAsync(CancellationToken)` (tylko nowsze platformy), atrybuty nullable (polyfill). Wyniki mają zostać co do grosza takie same, co pilnują przeniesione testy.
2. **Wyjątek (zdecydowane).** Własny `BusinessException` tylko w PolishInterest (same komunikaty, bez pól `Description`, `Code`, `ShouldSendEmail` z ADM), z tymi samymi komunikatami co dziś. Po podpięciu do ADM będą dwa typy o tej nazwie w różnych przestrzeniach nazw, więc trzeba będzie to rozstrzygnąć przy podpinaniu.
3. **Przestrzeń nazw (zdecydowane).** `PolishInterest` zamiast `ADM.Core.Services.Interest`; nazwy typów bez zmian.

Przyjęte domyślnie (do sprzeciwu): testy na samym xunit, bez Moq i FluentAssertions (ręczny fałszywy dostawca stóp zamiast Moq), te same przypadki.

**Zmiana pobierania stóp** (dopisane 2026-12-14):

- Dziś w ADM: stopy referencyjne pobiera nocą tryb headless do bazy (`InterestRateUpdater`) i tylko od 2016 roku; liczenie czyta je z bazy przez `IInterestRateProvider`.
- W bibliotece: stopy od początku historii udostępnianej przez NBP (chyba od 1999 roku; do potwierdzenia na pliku archiwum), bez bazy i bez procesu nocnego.
- Stawki znane w dniu wydania wersji zaszywamy w bibliotece (jako zasób wbudowany w pakiet). Sposób odświeżania zaszytych stóp przy kolejnych wydaniach do ustalenia.
- Przy liczeniu odsetek dochodzi parametr `bool` (nazwa do ustalenia). Gdy `true`, biblioteka pobiera stopy ze strony NBP na to jedno liczenie (bez zapisu i bez pamięci podręcznej między wywołaniami) i liczy z pobranych. Gdy `false`, używa zaszytych.
- Z ADM bierzemy gotowe pobieranie: archiwum i plik bieżący z `static.nbp.pl`, scalanie obu, zgłaszanie rozbieżności, ścisły parser (to kod bez bazy, już w `ADM.Core`). `IInterestRateProvider` zostaje jako punkt rozszerzenia, a biblioteka dostaje dwóch wbudowanych dostawców: zaszyty i z NBP.
- Do rozważenia: walidacja pobranych danych jak w `InterestRateUpdater` (stopa 0-25%, skok najwyżej 3 p.p., brak powtórzonych dat). Przy błędach wyjątek zamiast liczenia. Progi mogą nie pasować do starszej historii, więc trzeba je sprawdzić na danych od 1999.
- **Otwarte pytanie: reguła sprzed 2016.** `StatutoryInterestMath` odmawia liczenia okresów sprzed 2016-01-01, bo wtedy stopa była ustalana inną regułą. Stopy NBP od 1999 przydadzą się więc dopiero przy tamtych regułach albo przy innych typach odsetek. Na ten krok proponuję zostawić `FirstSupportedDate` = 2016-01-01, żeby zachować zachowanie ADM.
