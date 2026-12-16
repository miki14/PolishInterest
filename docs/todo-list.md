# Propozycje zmian w projekcie PolishInterest - lista i status

Zrobione punkty są usuwane z listy (historia w gicie); poniżej zostaje tylko to, co jeszcze otwarte.
Legenda: `[ ]` czeka na kolejną iterację, `[x]` zrobione (przy porządkowaniu listy usuwamy je bez zmiany numeracji, więc w numeracji punktów i podpunktów są luki; historia w gicie), `[-]` zamierzone / rozwiązywane inaczej (nie ruszamy).
Zasada: zmiany duże lub ryzykowne najpierw rozpisujemy w planie i dopiero po akceptacji wprowadzamy.

Kod, zmienne itp. piszemy po angielsku. Komentarze w kodzie, dokumentację, commity itp. po polsku.

Uwaga: Nie umieszczać w kodzie odwołań do punktów z tego pliku, ponieważ zamknięte punkty są podczas czyszczenia usuwane.

## Lista zmian

- [x] **3a. Odsetki ustawowe kapitałowe i maksymalne** (`InterestType`: ustawowe za opóźnienie, ustawowe kapitałowe, maksymalne kapitałowe, maksymalne za opóźnienie; ten sam silnik; zrobione 2026-12-16, testy i README dopisane, build i testy zielone, sprawdzone przez użytkownika)
- [x] **3b. Odsetki podatkowe** (`TaxBasic`, `TaxReduced`, `TaxIncreased`; stopa lombardowa `lom` z XML, osobna arytmetyka `TaxInterestMath`; zrobione 2026-12-16, testy i README dopisane, `dotnet build` i `dotnet test` do uruchomienia przez użytkownika)
- [ ] **4. Odsetki w transakcjach handlowych** (liczone w półroczach; do sprawdzenia w ustawie o terminach zapłaty w transakcjach handlowych: dodatek do stopy referencyjnej w czasie, z którego dnia bierzemy stopę dla danego półrocza; wymaga innego silnika niż odcinki wg dat zmian stóp, więc osobnego planu)
- [ ] **20. Publikacja na NuGet** (przed publikacją: sekcja "Użycie" w README, metadane w csproj: licencja, autorzy, adres repozytorium; `dotnet build` i `dotnet test` muszą przejść)
- [ ] **21. Automat aktualizacji zaszytych stóp** (zadanie w GitHub Actions uruchamiane codziennie: pobiera pliki NBP, porównuje z zaszytym archiwum, a przy różnicy podmienia plik (kopia bez zmian), ustawia `EmbeddedRateProvider.VerifiedUpTo` na dzień sprawdzenia, uruchamia testy i publikuje nową wersję poprawkową na NuGet; do rozważenia: daty wejścia w życie w pliku to czwartki, więc być może NBP ogłasza stopę dzień wcześniej i da się wydać paczkę przed jej wejściem w życie; opisać w README, że użytkownicy mogą używać wersji pływającej w `PackageReference` albo Dependabota)
- [ ] **22. Nazwa i podział biblioteki** (rekomendacja: dwie biblioteki, szczegóły w sekcji Plany, do akceptacji; do rozważenia przed publikacją na NuGet: zostaje PolishInterest czy zmieniamy nazwę na ogólniejszą, która obejmie odsetki i dni wolne, czy rozbijamy to na dwie osobne biblioteki, odsetki oraz kalendarz dni wolnych `PolishHolidays`)


## Plany (do akceptacji przed wdrożeniem)

### 3. Inne typy odsetek

**Stan (2026-12-16): 3a zrobione, build i testy zielone (sprawdzone przez użytkownika). 3b zrobione (kod, testy i README), czeka na potwierdzenie `dotnet build` i `dotnet test`. Transakcje handlowe wydzielone do osobnego punktu 4.**

