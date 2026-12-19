# Propozycje zmian w projekcie PolishInterest - lista i status

Zrobione punkty są usuwane z listy (historia w gicie); poniżej zostaje tylko to, co jeszcze otwarte.
Legenda: `[ ]` czeka na kolejną iterację, `[x]` zrobione (przy porządkowaniu listy usuwamy je bez zmiany numeracji, więc w numeracji punktów i podpunktów są luki; historia w gicie), `[-]` zamierzone / rozwiązywane inaczej (nie ruszamy).
Zasada: zmiany duże lub ryzykowne najpierw rozpisujemy w planie i dopiero po akceptacji wprowadzamy.

Kod, zmienne itp. piszemy po angielsku. Komentarze w kodzie, dokumentację, commity itp. po polsku.

Uwaga: Nie umieszczać w kodzie odwołań do punktów z tego pliku, ponieważ zamknięte punkty są podczas czyszczenia usuwane.

## Lista zmian

- [ ] **20. Publikacja na NuGet** (zrobione 2026-12-19: sekcja "Użycie" w README, wersja 1.0.0, autor, adres repozytorium i SourceLink w csproj, kalendarz świąt ukryty jako `internal`; licencja MIT (plik `LICENSE` w repo, `PackageLicenseExpression` w csproj i sekcja w README); zostaje punkt 29)
- [ ] **21. Automat aktualizacji zaszytych stóp** (zadanie w GitHub Actions uruchamiane codziennie: pobiera pliki NBP, porównuje z zaszytym archiwum, a przy różnicy podmienia plik (kopia bez zmian), ustawia `EmbeddedRateProvider.VerifiedUpTo` na dzień sprawdzenia, uruchamia testy i publikuje nową wersję poprawkową na NuGet; do rozważenia: daty wejścia w życie w pliku to czwartki, więc być może NBP ogłasza stopę dzień wcześniej i da się wydać paczkę przed jej wejściem w życie; opisać w README, że użytkownicy mogą używać wersji pływającej w `PackageReference` albo Dependabota)
- [ ] **22. Nazwa i podział biblioteki** (decyzja 2026-12-19: na 1.0 kalendarz jest wewnętrzny (`internal`), a podział na dwie biblioteki robimy dopiero po 1.0, więc punkt nie blokuje publikacji; dodanie nowych publicznych klas po 1.0 nie łamie API; rekomendacja: dwie biblioteki, szczegóły w sekcji Plany, do akceptacji; do rozważenia przed publikacją na NuGet: zostaje PolishInterest czy zmieniamy nazwę na ogólniejszą, która obejmie odsetki i dni wolne, czy rozbijamy to na dwie osobne biblioteki, odsetki oraz kalendarz dni wolnych `PolishHolidays`)
- [x] **23. TLS na .NET Framework** (zrobione 2026-12-19: biblioteka nie zmienia ustawień TLS procesu, a README w sekcji "Platformy" opisuje, co zrobić na .NET Framework 4.6.x; nie sprawdzone na prawdziwym 4.6.x, bo brak środowiska; pierwotnie: README obiecuje .NET Framework 4.6.1+, a `NbpReferenceRateSource` nie włącza TLS 1.2, więc na starszych frameworkach `UseOnlineRates = true` może się nie połączyć; rozwiązać w kodzie albo opisać w README, albo zawęzić obiecane platformy)
- [x] **24. Aktualność zaszytych stóp w dniu wydania** (zrobione 2026-12-19: zaszyte stopy (referencyjna 3,75%, lombardowa 4,25% od 5.03.2026) zgadzają się z aktualnymi, RPP na grudniowym posiedzeniu nic nie zmieniła, `VerifiedUpTo` ustawione na 2026-12-19; sprawdzone na podstawie serwisów informacyjnych cytujących komunikat NBP, nie na pliku XML NBP; jeśli publikacja będzie później, zwłaszcza po pierwszym posiedzeniu RPP w 2027 r., powtórzyć sprawdzenie; pierwotnie: przed publikacją sprawdzić stopy NBP, w razie zmiany zaktualizować archiwum w `PolishInterest/Data` i `EmbeddedRateProvider.VerifiedUpTo`)
- [x] **25. Dokumentacja XML publicznych członków** (zrobione 2026-12-19; pierwotnie: brakuje komentarzy m.in. przy `EmbeddedRateProvider.GetRatesAsync`, `NbpRateProvider` (konstruktory i `GetRatesAsync`), publicznych składowych `NbpReferenceRateSource` i `InterestCalculationInput.Clone`, co daje ostrzeżenia CS1591; uzupełnić komentarze albo świadomie je wyciszyć)
- [x] **26. Zawężenie publicznego API przed 1.0** (zrobione 2026-12-19: `internal` są teraz `NbpReferenceRateSource`, `NbpReferenceRateXmlParser`, `IReferenceRateSource` i `ReferenceRateEntry`, a `NbpRateProvider` ma publiczne tylko konstruktory bez parametrów i z czasem pamięci podręcznej; publiczne zostają klasy `*InterestMath`, bo README opisuje ich użycie; pierwotnie: przejrzeć, co ma być publiczne na stałe: `NbpReferenceRateXmlParser`, `NbpReferenceRateSource.Merge`, `ReferenceRateEntry`, `IReferenceRateSource`, klasy `*InterestMath`; resztę zrobić `internal`, bo po 1.0 każda publiczna składowa podlega wersjonowaniu semantycznemu)
- [x] **27. Odwołanie do zewnętrznego narzędzia w publicznej dokumentacji** (zrobione 2026-12-19; pierwotnie: komentarz `StatutoryInterestMath.Calculate` zawiera zdanie o tym, jak liczył inny program; przeformułować tak, żeby opisywał samą regułę)
- [x] **28. README: uzupełnienia** (zrobione 2026-12-19: sekcja "Instalacja", opis TLS i platform, opis publicznego API po zawężeniu; pierwotnie: po decyzji z punktu 23 zaktualizować opis platform; opis publicznego API po zawężeniu z punktu 26 jest już poprawiony, a `ReferenceRateEntry` jest wewnętrzny, więc nie wchodzi do sekcji "Struktura biblioteki")
- [ ] **29. Wydanie 1.0** (stan 2026-12-19: nazwa wolna na nuget.org, `dotnet build -c Release`, `dotnet test` i `dotnet pack` przeszły (powstały `PolishInterest.1.0.0.nupkg` i `.snupkg`); zostaje przegląd zawartości paczki i publikacja; pierwotna kolejność: punkty 23-28 (zrobione), sprawdzenie, czy nazwa PolishInterest jest wolna na nuget.org, `dotnet build -c Release`, `dotnet test`, `dotnet pack`, przegląd zawartości paczki, dopiero potem publikacja)


## Plany (do akceptacji przed wdrożeniem)

### 22. Podział na dwie biblioteki: PolishHolidays i PolishInterest

**Decyzja (2026-12-19): na wersję 1.0 kalendarz zostaje wewnątrz `PolishInterest` jako klasa `internal` (bez publicznego API); podział na dwie biblioteki dopiero po 1.0.** **Stan (2026-12-16): plan do akceptacji, w kodzie nic nie zmieniono. Rekomendacja: dwie biblioteki. Zatwierdzone: nazwa klasy `PolishCalendar`, zestaw publicznych metod i zakres lat od 2011 (decyzje 3, 4 i 6); reszta planu czeka na akceptację.**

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
