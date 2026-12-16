# Propozycje zmian w projekcie PolishInterest - lista i status

Zrobione punkty są usuwane z listy (historia w gicie); poniżej zostaje tylko to, co jeszcze otwarte.
Legenda: `[ ]` czeka na kolejną iterację, `[x]` zrobione (przy porządkowaniu listy usuwamy je bez zmiany numeracji, więc w numeracji punktów i podpunktów są luki; historia w gicie), `[-]` zamierzone / rozwiązywane inaczej (nie ruszamy).
Zasada: zmiany duże lub ryzykowne najpierw rozpisujemy w planie i dopiero po akceptacji wprowadzamy.

Kod, zmienne itp. piszemy po angielsku. Komentarze w kodzie, dokumentację, commity itp. po polsku.

Uwaga: Nie umieszczać w kodzie odwołań do punktów z tego pliku, ponieważ zamknięte punkty są podczas czyszczenia usuwane.

## Lista zmian

- [x] **4. Odsetki w transakcjach handlowych** (`CommercialInterestMath`, `InterestType.CommercialTransaction` i `CommercialTransactionPublicHealthcare`; zrobione 2026-12-16, testy i README dopisane, build i testy zielone, sprawdzone przez użytkownika; plan w sekcji "4. Odsetki w transakcjach handlowych")
- [ ] **20. Publikacja na NuGet** (przed publikacją: sekcja "Użycie" w README, metadane w csproj: licencja, autorzy, adres repozytorium; `dotnet build` i `dotnet test` muszą przejść)
- [ ] **21. Automat aktualizacji zaszytych stóp** (zadanie w GitHub Actions uruchamiane codziennie: pobiera pliki NBP, porównuje z zaszytym archiwum, a przy różnicy podmienia plik (kopia bez zmian), ustawia `EmbeddedRateProvider.VerifiedUpTo` na dzień sprawdzenia, uruchamia testy i publikuje nową wersję poprawkową na NuGet; do rozważenia: daty wejścia w życie w pliku to czwartki, więc być może NBP ogłasza stopę dzień wcześniej i da się wydać paczkę przed jej wejściem w życie; opisać w README, że użytkownicy mogą używać wersji pływającej w `PackageReference` albo Dependabota)
- [ ] **22. Nazwa i podział biblioteki** (rekomendacja: dwie biblioteki, szczegóły w sekcji Plany, do akceptacji; do rozważenia przed publikacją na NuGet: zostaje PolishInterest czy zmieniamy nazwę na ogólniejszą, która obejmie odsetki i dni wolne, czy rozbijamy to na dwie osobne biblioteki, odsetki oraz kalendarz dni wolnych `PolishHolidays`)


## Plany (do akceptacji przed wdrożeniem)

### 4. Odsetki w transakcjach handlowych

**Stan (2026-12-16): zrobione (plan zaakceptowany, decyzja 4: dodatek zależy od dnia naliczania odsetek, bez daty umowy). Kod, testy i README gotowe, build i testy zielone (sprawdzone przez użytkownika).**

Podstawa: ustawa z 8.03.2013 o przeciwdziałaniu nadmiernym opóźnieniom w transakcjach handlowych (tekst jednolity powołany w obwieszczeniu M.P. 2026 poz. 642 jako Dz. U. z 2023 r. poz. 1790). Sprawdzone w tekście jednolitym z 2023 r. (Dz. U. 2023 poz. 711), w tekście z 2018 r. (Dz. U. 2019 poz. 118) i w obwieszczeniu o stawce na drugie półrocze 2026 r.

Ustalenia z przepisów:

