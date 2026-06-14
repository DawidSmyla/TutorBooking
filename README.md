# TutorBooking MVC

Aplikacja webowa ASP.NET Core MVC do rezerwacji korepetycji online. Projekt obsługuje dwa typy użytkowników: administratora oraz użytkownika końcowego. Administrator zarządza ofertą, terminami i rezerwacjami, a użytkownik przegląda usługi, rezerwuje terminy oraz zarządza własnymi rezerwacjami.

Projekt semestralny został przygotowany jako aplikacja prezentująca praktyczne wykorzystanie architektury MVC, relacyjnej bazy danych, autoryzacji opartej na rolach, migracji Entity Framework Core, walidacji formularzy, dynamicznych elementów interfejsu oraz responsywnego layoutu.

---

## Spis treści

1. [Wykorzystane technologie](#wykorzystane-technologie)
2. [Funkcjonalności administratora](#funkcjonalności-administratora)
3. [Funkcjonalności użytkownika](#funkcjonalności-użytkownika)
4. [Routing i separacja dostępu](#routing-i-separacja-dostępu)
5. [Dane startowe](#dane-startowe)
6. [Instrukcja uruchomienia lokalnie](#instrukcja-uruchomienia-lokalnie)
7. [Konta testowe](#konta-testowe)
8. [Planowany rozwój](#planowany-rozwój)

---

## Wykorzystane technologie

### Backend

- **.NET 10**
  - projekt targetuje `net10.0`.

- **ASP.NET Core MVC**
  - kontrolery,
  - routing,
  - widoki Razor,
  - walidacja formularzy,
  - obsługa błędów,
  - podział odpowiedzialności zgodny ze wzorcem MVC.

- **ASP.NET Core Identity**
  - rejestracja,
  - logowanie,
  - role `Admin` i `User`,
  - autoryzacja dostępu do paneli,
  - obsługa użytkowników i ról w relacyjnej bazie danych.

- **Entity Framework Core**
  - relacyjny model danych,
  - relacje między tabelami,
  - migracje,
  - seed danych startowych,
  - konfiguracja encji i powiązań w `ApplicationDbContext`.

- **MySQL**
  - lokalna baza danych aplikacji,
  - connection string w `appsettings.json`,
  - provider `MySql.EntityFrameworkCore`.

### Główne pakiety NuGet

W projekcie wykorzystywane są między innymi:

- `Microsoft.AspNetCore.Identity.EntityFrameworkCore`
- `Microsoft.EntityFrameworkCore.Design`
- `Microsoft.EntityFrameworkCore.Tools`
- `MySql.EntityFrameworkCore`

### Frontend

- **Razor Views**
  - layout publiczny,
  - layout aplikacji po zalogowaniu,
  - formularze,
  - tabele,
  - modale,
  - częściowe widoki i komponenty interfejsu.

- **HTML5**

- **CSS**
  - własny ciemny motyw,
  - responsywność,
  - animacje hover,
  - stylowane formularze,
  - stylowane checkboxy,
  - stylowane przyciski,
  - układ kart i tabel.

- **JavaScript**
  - dynamiczne elementy interfejsu,
  - modale potwierdzeń,
  - filtrowanie,
  - `fetch` / AJAX,
  - dynamiczne pobieranie terminów,
  - upload obrazków z podglądem,
  - walidacja wizualna formularzy,
  - menu kontekstowe na urządzeniach mobilnych.

### Funkcje dodatkowe

- **SignalR**
  - wysyłanie informacji o zmianach rezerwacji do otwartych sesji aplikacji,
  - możliwość odświeżenia danych po zmianie statusu lub utworzeniu rezerwacji.

- **CSV export**
  - eksport rezerwacji do pliku CSV,
  - eksport uwzględniający aktywne filtry.

- **Upload plików**
  - obrazki symboli przedmiotów,
  - zdjęcia korepetytorów,
  - walidacja typu i rozmiaru pliku,
  - podgląd w oknie modalnym.

---

## Funkcjonalności administratora

### Panel administratora

- dashboard ze statystykami:
  - wszystkie rezerwacje,
  - oczekujące rezerwacje,
  - zatwierdzone rezerwacje,
  - wolne terminy,
  - aktywne usługi,
  - przychód miesiąca,
- kafelki z efektem hover,
- przekierowania z kafelków do odpowiednich widoków,
- lista ostatnich rezerwacji,
- szybkie przejście do najważniejszych modułów administracyjnych.

### Zarządzanie przedmiotami

- lista przedmiotów,
- dodawanie przedmiotu,
- edycja przedmiotu,
- trwałe usuwanie przedmiotu, jeśli nie ma powiązań,
- ukrywanie przedmiotu,
- zmiana kolejności wyświetlania strzałkami góra/dół,
- symbol przedmiotu:
  - emoji/tekst,
  - obrazek PNG/JPG/SVG/ICO,
- upload obrazka przedmiotu z podglądem,
- limit rozmiaru pliku symbolu,
- komunikaty walidacyjne dla niepoprawnego uploadu,
- walidacja opisów krótkich i długich,
- walidacja pól wymaganych.

### Zarządzanie korepetytorami

- lista korepetytorów,
- dodawanie korepetytora,
- edycja korepetytora,
- trwałe usuwanie korepetytora, jeśli nie ma powiązań,
- ukrywanie korepetytora,
- zmiana kolejności wyświetlania,
- przypisywanie przedmiotów,
- opis krótki i opis długi,
- walidacja limitów znaków w opisach,
- walidacja formatu adresu e-mail,
- walidacja stawki godzinowej,
- upload zdjęcia korepetytora:
  - PNG,
  - JPG/JPEG,
  - SVG,
  - WEBP,
  - limit 20 MB,
  - podgląd w modalu,
  - przycinanie dla plików rastrowych,
- zaawansowane ręczne wpisanie adresu zdjęcia.

### Zarządzanie usługami

- dodawanie usługi,
- edycja usługi,
- usuwanie usługi,
- aktywowanie i dezaktywowanie usługi,
- blokada aktywacji usługi, jeśli powiązany przedmiot lub korepetytor jest ukryty,
- filtry:
  - przedmiot,
  - korepetytor,
  - aktywność,
- walidacja formularzy:
  - nazwa,
  - opis,
  - cena,
  - czas trwania,
  - powiązanie z korepetytorem i przedmiotem.

### Zarządzanie terminami

- lista terminów,
- dodawanie terminu,
- edycja terminu,
- usuwanie terminu,
- filtrowanie:
  - przedmiot,
  - korepetytor,
  - data od,
  - data do,
- widok kalendarza:
  - tydzień roboczy,
  - tydzień,
  - weekend,
  - dzień,
- oznaczenia terminów:
  - wolny,
  - zarezerwowany,
  - nieaktywny,
- obsługa równoległych zajęć w widoku dziennym i weekendowym,
- modal akcji po kliknięciu terminu w kalendarzu.

### Zarządzanie rezerwacjami

- lista wszystkich rezerwacji,
- wyszukiwarka:
  - ID,
  - użytkownik,
  - usługa,
- filtry:
  - status,
  - data od,
  - data do,
- zatwierdzanie rezerwacji,
- odrzucanie rezerwacji z obowiązkowym uzasadnieniem,
- anulowanie rezerwacji,
- edycja rezerwacji:
  - przełożenie terminu,
  - zmiana statusu,
  - edycja notatki,
- podgląd notatki:
  - dymek po najechaniu,
  - pełna treść w modalu,
- eksport CSV uwzględniający aktywne filtry.

---

## Funkcjonalności użytkownika

### Landing page

- dostęp bez logowania,
- opis platformy,
- sekcja przedmiotów,
- sekcja korepetytorów,
- animacje hover,
- dane pobierane z bazy danych,
- logo i nazwa aplikacji prowadzące do `/Home`.

### Rejestracja i logowanie

- rejestracja konta użytkownika,
- logowanie przez ASP.NET Core Identity,
- walidacja formularza rejestracji:
  - format adresu e-mail,
  - wymagania hasła,
  - zgodność hasła i powtórzenia hasła,
- rozdzielenie dostępu według ról,
- przekierowanie użytkownika do odpowiedniego panelu po zalogowaniu.

### Panel użytkownika

- podsumowanie rezerwacji:
  - aktywne,
  - oczekujące,
  - zatwierdzone,
- lista najbliższych rezerwacji,
- szybkie przejście do wszystkich rezerwacji,
- widok dostosowany do roli `User`.

### Usługi i korepetytorzy

- widok siatki,
- widok listy,
- wyszukiwarka po nazwie, korepetytorze i przedmiocie,
- filtry:
  - przedmiot,
  - korepetytor,
- szczegóły usługi w modalu,
- opis korepetytora,
- opis zajęć,
- wybór daty,
- lista najbliższych wolnych terminów,
- dynamiczne ładowanie kolejnych terminów,
- rezerwacja wybranego terminu,
- możliwość dodania notatki do rezerwacji.

### Kalendarz użytkownika

- widok kalendarza dostępnych terminów,
- filtry:
  - przedmiot,
  - korepetytor,
- widoki:
  - dzień,
  - tydzień roboczy,
  - tydzień,
  - weekend,
- oznaczenia:
  - wolny termin,
  - mój termin,
  - niedostępny termin,
- modal po kliknięciu terminu,
- możliwość rezerwacji wolnego terminu z poziomu kalendarza.

### Moje rezerwacje

- lista rezerwacji użytkownika,
- statusy rezerwacji:
  - oczekująca,
  - zatwierdzona,
  - odrzucona,
  - anulowana,
- przełożenie rezerwacji,
- anulowanie rezerwacji z potwierdzeniem,
- podgląd notatek,
- eksport CSV,
- menu akcji dopasowane do widoków mobilnych.

### Responsywność

- osobny układ headera dla telefonu,
- boczne menu domyślnie ukryte na telefonie,
- zamykanie menu po kliknięciu poza nim,
- menu akcji pod trzema kropkami w tabelach na małych ekranach,
- dopasowanie kalendarzy, tabel i formularzy do mniejszych ekranów.

---

## Routing i separacja dostępu

Aplikacja rozdziela endpointy publiczne, użytkownika oraz administratora.

- `/` oraz `/Home` prowadzą do publicznej strony głównej.
- `/Account/Login` i `/Account/Register` obsługują logowanie oraz rejestrację.
- `/Dashboard` przekierowuje zalogowanego użytkownika do panelu zgodnego z jego rolą.
- `/UserDashboard` oraz `/UserCalendar` są dostępne dla zalogowanego użytkownika z rolą `User`.
- `/Admin` oraz endpointy zaczynające się od `/Admin/...` są przeznaczone dla administratora.
- Niepoprawne adresy, takie jak `/Admin/Home`, nie są obsługiwane jako poprawne endpointy i zwracają widok błędu 404.
- Próba wejścia do chronionej części aplikacji bez odpowiednich uprawnień prowadzi do strony logowania albo widoku braku dostępu.

Takie rozdzielenie tras ułatwia utrzymanie aplikacji oraz pokazuje separację funkcjonalności publicznych, użytkownika i administratora.

---

## Dane startowe

Podczas uruchomienia aplikacji wykonywana jest metoda inicjalizująca dane startowe. Tworzy ona role `Admin` i `User`, konta testowe oraz przykładowe dane domenowe, takie jak przedmioty, korepetytorzy, usługi, terminy i rezerwacje.

Mechanizm ten został przygotowany na potrzeby środowiska developerskiego i demonstracyjnego. Ułatwia szybkie uruchomienie aplikacji po pobraniu projektu oraz pozwala sprawdzić działanie najważniejszych funkcjonalności bez ręcznego wprowadzania danych.

W środowisku produkcyjnym automatyczne tworzenie kont testowych i przykładowych rezerwacji zostałoby zastąpione kontrolowanym procesem administracyjnym lub skryptem wdrożeniowym. Migracje bazy danych byłyby wykonywane w ramach procesu wdrożenia, a dane produkcyjne byłyby dodawane przez administratora systemu albo przez osobny, kontrolowany import.

---

## Instrukcja uruchomienia lokalnie

### 1. Wymagania

- Windows 11.
- Visual Studio Community 2026 albo nowsze środowisko obsługujące .NET 10.
- Zainstalowany workload:
  - ASP.NET and web development.
- MySQL Server.
- MySQL Workbench albo inne narzędzie do zarządzania bazą.
- Konto MySQL, np.:
  - użytkownik: `root`,
  - hasło: `Admin123!`.

### 2. Pobranie projektu

1. Pobierz repozytorium z GitHub.
2. Rozpakuj albo sklonuj projekt.
3. Otwórz plik rozwiązania:

```text
TutorBooking.SemesterProject.sln
```

### 3. Konfiguracja połączenia z bazą

Otwórz plik:

```text
src/TutorBooking.Mvc/appsettings.json
```

albo, jeśli projekt nie ma katalogu `src`, otwórz:

```text
TutorBooking.Mvc/appsettings.json
```

Sprawdź connection string:

```json
"DefaultConnection": "Server=localhost;Port=3306;Database=tutor_booking_mvc;User=root;Password=YOUR_PASSWORD;TreatTinyAsBoolean=true;"
```

Zmień wartość `YOUR_PASSWORD` na twoje faktyczne hasło MySQL.


### 4. Utworzenie bazy danych

W MySQL Workbench wykonaj:

```sql
CREATE DATABASE IF NOT EXISTS tutor_booking_mvc
CHARACTER SET utf8mb4
COLLATE utf8mb4_polish_ci;
```

### 5. Przywrócenie pakietów NuGet

W Visual Studio:

1. Kliknij prawym przyciskiem na rozwiązanie.
2. Wybierz **Restore NuGet Packages**.
3. Poczekaj na zakończenie pobierania pakietów.

### 6. Migracje EF Core

Projekt zawiera gotowe migracje Entity Framework Core w folderze:

```text
src/TutorBooking.Mvc/Migrations
```

albo, jeśli projekt nie ma katalogu `src`:

```text
TutorBooking.Mvc/Migrations
```

Dlatego po pobraniu projektu nie należy wykonywać `Add-Migration`, ponieważ utworzyłoby to dodatkową, niepotrzebną migrację.

Jeżeli baza danych została już utworzona, można zastosować istniejące migracje poleceniem:

```powershell
Update-Database
```

W Visual Studio należy wcześniej ustawić **Default project** w Package Manager Console na:

```text
TutorBooking.Mvc
```

Aplikacja dodatkowo uruchamia migracje automatycznie przy starcie przez metodę `DbInitializer`, dlatego przy poprawnie skonfigurowanej bazie wystarczy również uruchomić projekt. Mechanizm automatycznej inicjalizacji został przygotowany na potrzeby środowiska developerskiego i demonstracyjnego.

Jeśli baza była wcześniej tworzona w starszej wersji projektu, najczyściej jest ją usunąć i utworzyć ponownie:

```sql
DROP DATABASE tutor_booking_mvc;

CREATE DATABASE tutor_booking_mvc
CHARACTER SET utf8mb4
COLLATE utf8mb4_polish_ci;
```

Następnie uruchom aplikację albo wykonaj:

```powershell
Update-Database
```

### 7. Uruchomienie aplikacji

1. W Visual Studio ustaw `TutorBooking.Mvc` jako projekt startowy.
2. Wybierz profil HTTPS.
3. Kliknij **Start** albo naciśnij `F5`.

Po uruchomieniu aplikacja powinna być dostępna pod adresem lokalnym wygenerowanym przez Visual Studio, np.:

```text
https://localhost:xxxx
```

---

## Konta testowe

Po pierwszym uruchomieniu seed tworzy przykładowe konta:

```text
Administrator:
administrator@tutors.local / Administrator123!

Użytkownik:
user@tutors.local / User123!
```

W projekcie może istnieć również dodatkowe konto administracyjne wykorzystywane pomocniczo podczas testów lokalnych:

```text
Administrator pomocniczy:
admin@tutors.local / Admin123!
```

---

## Planowany rozwój

### Konta korepetytorów

- osobny typ użytkownika `Tutor`,
- panel korepetytora,
- samodzielne dodawanie dostępności,
- podgląd własnych rezerwacji,
- zarządzanie opisem i zdjęciem.

### Integracja z płatnościami

- płatność online przy rezerwacji,
- integracja z operatorem płatności,
- status płatności,
- automatyczne anulowanie nieopłaconych rezerwacji,
- faktury lub potwierdzenia płatności.

### Integracja z kalendarzami zewnętrznymi

- eksport rezerwacji do Google Calendar,
- pliki `.ics`,
- synchronizacja terminów korepetytora,
- przypomnienia o zajęciach.

### Powiadomienia

- e-mail po utworzeniu rezerwacji,
- e-mail po zatwierdzeniu lub odrzuceniu,
- przypomnienie przed zajęciami,
- integracja SMTP albo SendGrid.

### Rozbudowa API

- pełne REST API dla modułów:
  - usługi,
  - terminy,
  - rezerwacje,
  - korepetytorzy,
  - przedmioty,
- dokumentacja Swagger/OpenAPI,
- możliwość budowy osobnego frontendu SPA.

### Lepsza obsługa plików

- zapis uploadów poza katalogiem aplikacji,
- Azure Blob Storage albo Amazon S3,
- automatyczna kompresja obrazów,
- generowanie miniaturek.

### Raporty i analityka

- raport obłożenia korepetytorów,
- raport przychodów,
- najpopularniejsze przedmioty,
- eksport raportów do CSV/PDF.
