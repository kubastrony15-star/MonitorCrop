# <img src="docs/logo.png" width="40" height="40" alt=""> MonitorCrop

**v0.1.0-beta** · Windows 11 x64 · [English](README.md) · [FAQ](FAQ.pl.md) · [Wydania](https://github.com/kubastrony15-star/MonitorCrop/releases)

MonitorCrop to mały program dla monitorów z uszkodzoną krawędzią lub narożnikiem. Zamiast rozciągać obraz albo chować część paska zadań, przenosi pulpit na sprawny obszar ekranu w obrębie dotychczasowego sygnału.

Projekt zaczął się od uszkodzonego monitora AOC 240 Hz. Po odcięciu 322 kolumn z lewej strony pozostałe 1598 × 1080 pikseli można było wykorzystać jako normalny pulpit, bez zmiany sygnału 1920 × 1080 i odświeżania.

![MonitorCrop z ustawionym lewym marginesem](docs/monitorcrop-pl.png)

- Przycinanie z każdej z czterech stron.
- Zachowanie parametrów sygnału i mapowania 1:1, jeśli sterownik na to pozwala.
- Zapisywanie własnych rozdzielczości i przesunięć jako skrótów.
- Test ustawień z automatycznym cofnięciem.
- Interfejs po polsku i angielsku.

## Pobieranie i wymagania

Pobierz paczkę Windows x64 i plik `SHA256SUMS.txt` z zakładki [Wydania](https://github.com/kubastrony15-star/MonitorCrop/releases). Sprawdź sumę SHA-256 archiwum, rozpakuj je i uruchom `MonitorCrop.exe`. Nie trzeba instalować programu ani zwykle nadawać mu uprawnień administratora. Beta nie ma podpisu cyfrowego; w paczce są też odpowiadające jej źródła.

Potrzebujesz Windows 11 x64, .NET Framework 4.8 lub nowszego i lokalnej sesji pulpitu. Przy kilku ekranach wybierz tryb **Rozszerz**, nie Duplikuj. Sterownik musi obsługiwać potrzebną rozdzielczość i wirtualny obraz pulpitu.

## Ustawienie obrazu

1. Zapisz pracę i przygotuj drugi sposób dostępu do Windows, szczególnie jeśli masz tylko jeden ekran.
2. Wybierz uszkodzony monitor, wpisz marginesy w fizycznych pikselach, sprawdź podgląd i kliknij **Sprawdź**.
3. Wybierz **Test**. Sprawdź rzeczywisty obraz, krawędzie, kursor, pasek zadań i proporcje. Test nie zapisuje układu na stałe.
4. Jeśli wszystko wygląda dobrze, kliknij **Zastosuj**, a następnie **Zachowaj** przed końcem odliczania.

Limit 15 sekund rozpoczyna się tuż przed zmianą trybu. Weryfikacja zajmuje część tego czasu. Osobny proces próbuje przywrócić poprzedni układ, gdy nie potwierdzisz zmiany, zamkniesz program lub zmieni się geometria obrazu. Aby cofnąć próbę wcześniej, naciśnij **Esc** w aktywnym oknie albo kliknij **Cofnij teraz**. Próba na monitorze głównym wymaga dodatkowego potwierdzenia.

Dla przykładu z AOC wystarczy ustawić lewy margines na 322, pozostałe na zero. Możesz też wybrać **+ Dodaj skrót**, wpisać 1598 × 1080 i wybrać **Do prawej u góry** (X = 322, Y = 0). Dla każdego rozmiaru sygnału są trzy miejsca na skróty. Pod **•••** można je edytować i usuwać. Skrót wczytuje i sprawdza ustawienia, ale sam ich nie stosuje. Przy pierwszym uruchomieniu wszystkie miejsca są puste.

## Brak rozdzielczości lub błąd 31

Nie każdy sterownik udostępnia dowolny rozmiar pulpitu. Jeśli brakuje dokładnej rozdzielczości, może pomóc [Scaled Resolution Editor (SRE) autorstwa ToastyX](https://www.monitortests.com/forum/Thread-Scaled-Resolution-Editor-SRE). To osobny program zmieniający ustawienia sterownika; może wymagać uprawnień administratora.

1. Zanotuj rozmiar pulpitu w MonitorCrop, zapisz pracę i zamknij program po zakończeniu próby.
2. W SRE wybierz GPU obsługujące monitor i wyeksportuj kopię dotychczasowej listy.
3. Dodaj dokładną szerokość i wysokość pulpitu. Nie usuwaj istniejących pozycji i nie zmieniaj parametrów fizycznego sygnału.
4. Zapisz zmiany, zrestartuj Windows i sprawdź rozdzielczość w MonitorCrop.

Aby wycofać zmiany, zaimportuj kopię albo użyj opcji Default w SRE i uruchom system ponownie. Aktualizacja sterownika może zresetować listę. MonitorCrop nie instaluje SRE i nie modyfikuje jego ustawień.

Błąd 31 jest ogólny: nawet dostępna rozdzielczość może nie przejść walidacji. Sprawdź wynik API w Diagnostyce, zamiast wymuszać odrzucony tryb. Autor SRE wymienia AMD/ATI i NVIDIA, ale nie Intel. Nie jest to lista kompatybilności MonitorCrop.

## Odzyskiwanie obrazu

- Jeżeli obraz zniknie podczas próby, zostaw monitor podłączony i nie zatwierdzaj zmiany. Poczekaj na cofnięcie albo naciśnij Esc w aktywnym oknie aplikacji.
- Po przerwaniu próby podłącz te same ekrany i otwórz MonitorCrop na tym samym koncie oraz w tej samej sesji Windows. Możesz też uruchomić `MonitorCrop.exe --recover`.
- Po zapisaniu ustawień użyj **Reset**, sprawdź obraz i potwierdź przywrócenie. Reset wymaga kopii sprzed pierwszego zatwierdzonego przycięcia zapisanej na tym koncie. Po udanym potwierdzeniu usuwa kopię.
- Jeżeli odzyskiwanie nie działa, użyj drugiego ekranu lub [ustawień uruchamiania Windows](https://support.microsoft.com/en-us/windows/experience/startup-boot/windows-startup-settings), aby włączyć niską rozdzielczość lub tryb awaryjny. Zmiany SRE wycofaj osobno.

Blokada pliku odliczania nie zatrzymuje zegara procesu przywracającego. Nieczytelne potwierdzenie nie pozwala zapisać ustawień. Cofnięcie w ciągu 15 sekund nie jest gwarantowane, gdy zawiesi się Windows, sterownik lub proces odzyskiwania.

Przed usunięciem programu przywróć zapisane przycięcie do poprzedniego stanu i wyłącz ewentualny autostart. Zachowaj lokalną kopię do czasu odzyskania obrazu.

## Potwierdzony sprzęt i ograniczenia

Testy na jednym komputerze z Windows 11 x64 (kompilacja 26300, Radeon RX 7600 XT, sterownik 32.0.32029.2010) i dwoma ekranami w trybie rozszerzonym.

| Monitor | Wynik |
| --- | --- |
| AOC C27G2ZE (27G2G8), HDMI, 1920 × 1080 @ 240 Hz | 1598 × 1080 przy X = 322, Y = 0, mapowanie 1:1 po dodaniu rozdzielczości w SRE. |
| AOC G2490W1G4, DisplayPort, 1920 × 1080 @ 144 Hz | Bez zmian podczas przycinania. Nie testowano jego przycinania. |

Ręczne testy bety 13 grudnia 2026 r. potwierdziły zachowanie przycięcia po restarcie Windows, odłączeniu zasilania monitora i zalogowaniu na inne konto lokalne bez otwierania MonitorCrop. Zadziałały również cofnięcie po 15 sekundach i Reset. W teście prototypu D3D11 bez ramek obraz miał poprawne proporcje i widoczne wszystkie cztery krawędzie.

To wyniki dla jednego zestawu. Inne GPU, monitory i praca z pojedynczym ekranem nie zostały potwierdzone na rzeczywistym sprzęcie. Planowane są testy NVIDIA; Intel nie był testowany. Program nie obsługuje ekranów obróconych, sklonowanych ani układów wymagających przesunięcia innego monitora.

**W grach wybieraj pełny ekran bez ramek.** W próbie D3D11 ten tryb zachował przycięcie. Wyłączny pełny ekran DXGI wyzerował przesunięcie i rozciągnął obraz. Po wyjściu zapisany układ wrócił samoczynnie. We wcześniejszej próbie tymczasowy układ nie wrócił. MonitorCrop nie wymusza przywracania po grze. Sprawdź podgląd i w razie potrzeby ponownie zastosuj skrót.

## Kompilacja ze źródeł

Uruchom 64-bitowy PowerShell w katalogu projektu:

```powershell
.\build.ps1
.\test.ps1
.\bin\x64\MonitorCrop.exe
```

Kompilacja korzysta z kompilatora C# dla .NET Framework, WinForms i System.Drawing dostępnych w Windows. Skrypty nie pobierają pakietów. W [FAQ](FAQ.pl.md#jak-uruchomić-testy-lub-przygotować-wydanie) opisano dodatkowe testy, tworzenie paczek i opcjonalny autostart.

## Prywatność i licencja

Bez telemetrii i automatycznych aktualizacji. Przeglądarkę otwiera tylko przycisk prowadzący do SRE. Ustawienia, logi, kopie i skróty są w `%LOCALAPPDATA%\MonitorCrop` i należą do danego konta Windows. Kopie zawierają ścieżki urządzeń; nie udostępniaj całego katalogu. Sprawdź logi i zrzuty przed publikacją.

Copyright © 2026 MonitorCrop contributors. [GNU GPL-3.0-only](LICENSE), bez gwarancji. [Pochodzenie kodu i przegląd licencji](PROVENANCE.md).