- **Stawka (art. 4 pkt 3):** stopa referencyjna NBP + 10 p.p.; gdy dłużnikiem jest publiczny podmiot leczniczy, + 8 p.p. Do końca 2019 r. dodatek wynosił 8 p.p. dla każdego dłużnika (art. 4 pkt 3 w brzmieniu z tekstu z 2018 r.). Nie ma tu odsetek maksymalnych ani mnożnika, a art. 481 § 2 KC się nie stosuje (art. 4a).
- **Stopa na całe półrocze (art. 11b):** do odsetek za okres 1.01-30.06 stosuje się stopę referencyjną obowiązującą 1 stycznia, a do odsetek za okres 1.07-31.12 stopę obowiązującą 1 lipca. Zmiana stopy w trakcie półrocza nic nie zmienia (przykład: w 2020 r. stawka 11,5% obowiązywała do 30.06 mimo trzech obniżek stopy referencyjnej, od 1.07.2020 wyniosła 10,1%). Art. 11b jest już w tekście z 2018 r., więc dotyczy całego zakresu biblioteki od 2016 r.
- **Ogłaszanie stawki (art. 11c):** minister ogłasza stawkę w M.P. dwa razy w roku; wartości z obwieszczeń nadają się na przypadki testowe (2025: 15,75% i 15,25%; 2026: 14% i 13,75%, a dla podmiotu leczniczego w II półroczu 2026 11,75%).
- **Dni i zaokrąglanie:** ustawa nie podaje podstawy roku ani zasad zaokrąglania. Przyjmujemy to samo, co w odsetkach cywilnych: rzeczywista liczba dni, dzielnik 365 albo 366 zależnie od roku, zaokrąglenie do groszy (połówki w górę) osobno dla każdego okresu o stałej stopie, czyli tu osobno dla każdego półrocza.
- **Początek naliczania:** art. 7 ust. 1 - od dnia wymagalności, czyli od dnia następnego po terminie z umowy (jak dotąd: `DateStart` to ostatni dzień terminu); art. 5 i art. 6 ust. 1 - po upływie 30 dni od spełnienia świadczenia (i doręczenia faktury); art. 7 ust. 3 - po upływie 60 dni od doręczenia faktury, gdy termin z umowy jest zbyt długi; art. 8 - dla podmiotów publicznych 30 dni, dla leczniczych 60. Wyznaczenie dnia, od którego liczymy, zostaje po stronie wywołującego (wystarczy dodać 30 albo 60 dni do daty zdarzenia); opiszemy to w README tabelką. Przesuwanie terminu na dzień roboczy działa jak dotąd.
- **Przepis przejściowy (ustawa z 19.07.2019, art. 20):** ust. 1 mówi, że do transakcji zawartych przed 1.01.2020 stosuje się przepisy dotychczasowe, a ust. 3, że nowe brzmienie art. 4 pkt 3 (10 p.p.) stosuje się do odsetek, które stały się wymagalne po 1.01.2020. Obu przepisów nie da się pogodzić bez daty zawarcia umowy, której biblioteka nie zna (patrz decyzja 4).

Decyzje do zatwierdzenia:

1. **Interfejs.** Dwie nowe wartości `InterestType`: `CommercialTransaction` (+10 p.p., wartość 7) i `CommercialTransactionPublicHealthcare` (+8 p.p., wartość 8; dłużnik to publiczny podmiot leczniczy); wartości 4-6 zajmują rodzaje podatkowe. `InterestCalculationInput` bez nowych pól, `LocalInterestCalculator` wybiera silnik według rodzaju. Dotychczasowe wyniki odsetek ustawowych nie zmieniają się.
2. **Silnik.** Nowa publiczna klasa statyczna `CommercialInterestMath` obok `StatutoryInterestMath`. Wspólne drobiazgi (sprawdzenie posortowania stóp, szukanie stopy na dany dzień, zaokrąglanie, `FirstSupportedDate`) udostępniamy jako `internal` bez zmiany zachowania istniejącej klasy.
3. **Algorytm.** Okres od dnia następnego po terminie do dnia wpłaty włącznie dzielimy na części na granicach półroczy (30.06/1.07 i 31.12/1.01). Dla każdej części: stopa roczna = (stopa referencyjna z dnia 1 stycznia albo 1 lipca tego półrocza + dodatek) / 100, także gdy okres zaczyna się w środku półrocza; odsetki = kwota × stopa × dni / dni_w_roku, zaokrąglone do groszy; wynik to suma części. Stopa wchodząca w życie dokładnie 1 stycznia albo 1 lipca liczy się jako obowiązująca tego dnia. Brak stopy na ten dzień daje `BusinessException` jak w istniejącej arytmetyce. Okres zaczynający się przed 2016-01-01 nadal jest odrzucany.
4. **Granica 8 i 10 p.p.** Rekomendacja: dodatek zależy od dnia, za który naliczamy odsetki (do 31.12.2019 - 8 p.p., od 1.01.2020 - 10 p.p., a dla leczniczego zawsze 8 p.p.), nie od daty umowy; zgodne z art. 20 ust. 3 i z jedną stawką ogłaszaną na półrocze. Dla transakcji zawartych przed 2020 r. z odsetkami po 2020 r. może to dać wynik inny niż przy czytaniu art. 20 ust. 1, co opiszemy w README. Alternatywa: opcjonalne pole z datą zawarcia umowy; odradzam, bo komplikuje API dla przypadku sprzed siedmiu lat.
5. **Poza zakresem (README):** odsetki umowne wyższe od ustawowych (art. 7 ust. 1), wyznaczanie dnia początku naliczania (30/60 dni, doręczenie faktury), płatności częściowe (art. 11: wywołujący liczy każdą część osobno), wyłączenia z art. 3 (upadłość, restrukturyzacja), umowy bankowe. Do rozważenia jako osobny punkt: rekompensata za koszty odzyskiwania należności 40/70/100 euro (art. 10; wymaga średniego kursu euro NBP z ostatniego dnia roboczego miesiąca poprzedzającego wymagalność, czyli nowego źródła danych).

