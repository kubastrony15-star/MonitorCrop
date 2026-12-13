# <img src="docs/logo.png" width="40" height="40" alt=""> MonitorCrop

**v0.1.0-beta** · Windows 11 x64 · Polski / [English](README.md) · [FAQ](FAQ.pl.md) · [GPL-3.0-only](LICENSE)

Przenieś pulpit Windows na sprawną część monitora. Ustaw cztery marginesy w pikselach albo zapisz własną rozdzielczość i położenie obrazu jako przycisk. Program prosi Windows o mniejszy pulpit z mapowaniem **1:1** w obrębie bieżącego sygnału. Kursor i pasek zadań korzystają z nowych granic pulpitu. Kreskowanie widać wyłącznie w podglądzie aplikacji.

![MonitorCrop z przykładowym skrótem użytkownika, czterema marginesami i podglądem](docs/monitorcrop-pl.png)

Na ilustracji widać skrót utworzony przez użytkownika na skonfigurowanym wcześniej ekranie. Po pierwszym uruchomieniu wszystkie miejsca na skróty są puste. Edytor odczytuje bieżącą konfigurację monitora.

## Zanim zaczniesz

- Zapisz pracę. Zmiana trybu może chwilowo wygasić obraz lub przesunąć okna. Szczególnie przy jednym ekranie przygotuj drugi sposób dostępu do Windows.
- Potrzebujesz lokalnej sesji Windows 11 x64 i .NET Framework 4.8 lub nowszego. Ekran musi mieć osobne źródło obrazu. Przy kilku monitorach wybierz **Rozszerz**. Sterownik musi udostępniać wirtualny obraz pulpitu, potrzebną rozdzielczość źródłową i zaakceptować układ.
- **W grach wybierz pełny ekran bez ramek.** W naszym teście wyłączny tryb pełnoekranowy DXGI usuwał przesunięcie i rozciągał obraz. Szczegóły są w tabeli na końcu.

## Instalacja i kompilacja

Repozytorium zawiera kod źródłowy. Jeśli masz paczkę przenośną, sprawdź jej sumę SHA-256, rozpakuj `MonitorCrop-v0.1.0-beta-win-x64.zip` i uruchom `MonitorCrop.exe` jako zwykły użytkownik. EXE działa samodzielnie. W paczce znajdziesz też licencję, instrukcje i odpowiadające mu źródła. Wersja beta nie ma podpisu cyfrowego.

Aby zbudować program, otwórz 64-bitowy PowerShell w katalogu głównym sklonowanego repozytorium lub rozpakowanych źródeł. Kompilacja korzysta z kompilatora C# dla .NET Framework x64, WinForms oraz System.Drawing dostępnych w Windows. Skrypty nie pobierają pakietów.

```powershell
.\build.ps1
.\test.ps1
.\bin\x64\MonitorCrop.exe
```

Podstawowe testy korzystają z symulowanych monitorów i osobnego katalogu prób. Polecenie `.\test.ps1 -Repeat 30` wykonuje 30 kolejnych przebiegów. Każdy obejmuje rzeczywiste odliczanie 15 sekund, blokady plików, zamknięcie okna i przerwanie procesu nadrzędnego. Całość zajmuje około dziesięciu minut. Pierwszy błąd zatrzymuje serię.

Oddzielne polecenie `.\test.ps1 -UI` sprawdza edytor, zmianę języka oraz krótką i długą blokadę pliku z wynikiem. Odczytuje rzeczywiste ekrany i waliduje konfigurację bez jej zastosowania. Zrzuty z testu zostają w `bin\checks`. Polecenie `.\release.ps1` kompiluje program, uruchamia podstawowe testy i tworzy lokalne archiwa w `dist`. Niczego nie publikuje.

Opcjonalny autostart dla wszystkich użytkowników jest dostępny po kompilacji. Sprawdź `.\autostart.ps1 -Action Status`. W 64-bitowym PowerShell uruchomionym jako administrator parametr `-Action Enable` kopiuje EXE do Program Files i rejestruje otwieranie okna po zalogowaniu. Parametr `-Action Disable` usuwa wpis autostartu i pozostawia zainstalowany plik. Autostart nie włącza skrótów automatycznie.

## Ustawienie obrazu