**3a (zrobione).** Nowy publiczny `enum InterestType` (domyślnie `StatutoryDelay`) i właściwość `InterestCalculationInput.InterestType`. Stopa roczna to `(stopa referencyjna + dodatek) × mnożnik`: za opóźnienie dodatek 5,5 p.p., kapitałowe 3,5 p.p., maksymalne mnożnik 2 (art. 359 § 2 i 2¹ oraz art. 481 § 2 i 2¹ KC). `StatutoryInterestMath.Calculate` ma przeciążenie z rodzajem, stara sygnatura deleguje do niego z `StatutoryDelay`, więc dotychczasowe wyniki się nie zmieniają. Dni (365/366), zaokrąglanie osobno dla każdej stopy i zakres od 2016-01-01 bez zmian. Dla maksymalnych przyjęto obie odmiany (kapitałowe i za opóźnienie).

**3b (zrobione 2026-12-16): odsetki podatkowe (Ordynacja podatkowa).** Ustalenia z przepisów, które różnią się od pierwotnego założenia ("dwukrotność lombardowej"):

- Stawka podstawowa (art. 56 § 1 OP) to 200% podstawowej stopy lombardowej NBP plus 2 p.p., nie mniej niż 8% (przy obecnej lombardowej 4,25% daje to 10,5%). Obniżona (art. 56a) to 50%, a podwyższona (art. 56b, tylko VAT i akcyza) to 150% stawki podstawowej; minimum 8% dotyczy stawki podstawowej, nie obniżonej. Stawka zmienia się od dnia zmiany stopy lombardowej (art. 56c).
- Wzór z rozporządzenia Ministra Finansów z 22.08.2005: `kwota × dni × stawka / 365`, **zawsze 365, także w roku przestępnym** (w odsetkach cywilnych dzielimy przez 366). Przy zmianie stawki liczymy odrębnie za każdy okres, a **zaokrąglamy dopiero sumę, do pełnych złotych** (art. 63 § 1 OP: końcówki poniżej 50 groszy pomijamy, od 50 groszy podwyższamy). Odsetki cywilne zaokrąglamy do groszy osobno dla każdej stopy.
- Dni: od dnia następnego po terminie do dnia zapłaty włącznie, jak dotąd.
- Termin przypadający na dzień wolny lub sobotę przesuwa się na następny dzień roboczy również w 2016 r. (art. 12 § 5 OP; w KC sobota przesuwa dopiero od 2017 r.). Do potwierdzenia w tekście przepisu przy wdrażaniu.

Zakres:

- Stopa lombardowa: `ReferenceRateEntry` i `InterestRatePeriod` dostają `LombardRatePercent`; `NbpReferenceRateXmlParser` czyta `lom` z archiwum i z pliku z bieżącymi stopami, `RateHistory` je waliduje (zakres i maksymalny skok, po sprawdzeniu archiwum), `NbpReferenceRateSource` scala. Dotychczasowe konstruktory zostają, żeby nie psuć publicznego API; testy parsera, scalania i walidacji.
- Nowe wartości `InterestType`: `TaxBasic`, `TaxReduced`, `TaxIncreased`. Wywołujący sam wybiera odmianę, bo warunki jej stosowania (korekta deklaracji, VAT/akcyza) zależą od sprawy.
- Osobna arytmetyka (np. `TaxInterestMath`), bo reguły dni i zaokrąglania są inne niż w KC; wynik to pełne złote. Zakres od 2016-01-01 zostaje.
- Przesuwanie terminu dla odsetek podatkowych: soboty także w 2016 r. (osobny parametr w `PolishHolidays`).
- Poza zakresem (opisane w README): art. 54 OP (nienaliczanie odsetek poniżej progu zależnego od opłaty pocztowej), warunki stosowania stawki obniżonej i podwyższonej, odsetki od zaliczek na podatek (inny dzień końca naliczania), opłata prolongacyjna.
- Testy: rozpisane ręcznie przypadki dla każdej odmiany (stawka stała, zmiana lombardowej w trakcie okresu, rok przestępny z dzieleniem przez 365, zaokrąglenie sumy do złotych na granicy 50 groszy, minimum 8%).

