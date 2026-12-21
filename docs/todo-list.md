# Propozycje zmian w projekcie PolishInterest - lista i status

Zrobione punkty są usuwane z listy (historia w gicie); poniżej zostaje tylko to, co jeszcze otwarte.
Legenda: `[ ]` czeka na kolejną iterację, `[x]` zrobione (przy porządkowaniu listy usuwamy je bez zmiany numeracji, więc w numeracji punktów i podpunktów są luki; historia w gicie), `[-]` zamierzone / rozwiązywane inaczej (nie ruszamy).
Zasada: zmiany duże lub ryzykowne najpierw rozpisujemy w planie i dopiero po akceptacji wprowadzamy.

Kod, zmienne itp. piszemy po angielsku. Komentarze w kodzie, dokumentację, commity itp. po polsku.

Uwaga: Nie umieszczać w kodzie odwołań do punktów z tego pliku, ponieważ zamknięte punkty są podczas czyszczenia usuwane.

## Lista zmian

- [ ] **1. Automat aktualizacji zaszytych stóp** (zadanie w GitHub Actions uruchamiane codziennie: pobiera pliki NBP, porównuje z zaszytym archiwum, a przy różnicy podmienia plik (kopia bez zmian), ustawia `EmbeddedRateProvider.VerifiedUpTo` na dzień sprawdzenia, uruchamia testy i publikuje nową wersję poprawkową na NuGet; do rozważenia: daty wejścia w życie w pliku to czwartki, więc być może NBP ogłasza stopę dzień wcześniej i da się wydać paczkę przed jej wejściem w życie; opisać w README, że użytkownicy mogą używać wersji pływającej w `PackageReference` albo Dependabota) Zrobione, przetestować (plan w sekcji Plany)
- [ ] **3. Automatyczny publish na NuGet po pushu do main** Zrobione, przetestować
- [ ] **4. Poprawić pokrycie testami, bo jest kilka luk**
- [x] **5. W kalendarzu świąt brakuje 12.11.2018** (jednorazowy dzień ustawowo wolny od pracy, ustawa z 7.11.2018, Dz.U. 2018 poz. 2117). `PolishHolidays` go nie zna, więc np. termin 11.11.2018 (niedziela) przesuwa się na 12.11 zamiast na 13.11 i naliczamy o jeden dzień odsetek za dużo. Dodać dzień i test.
- [ ] **6. Stopa z przyszłą datą w archiwum NBP wywala automat aktualizacji stóp**: skrypt ustawia `VerifiedUpTo` na dziś, a test `VerifiedUpTo_IsNotBeforeLastRate` wymaga, żeby ta data nie była wcześniejsza niż ostatnia zaszyta stopa, więc testy nie przejdą i nic się nie opublikuje. Poprawić test (stopa ogłoszona z datą w przyszłości nie powinna przeszkadzać).
- [ ] **7. Zły wynik w przykładzie w README**: dla 1000 zł, termin 10.01.2024, wpłata 9.02.2024 jest „np. 4,60”, a powinno być 9,22 (11,25%, 30 dni z 366).
- [x] **8. Awaria NBP przy wielu równoległych liczeniach** (`NbpRateProvider`): błąd pobrania nie jest współdzielony, więc każde czekające wywołanie po kolei pobiera od nowa (timeout 30 s na plik). Czekający powinni dostać wynik albo błąd jednego, wspólnego pobrania; następne liczenie po błędzie nadal próbuje ponownie.
- [ ] **9. Zaszyte stopy da się zmodyfikować z zewnątrz**: `EmbeddedRateProvider` zwraca współdzieloną `List<>`, którą można zrzutować i zmienić dane dla całego procesu. Zwracać listę tylko do odczytu (`AsReadOnly()` w `RateHistory`).
- [ ] **10. README nie opisuje wszystkich wyjątków przy stopach z sieci**: brakuje `HttpRequestException`, `TaskCanceledException` (timeout), `FormatException` i `XmlException`.
- [ ] **11. Niewypełnione `DateEnd` daje po cichu `0`** zamiast błędu.
- [ ] **12. Nieznany `InterestType` przy wpłacie w terminie daje `0`** zamiast błędu.
- [x] **13. `CalculateInterestAsync` nie przyjmuje `CancellationToken`** (dodanie go później zmieni publiczny interfejs).

## Plany (do akceptacji przed wdrożeniem)

### Automatyczny publish na NuGet po pushu do main

Wzorujemy się na `publish.yml` z ADM i Synchronizatora (test, wyliczenie wersji, publikacja, dopiero po udanej publikacji commit z wersją i tag), z tymi różnicami, że publikujemy paczkę NuGet, a nie ClickOnce, i logujemy się do nuget.org przez Trusted Publishing (OIDC), bez klucza API w sekretach.