1. Wybierz uszkodzony monitor. Sprawdź numer, nazwę, rozmiar sygnału i aktualne odświeżanie. Po zmianie połączenia kliknij **Odśwież**. Przed próbą na ekranie głównym pojawia się dodatkowe pytanie.
2. Wpisz marginesy **Lewy**, **Górny**, **Prawy** i **Dolny** w fizycznych pikselach. Przycisk **Wyzeruj** ustawia zera w edytorze. Szerokość pulpitu to szerokość sygnału pomniejszona o lewy i prawy margines. Analogicznie program liczy wysokość.
3. Możesz też wybrać **+ Dodaj skrót**. Wpisz nazwę, szerokość i wysokość. Wybierz wyrównanie lub wpisz przesunięcie od lewej i od góry. Dla sygnału 1920 × 1080 i 322 uszkodzonych kolumn z lewej wpisz 1598 × 1080 i wybierz **Do prawej u góry**. Sprawdź X = 322 i Y = 0. **Zapisz skrót** zapisuje przycisk lokalnie i uruchamia walidację. Pod **•••** możesz go zmienić lub usunąć.
4. Dla każdego rozmiaru sygnału masz trzy miejsca na skróty. Na Twoim koncie Windows są one wspólne dla ekranów o tym samym rozmiarze sygnału. Kliknięcie skrótu wczytuje wymiary i sprawdza wybrany monitor. Obraz pozostaje bez zmian.
5. Przy ręcznej edycji kliknij **Sprawdź**. Windows waliduje układ bieżący i proponowany przez `SDC_VALIDATE`. Zmiana pola unieważnia wynik. Program nie podmienia odrzuconej rozdzielczości na węższą. Jeśli ustawienia są już aktywne, Test i Zastosuj pozostają niedostępne.
6. Wybierz **Test**. Na monitorze sprawdź wszystkie krawędzie, ruch kursora, pasek zadań i proporcje okręgu. Po 15 sekundach osobny proces przywróci poprzedni układ. **Esc** lub **Cofnij teraz** kończy próbę wcześniej. Test nie zapisuje ustawień na stałe.
7. Aby zachować zmianę, wybierz **Zastosuj**, sprawdź obraz i kliknij **Zachowaj** podczas odliczania. Limit 15 sekund rozpoczyna się tuż przed zastosowaniem trybu. Weryfikacja zajmuje część tego czasu. Po upływie limitu, utracie geometrii lub zamknięciu interfejsu proces zabezpieczający cofa próbę. Dopiero potwierdzenie pozwala na zapis w bazie Windows.

Przyciskiem **EN** lub **PL** zmienisz język. Program zapamięta wybór na Twoim koncie Windows.

## Brak rozdzielczości lub błąd 31

MonitorCrop sprawdza listę rozmiarów pulpitu zwróconą przez `EnumDisplaySettingsExW`. Obecność rozmiaru na liście nie gwarantuje akceptacji przy danym sygnale. Brak dostępu do listy jest sygnalizowany osobno. Kod 31 jest ogólny. W oknie **Diagnostyka** znajdziesz nazwy API, flagi i kody wyników.