### 22. Podział na dwie biblioteki: PolishHolidays i PolishInterest

**Stan (2026-12-16): plan do akceptacji, w kodzie nic nie zmieniono. Rekomendacja: dwie biblioteki. Zatwierdzone: nazwa klasy `PolishCalendar`, zestaw publicznych metod i zakres lat od 2011 (decyzje 3, 4 i 6); reszta planu czeka na akceptację.**

Cel: kalendarz dni wolnych od pracy ma być dostępny publicznie jako samodzielny pakiet NuGet (sprawdzenie, czy data jest dniem wolnym, najbliższy dzień roboczy po dacie itp.), a `PolishInterest` ma z niego korzystać jako ze zwykłej zależności.

Dlaczego dwie biblioteki, a nie jedna z ogólniejszą nazwą:

- Różni odbiorcy: kto chce tylko kalendarz, nie powinien dostawać kalkulatora odsetek, zaszytego archiwum stóp NBP ani kodu z `HttpClient`.
- Osobne wersjonowanie: automat z punktu 21 wydaje wersje poprawkowe przy każdej zmianie stóp; w jednej bibliotece każde takie wydanie byłoby też nową wersją kalendarza, który zmienia się rzadko (zmiana prawa o świętach).
- Nazwa: `PolishHolidays` i `PolishInterest` mówią dokładnie, co zawierają; ogólna nazwa obiecywałaby więcej i gorzej się wyszukiwała na NuGet.
- Zależność jest jednokierunkowa (odsetki zależą od świąt, nigdy odwrotnie), więc nie ma cyklu.

Decyzje do zatwierdzenia:

1. **Struktura.** Zostaje jedno repo i jedno solution. Dochodzą projekty `PolishHolidays` i `PolishHolidays.Tests` (obok `PolishInterest` i `PolishInterest.Tests`), wspólne `Directory.Build.props` zostaje. `PolishInterest` odwołuje się do `PolishHolidays` przez `ProjectReference`, a przy pakowaniu powstaje z tego zwykła zależność NuGet (dolna granica wersji, bez górnej). Nazwa repozytorium bez zmian.
2. **Platforma.** Jak w `PolishInterest`: `netstandard2.0`, testy na `net11.0`, w publicznym API `DateTime` (data bez godziny, normalizowana przez `.Date`). Biblioteka kalendarza bez żadnych zależności. Polyfill `IsExternalInit` tylko jeśli kalendarz go potrzebuje (osobna wewnętrzna kopia w projekcie).
3. **Nazwa klasy.** Przestrzeń nazw `PolishHolidays` z klasą o tej samej nazwie powoduje niewygodną kolizję przy odwołaniach (`PolishHolidays.PolishHolidays`). Zdecydowane (2026-12-16): przestrzeń nazw `PolishHolidays`, klasa statyczna `PolishCalendar`.
4. **Publiczne API pierwszej wersji (zdecydowane 2026-12-16).** Inspiracja: istniejące pakiety do polskich świąt (m.in. `Szyb.PolishHolidays` na NuGet, `poland-public-holidays` na npm) oferują zwykle tylko listę świąt roku i sprawdzenie daty; arytmetyki dni roboczych w nich nie ma, i to ma być przewaga tego pakietu.
   - `IsPublicHoliday(DateTime)`: tylko święta ustawowe wolne od pracy (z regułami lat: 6 stycznia od 2011 r., 24 grudnia od 2025 r.);
   - `TryGetPublicHoliday(DateTime, out PublicHoliday)`: jakie święto wypada w danym dniu (data i polska nazwa); `IsPublicHoliday` jest jego skrótem;
   - `IsNonWorkingDay(DateTime)`: święto, niedziela oraz sobota od 2017 r. (reguła art. 115 KC);
   - `NextBusinessDay(DateTime)`: najbliższy dzień roboczy ściśle po podanej dacie;
   - `ShiftToNextBusinessDay(DateTime)`: ta sama data, jeśli jest dniem roboczym, inaczej najbliższy następny (istniejąca metoda);
   - `AddBusinessDays(DateTime, int)`: dodanie lub odjęcie dni roboczych;
   - `GetPublicHolidays(int year)`: lista świąt roku (`PublicHoliday` z polami `Date` i `Name`, nazwa po polsku, np. "Boże Ciało").
   Na później (jeśli ktoś o to poprosi): `PreviousBusinessDay`, `CountBusinessDays`, angielskie nazwy świąt. Po publikacji każda publiczna metoda to zobowiązanie wobec wersjonowania semantycznego, więc zestaw zatwierdzamy przed punktem 20.