**Plik:** `.github/workflows/publish.yml`, wyzwalacz: push do `main` (nie do `develop`), `paths-ignore: docs/**`, `concurrency` jak w ADM (`cancel-in-progress: false`). Runner: `ubuntu-latest` (repo publiczne, nic nie wymaga Windowsa ani lokalnego runnera).

**Joby:**
1. `test`: checkout, `actions/setup-dotnet` z .NET 11 (testy są na `net11.0`), `dotnet restore`, `dotnet build -c Release --no-restore`, `dotnet test -c Release --no-build`.
2. `version` (po `test`): wylicza następną wersję bez commita i tagu. Najwyższy tag `v.*` (istniejący `v.1.0.0.0` czytamy jako 1.0.0, końcowe zero ignorujemy) i wersja z `PolishInterest.csproj`; jeśli wersja z csproj jest wyższa niż ostatni tag, publikujemy dokładnie ją (tak podbijamy ręcznie minor albo major), w przeciwnym razie numer poprawkowy +1. Pierwszy automatyczny przebieg da więc 1.0.1.
3. `publish-nuget` (po `version`), uprawnienia `contents: read` i `id-token: write`: checkout commita, który przeszedł testy; `dotnet pack PolishInterest/PolishInterest.csproj -c Release -p:Version=<wersja> -p:ContinuousIntegrationBuild=true -o artifacts`; `NuGet/login@v1` z nazwą użytkownika nuget.org; `dotnet nuget push artifacts/*.nupkg --skip-duplicate` z tymczasowym kluczem (razem z symbolami `.snupkg`). Klucz jest jednorazowy i ważny około godziny, więc login jest tuż przed pushem.
4. `tag-version` (po `publish-nuget`), uprawnienia `contents: write`: przerywa z błędem, jeśli `origin/main` poszedł do przodu od czasu testów (wtedy wersja jest już na NuGet, a commit i tag trzeba dodać ręcznie, jak w ADM); wpisuje wersję do `<Version>` w csproj, commit `Podbicie wersji do v.X.Y.Z` jako `github-actions`, push do `main`, tag `v.X.Y.Z` na nowym commicie i push tagu.

**Zachowanie:** commit z podbiciem wersji jest pushowany tokenem `GITHUB_TOKEN`, więc nie uruchamia workflow ponownie (brak pętli). Każdy push do `main` poza `docs/**` wydaje nową wersję poprawkową, tak jak w ADM. Jeśli `main` ma ochronę gałęzi, trzeba pozwolić `github-actions` na push, inaczej job `tag-version` się nie powiedzie.

**Konfiguracja ręczna na nuget.org (robi użytkownik):** Trusted Publishing, nowa polityka: właściciel pakietu (konto użytkownika), właściciel repozytorium `miki14`, repozytorium `PolishInterest`, plik workflow `publish.yml`, środowisko puste. Nazwa użytkownika (nie e-mail) trafia do `NuGet/login`. Polityka staje się trwale aktywna po pierwszym udanym logowaniu; jeśli pierwszy przebieg nastąpi później niż po 7 dniach, trzeba ją ponownie aktywować na stronie Trusted Publishing. Żadnych sekretów w GitHubie nie trzeba dodawać.

**Poza zakresem:** automat aktualizacji stóp (osobny punkt listy) skorzysta z tego workflow później.

### Automat aktualizacji zaszytych stóp

**Gdzie działa:** na GitHubie (GitHub Actions, `ubuntu-latest`), nie na lokalnym workerze. Repo jest publiczne (minuty za darmo), nic tu nie wymaga Windowsa, komputer nie musi być włączony, a Trusted Publishing na nuget.org działa już dla `publish.yml`. Lokalny runner w publicznym repo to dodatkowo ryzyko (kod z pull requestów mógłby się wykonać na komputerze użytkownika).

**Pliki:** `.github/workflows/update-rates.yml` (harmonogram) i `.github/scripts/update-rates.ps1` (cała logika, da się uruchomić lokalnie z `-DryRun`). Zmiana w `publish.yml`: dodanie wyzwalacza `workflow_dispatch`.