Jeśli brakuje dokładnego rozmiaru, możesz skorzystać z osobnego narzędzia [Scaled Resolution Editor (SRE) autorstwa ToastyX](https://www.monitortests.com/forum/Thread-Scaled-Resolution-Editor-SRE). SRE zmienia ustawienia sterownika i może wymagać uprawnień administratora. Autor wymienia karty AMD/ATI i NVIDIA oraz wyklucza Intel. Ta lista dotyczy wyłącznie SRE.

1. Zanotuj żądany rozmiar **pulpitu** w MonitorCrop. Zapisz pracę, zaczekaj na koniec próby i zamknij program.
2. Pobierz SRE od autora. Wybierz kartę obsługującą uszkodzony ekran. Zapisz kopię listy przyciskiem **Export**.
3. Dodaj dokładną szerokość i wysokość do listy rozdzielczości skalowanych. Zachowaj istniejące wpisy, parametry fizycznego sygnału i odświeżanie.
4. Wybierz **OK**, uruchom Windows ponownie i otwórz MonitorCrop. Wybierz monitor, kliknij **Sprawdź** i wykonaj **Test**. Aktualizacja sterownika może zresetować listę.
5. Aby wycofać zmianę SRE, zaimportuj kopię lub wybierz **Default** w SRE i uruchom Windows ponownie. W razie potrzeby użyj trybu awaryjnego. MonitorCrop nie instaluje SRE, nie edytuje tej listy ani firmware.

## Odzyskiwanie obrazu

- **Podczas próby** nie potwierdzaj nieprawidłowego obrazu. Zaczekaj na automatyczny powrót lub naciśnij Esc w aktywnym oknie programu. Pozostaw monitor podłączony. Proces zabezpieczający uruchamia się niezależnie z tego samego EXE.
- **Przy blokadzie pliku** potwierdzenie pozostaje niedostępne, dopóki nie można odczytać czasu próby. Proces zabezpieczający korzysta z własnego zegara. Blokada pliku z wynikiem po zakończeniu próby może opóźnić komunikat. Przed kolejną próbą sprawdź bieżący obraz.
- **Po przerwaniu próby** podłącz z powrotem te same ekrany i otwórz MonitorCrop na tym samym koncie i w tej samej sesji Windows. Program podejmie próbę odzyskania układu z dziennika. Można też uruchomić `.\MonitorCrop.exe --recover`. To polecenie obsługuje przerwane próby. Po zatrzymaniu obu procesów lub zawieszeniu Windows termin 15 sekund nie jest gwarantowany.
- **Po zatwierdzeniu ustawień** wybierz ekran, kliknij **Reset**, sprawdź obraz i wybierz **Zachowaj**. Potrzebna jest kopia sprzed pierwszej zatwierdzonej zmiany danego urządzenia. Potwierdzony Reset usuwa tę kopię. Po przepięciu monitora Windows może nadać mu inny identyfikator.
- Gdy obraz pozostaje nieczytelny, użyj drugiego ekranu lub [ustawień uruchamiania Windows](https://support.microsoft.com/en-us/windows/experience/startup-boot/windows-startup-settings), aby włączyć niską rozdzielczość lub tryb awaryjny. Przywróć działającą rozdzielczość Windows. Zmiany w SRE wycofaj osobno.
- Przed odinstalowaniem przywróć obraz i wyłącz ewentualny autostart. Zamknij program i usuń jego pliki. Zachowaj dane lokalne do czasu odzyskania obrazu.

## Potwierdzony sprzęt i ograniczenia

Poniższe wyniki pochodzą z chronionych prób prototypu oraz późniejszych ręcznych testów bety na **jednym zestawie**. Beta przeszła też osobne testy walidacji i symulowanego przywracania. Sam wynik API nie potwierdza wyglądu obrazu na innym panelu.

| Konfiguracja | Wynik |
|---|---|
| Windows 11 x64, kompilacja 26300, Radeon RX 7600 XT, sterownik 32.0.32029.2010 | Dwa aktywne ekrany w trybie rozszerzonym |
| AOC C27G2ZE (27G2G8), HDMI, 1920 × 1080 przy 240 Hz | Po dodaniu rozmiaru w SRE uzyskano 1598 × 1080 przy X = 322 i Y = 0, bez skalowania. Zgodne 117 odczytów pulpitu. Na planszy D3D11 bez ramek użytkownik widział wszystkie krawędzie i równy okrąg. |
| AOC G2490W1G4, DisplayPort, 1920 × 1080 przy 144 Hz | Główny ekran pozostał bez zmian. Nie testowano jego przycinania. |
| Szerokości 1598, 1596 i 1592 przy wysokości 1080 i 60, 120, 144, 240 Hz | Windows zaakceptował walidację z wyrównaniem do prawej. Z tych kombinacji na panelu zastosowano tylko 1598 × 1080 przy 240 Hz. |
| Wyłączny pełny ekran DXGI, własny program D3D11 | Włączyło się rozciąganie i X = 0. Tymczasowe przesunięcie nie wróciło po wyjściu. Wybieraj pełny ekran bez ramek. W razie potrzeby po wyjściu z gry ponownie sprawdź i zastosuj skrót. |

13 grudnia 2026 r. ręczne testy na tym samym zestawie dwóch monitorów potwierdziły zachowanie przycięcia 1598 × 1080 przy 240 Hz po odłączeniu i ponownym podłączeniu zasilania monitora, ponownym uruchomieniu Windows i zalogowaniu na inne lokalne konto Windows, bez ponownego otwierania MonitorCrop. Zadziałały również automatyczne przywrócenie po 15 sekundach w trybie Test oraz Reset do natywnej rozdzielczości. Główny ekran pozostał bez zmian podczas testu przycięcia. To wyniki dla tego zestawu, a nie gwarancja dla innych sterowników i konfiguracji. Skróty i dane odzyskiwania nadal są przypisane do konta użytkownika.

Brakuje potwierdzenia na innym sprzęcie, złączach, w konkretnych grach i na pojedynczym monitorze. Program nie obsługuje przycinania sklonowanego źródła ani obróconego ekranu. Odrzuca układy, w których zachowanie ciągłości pulpitu wymagałoby przestawienia innego monitora. Sterownik może odrzucić rozdzielczość lub zmienić geometrię. MonitorCrop sprawdza CCD i GDI podczas próby. Nie wymusza ustawień w trakcie gry.

## Prywatność i licencja

Program nie ma telemetrii ani automatycznych aktualizacji. Przeglądarkę otwiera wyłącznie przycisk prowadzący do strony SRE. Ustawienia, dzienniki i kopie są lokalne w `%LOCALAPPDATA%\MonitorCrop`. Migawki potrzebują ścieżek urządzeń Windows do bezpiecznego odzyskiwania. Nie publikuj tego katalogu. Przed udostępnieniem sprawdź tekst diagnostyczny i zrzuty.

Copyright © 2026 MonitorCrop contributors. Program jest udostępniany [na licencji GNU GPL wyłącznie w wersji 3](LICENSE), bez gwarancji. [Audyt pochodzenia kodu i licencji](PROVENANCE.md).