Testy (xunit, net11.0), kwoty rozpisane ręcznie, a stopy sprawdzone w archiwum NBP przed wpisaniem do testów:

- II półrocze 2026: 8 000 zł, termin 10.07.2026, wpłata 9.08.2026, 30 dni po 13,75% / 365 = 90,41 zł; to samo dla podmiotu leczniczego i 10 000 zł (11,75%) = 96,58 zł.
- I półrocze 2026: 20 000 zł, termin 16.02.2026, wpłata 2.04.2026, 45 dni po 14% / 365 = 345,21 zł.
- Przejście przez półrocze: 10 000 zł, termin 25.06.2026, wpłata 10.07.2026: 5 dni po 14% (19,18 zł) + 10 dni po 13,75% (37,67 zł) = 56,85 zł.
- Przejście przez rok: 10 000 zł, termin 22.12.2025, wpłata 8.01.2026: 9 dni po 15,25% (37,60 zł) + 8 dni po 14% (30,68 zł) = 68,28 zł.
- Zmiana stopy w trakcie półrocza nie wpływa: 10 000 zł, termin 2.03.2020, wpłata 15.04.2020, 44 dni po 11,5% / 366 = 138,25 zł mimo obniżek stopy 18.03 i 9.04.2020.
- Rok przestępny (dzielnik 366) w I półroczu 2024.
- Do końca 2019 (8 p.p.): 10 000 zł, termin 10.05.2019, wpłata 10.06.2019, 31 dni po 9,5% / 365 = 80,68 zł; przejście 2019/2020 (decyzja 4): termin 20.12.2019, wpłata 10.01.2020: 11 dni po 9,5% (28,63 zł) + 10 dni po 11,5% / 366 (31,42 zł) = 60,05 zł.
- Przesunięcie terminu przypadającego w sobotę lub święto (flaga `ShiftDeadlineForHolidays`) oraz jej wyłączenie.
- Błędy: brak stopy na 1 stycznia lub 1 lipca, okres przed 2016, nieznany rodzaj, kwota niedodatnia (wynik 0), wpłata w terminie (wynik 0), niesortowane stopy.
- Kalkulator: wybór silnika według rodzaju, stopy online (ten sam kod, inne źródło), odsetki ustawowe za opóźnienie bez zmian (istniejące testy muszą przejść bez poprawek).

Kolejność wdrożenia po akceptacji: (1) wspólne drobiazgi jako `internal` i `CommercialInterestMath` z testami arytmetyki; (2) nowe wartości `InterestType` i podłączenie w `LocalInterestCalculator` z testami; (3) README (sekcja o transakcjach handlowych, tabela początku naliczania, zastrzeżenie z decyzji 4, lista poza zakresem) i oznaczenie punktu jako zrobiony.

Wpływ na inne punkty: brak. Punkt 3b (odsetki podatkowe) korzysta z innych danych (stopa lombardowa), punkty 21 i 22 nie zależą od typu odsetek.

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