**Przebieg `update-rates.yml`** (wyzwalacz: `schedule` raz dziennie o nieparzystej minucie, żeby ominąć szczyt na pełnych godzinach, oraz `workflow_dispatch` do ręcznego uruchomienia; uprawnienia `contents: write` i `actions: write`; `concurrency` z `cancel-in-progress: false`):
1. Checkout `main`, setup .NET 11.
2. Skrypt pobiera `stopy_procentowe_archiwum.xml` i `stopy_procentowe.xml` z `static.nbp.pl` (z nagłówkiem User-Agent, z kontrolą kodu odpowiedzi).
3. Walidacja pobranego archiwum: poprawny XML, element główny `stopy_procentowe_archiwum`, pierwszy wpis z 1998-02-26, liczba wpisów nie mniejsza niż w zaszytym pliku, ostatnia data nie wcześniejsza niż w zaszytym pliku. Każda niezgodność przerywa przebieg błędem (GitHub wyśle powiadomienie), nic nie jest zmieniane.
4. Porównanie z zaszytym plikiem po treści (data wejścia w życie + wszystkie pozycje z identyfikatorami i wartościami), a nie po bajtach, żeby zmiany samego formatowania albo końców linii nie wywoływały wydania. Brak różnicy i brak potrzeby podbicia `VerifiedUpTo` (patrz niżej): koniec bez commita.
5. Zgodność z plikiem bieżącym, tak samo jak w `NbpReferenceRateSource.Merge`: ta sama data musi mieć te same stopy. Jeśli plik bieżący ma stopę obowiązującą już dziś, a której nie ma w archiwum (NBP uzupełnia archiwum z opóźnieniem), przebieg kończy się bez zmian i ostrzeżeniem, bo `VerifiedUpTo` nie mogłoby uczciwie wskazywać dzisiejszego dnia; następny przebieg spróbuje ponownie. Stopa ogłoszona z datą w przyszłości nie przeszkadza.
6. Podmiana pliku `PolishInterest/Data/stopy_procentowe_archiwum.xml` kopią bez zmian i ustawienie `EmbeddedRateProvider.VerifiedUpTo` na dzisiejszą datę (strefa Europe/Warsaw); skrypt sprawdza, że podmiana w kodzie faktycznie się powiodła.
7. `dotnet build` i `dotnet test` w Release. Jeśli testy (w tym wiarygodność stóp w `RateHistory`) nie przejdą, nic nie jest pushowane, a przebieg kończy się błędem.
8. Commit `Aktualizacja zaszytych stóp NBP (obowiązują od <data>)` jako `github-actions`, push do `main`.
9. `gh workflow run publish.yml --ref main`: commit wypchnięty tokenem `GITHUB_TOKEN` nie uruchamia innych workflow, ale `workflow_dispatch` tak. Publikacja idzie więc tym samym `publish.yml` (test, wersja poprawkowa, NuGet, commit wersji i tag), więc polityka Trusted Publishing na nuget.org zostaje bez zmian (nadal plik `publish.yml`).

**Kiedy wychodzi nowa wersja:** gdy zmieniło się archiwum NBP (nowa stopa albo korekta). Do rozstrzygnięcia: sama zmiana `VerifiedUpTo` bez nowej stopy nie powoduje wydania, więc między zmianami stóp ta data jest coraz starsza, mimo że codziennie sprawdzamy. Propozycja: dodatkowo raz na miesiąc (pierwszy przebieg po 1. dniu miesiąca) wydawać wersję poprawkową tylko z podbitym `VerifiedUpTo`; to jednocześnie podtrzymuje harmonogram (GitHub wyłącza zaplanowane workflow w repo bez aktywności przez 60 dni).

**Wcześniejsze wydanie przed wejściem stopy w życie** (czwartki): archiwum zaszyte w bibliotece jest kopią bez zmian, więc zawiera tylko to, co NBP wpisał do archiwum. Jeśli archiwum NBP dostaje nową stopę dopiero w dniu jej wejścia w życie, wydanie przed czwartkiem nie jest możliwe bez modyfikowania kopii (zostawiamy; kto potrzebuje stopy od pierwszego dnia, używa `UseOnlineRates`). Po pierwszych zmianach stóp sprawdzimy, kiedy NBP uzupełnia archiwum, i wtedy zdecydujemy, czy to ma sens.

**README:** nowa sekcja o aktualizacji stóp: paczka jest wydawana automatycznie po zmianie stóp NBP, użytkownicy mogą używać wersji pływającej w `PackageReference` (np. `1.0.*`) albo Dependabota (NuGet), a `VerifiedUpTo` mówi, do kiedy stopy sprawdzono.

**Konfiguracja ręczna (robi użytkownik):**
1. GitHub, repo `PolishInterest`: Settings, Actions, General, Workflow permissions: ustawić Read and write permissions (potrzebne do pushu commita i uruchomienia `publish.yml`).
2. Jeśli `main` ma ochronę gałęzi: pozwolić `github-actions` na push (tak samo jak dla `tag-version`).
3. Sekretów ani nowej polityki na nuget.org nie trzeba dodawać.
4. Po wdrożeniu: Actions, Update rates, Run workflow (ręczny przebieg); oczekiwany wynik przy braku zmian w NBP: koniec bez commita. Test lokalny skryptu: `pwsh .github/scripts/update-rates.ps1 -DryRun`.

**Uwaga:** gałąź `develop` (jeśli jest używana) nie dostanie commita ze stopami; po wydaniu trzeba ją zsynchronizować z `main`, tak jak dziś po commitach z podbiciem wersji.