5. **Semantyka dnia roboczego.** "Dzień roboczy" oznacza tu regułę terminów cywilnoprawnych z art. 115 KC, a nie grafik pracownika: w prawie pracy sobota zależy od rozkładu czasu pracy, a święto w sobotę obniża wymiar czasu pracy. Opisujemy to w README i w komentarzach dokumentacyjnych metod, żeby nikt nie liczył nią dni urlopu.
6. **Zakres lat (zdecydowane 2026-12-16).** Reguły kodu są sprawdzone dla lat od 2011 (wprowadzenie 6 stycznia). Dla dat sprzed 2011 r. metody publiczne rzucają `ArgumentOutOfRangeException` z jasnym komunikatem zamiast zwracać wynik, którego nie weryfikowaliśmy (inne biblioteki nie sprawdzają historii prawa i zwracają święta także dla dawnych lat). Rozszerzenie zakresu (np. do 1990) wymaga najpierw sprawdzenia w ustawie o dniach wolnych od pracy i jej nowelizacjach, jak zmieniała się lista świąt; można to zrobić później bez łamania API. Górnej granicy nie ma, a README zaznacza, że reguły odpowiadają prawu z 2026 r. Dla `PolishInterest` bez znaczenia, bo liczy od 2016 r.

Zmiany w `PolishInterest`: usunięcie `PolishHolidays.cs` (kod przechodzi do nowego projektu), `LocalInterestCalculator` wywołuje publiczne API kalendarza (`ShiftToNextBusinessDay`), reszta bez zmian; wyniki i testy kalkulatora muszą zostać takie same co do grosza.

Testy (xunit, net11.0): istniejące `PolishHolidaysTests` przenosimy do `PolishHolidays.Tests` (te same przypadki), dodajemy testy nowych metod: `IsPublicHoliday` dla 6 stycznia 2010 i 2011 oraz 24 grudnia 2024 i 2025, `IsNonWorkingDay` dla soboty 2016 (nie) i 2017 (tak), `NextBusinessDay` przez serię 24-28.12.2025 oraz przez Wielkanoc, `AddBusinessDays` przez weekend i święto (w obie strony), `TryGetPublicHoliday` (nazwa święta, brak święta w zwykły dzień), `GetPublicHolidays` (liczba, daty i nazwy świąt w wybranych latach), data sprzed zakresu lat.

Wpływ na pozostałe punkty: punkt 20 obejmuje oba pakiety (README i metadane csproj osobno, publikacja najpierw `PolishHolidays`, potem `PolishInterest`); punkt 21 dotyczy tylko `PolishInterest`, a kalendarz wydajemy ręcznie przy zmianie prawa.

Kolejność wdrożenia po akceptacji: (1) nowe projekty i przeniesienie kodu oraz testów, build i testy zielone; (2) nowe publiczne API z testami; (3) README (osobne dla kalendarza, przykłady użycia) i aktualizacja punktów 20, 21 i 22 na liście.

Przyjęte domyślnie (do sprzeciwu): jedno repo, kalendarz bez zależności i bez konfiguracji (święta nie są parametryzowane przez użytkownika), te same narzędzia testowe co dotąd.
