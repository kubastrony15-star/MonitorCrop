# MonitorCrop · Najczęstsze pytania

[Instrukcja](README.pl.md) · [English](FAQ.md)

### Czy mogę pominąć uszkodzony narożnik bez utraty całego pasa?

Windows wymaga prostokątnego pulpitu. Przy uszkodzeniu narożnika porównaj przycięcie z dwóch różnych stron. Na przykład na ekranie 1920 × 1080 uszkodzony obszar 100 × 80 w lewym górnym rogu można ominąć lewym marginesem 100 px albo górnym 80 px. Sprawdź, który rozmiar zaakceptuje sterownik.

### Jak utworzyć przycisk z własną rozdzielczością?

Wybierz monitor i kliknij **+ Dodaj skrót**. Wpisz szerokość i wysokość w pikselach, a następnie wybierz wyrównanie. Przy uszkodzeniu z lewej opcja **Do prawej u góry** dosunie obraz do prawej krawędzi. Możesz też wpisać X od lewej i Y od góry. Zapisz skrót i sprawdź podgląd. Pod **•••** możesz zmienić lub usunąć skrót.

### Dlaczego pulpit jest mniejszy od sprawnej części ekranu?

Przy mapowaniu 1:1 jeden piksel pulpitu zajmuje jeden piksel sygnału. Pulpit 1280 × 720 w sygnale 1920 × 1080 pozostawia 360 niewykorzystanych wierszy. Aby wykorzystać pełną wysokość przy 322 uszkodzonych kolumnach z lewej, wybierz 1598 × 1080 przy X = 322 i Y = 0. Dla swojego monitora użyj wymiarów sygnału podanych w aplikacji.

### Dlaczego przyciski Test i Zastosuj są nieaktywne?

Po zmianie marginesów kliknij **Sprawdź**. Oba przyciski pozostaną nieaktywne, jeśli ustawienia już działają, wymiary są nieprawidłowe albo Windows odrzucił konfigurację. Przeczytaj komunikat pod skrótami. Dokładny wynik API znajdziesz w oknie **Diagnostyka**.

### Czy błąd 31 oznacza, że potrzebuję SRE?

Kod 31 jest ogólny. Sprawdź, czy Windows wymienia dokładny rozmiar źródła. Jeśli go brakuje, zobacz [instrukcję SRE](README.pl.md#brak-rozdzielczości-lub-błąd-31). Nawet rozdzielczość obecna na liście może nie przejść walidacji przy bieżącym odświeżaniu lub układzie ekranów. Nie wymuszaj odrzuconego trybu.

### Co zrobić, kiedy zniknie obraz?

Zostaw ekran podłączony i odczekaj 15 sekund bez potwierdzania. Jeśli okno MonitorCrop jest aktywne, możesz nacisnąć **Esc**. Po przerwaniu próby otwórz program w tej samej sesji Windows. Jeśli zmiana została zatwierdzona, użyj **Reset** i potwierdź przywrócony obraz. Zobacz [instrukcję odzyskiwania](README.pl.md#odzyskiwanie-obrazu).

### Czy przycięcie pozostanie po grze lub ponownym uruchomieniu komputera?

Wybieraj **pełny ekran bez ramek**. Wyłączny pełny ekran DXGI w teście D3D11 usunął przesunięcie i włączył rozciąganie. Po wyjściu z gry sprawdź bieżący układ. Po zatwierdzeniu program zleca Windows zapis konfiguracji. Na przetestowanym zestawie z Radeonem zapisane przycięcie pozostało po restarcie Windows, odłączeniu zasilania monitora i zalogowaniu na inne lokalne konto Windows, bez otwierania MonitorCrop. Skróty i pliki odzyskiwania pozostają przypisane do konta użytkownika. Nie potwierdzono trwałości na innych konfiguracjach. Zapisany skrót ułatwia ponowną walidację i zastosowanie ustawień.

### Na jakim sprzęcie przetestowano program?

Przycięcie potwierdzono na monitorze AOC C27G2ZE podłączonym przez HDMI do Radeona RX 7600 XT. Drugi ekran pozostał bez zmian. Szczegóły znajdziesz w [tabeli sprzętu i ograniczeń](README.pl.md#potwierdzony-sprzęt-i-ograniczenia).

### Kiedy pojawi się obsługa NVIDIA?

Testy zgodności z kartami NVIDIA są planowane w ramach prac nad kolejnymi wydaniami. Nie ma jeszcze potwierdzonej daty premiery. Jeśli masz kartę NVIDIA i uszkodzony monitor, zgłoszenie dotyczące zgodności będzie pomocne.

### Co z grafiką Intel?

Grafika Intel nie była jeszcze testowana. Zgodność wymaga sprawdzenia; nie ustalono terminu wprowadzenia obsługi.

### Czy MonitorCrop obniża odświeżanie?

W przetestowanej konfiguracji z Radeonem RX 7600 XT monitor zachował sygnał 240 Hz i mapowanie pikseli 1:1. Inne sterowniki mogą odrzucić żądaną konfigurację. Zobacz [potwierdzony sprzęt i ograniczenia](README.pl.md#potwierdzony-sprzęt-i-ograniczenia).

### Co dołączyć do zgłoszenia błędu?

Podaj wersję programu, kompilację Windows, model GPU i wersję sterownika, model monitora, złącze, rozmiar sygnału, odświeżanie, marginesy i kod błędu API. Przejrzyj kopiowany tekst. Usuń numery seryjne, ścieżki urządzeń, nazwy użytkowników i obce okna ze zrzutów. Zachowaj dzienniki odzyskiwania i kopie ustawień dla siebie.
