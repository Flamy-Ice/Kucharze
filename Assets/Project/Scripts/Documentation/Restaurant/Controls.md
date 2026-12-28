# Sterowanie restauracją

Każda postać ma wspólne sterowanie w Burgerze, Pizzy i Kebabie.

| Akcja | PC | Xbox / PlayStation | Android |
|---|---|---|---|
| Ruch | WASD | Lewy analog | Joystick po lewej |
| Podnieś / odłóż | E | A / Cross | Ikona podnoszenia |
| Praca | Przytrzymaj F | Przytrzymaj X / Square | Przytrzymaj ikonę pracy |
| Dash | Q | B / Circle | DASH, wyszarzony podczas niedostępności |

Bieg zachowuje dotychczasowe przypisania: lewy Shift / prawy trigger. Ruch pozostaje względem świata XZ. Nie dodano nowych zdolności.

**Podnoszenie** wykonuje jedną operację na naciśnięcie: pobranie ze źródła, zwrot składnika, odłożenie, połączenie, odebranie, podanie lub wyrzucenie. Trzymanie tego przycisku nie powtarza operacji i nie rozpoczyna pracy.

Przycisk podnoszenia jest dostępny wyłącznie wtedy, gdy bieżący stan rąk i stanowiska pozwala wykonać operację: pobranie, odłożenie, połączenie, zwrot, podanie lub wyrzucenie. Puste ręce przy pustym blacie, niepasujące składniki, pusty stojak i jedzący gość nie aktywują przycisku. Podgląd nie zmienia przedmiotów i działa także na replikach z potwierdzonego stanu; ostateczną operację nadal sprawdza serwer. Szary przycisk dotykowy nie wysyła żądania.

**Praca** zaczyna się od razu po przytrzymaniu osobnego przycisku; nie ma opóźnienia rozpoznawania 0,18 s. Służy do krojenia, wałkowania, ugniatania, rozsmarowywania, polewania, zwijania, zbierania z rusztu i mycia. Najpierw odłóż składnik przyciskiem podnoszenia. Przycisk pracy sam niczego nie odkłada ani nie podnosi. Wyjątkiem wynikającym z przepisu pozostaje ruszt: po zakończeniu zbierania mięso trafia do rąk lub trzymanej pasującej tortilli. Zakończenie zwykłej pracy zostawia danie na stanowisku; odbierasz je osobnym przyciskiem.

Przez **LowWall** i **DiningLowWall** można użyć podnoszenia pustymi rękami na zajętym blacie Counter lub Preparation. Nadal liczą się zasięg, kierunek spojrzenia, inne przeszkody i blokada stanowiska w trakcie pracy. Odkładanie i praca wymagają dojścia do blatu bez ściany po drodze.

Puszczenie pracy, utrata zaznaczonego celu/zasięgu, utrata fokusu i blokada wejścia przerywają pracę. Sam ruch oraz przepychanie nie resetują postępu, dopóki ten sam obiekt pozostaje zaznaczony. Otwarcie menu nie pauzuje świata. Przytrzymany podczas blokady przycisk trzeba puścić i nacisnąć ponownie. Podnoszenie podczas własnej pracy najpierw ją przerywa; nie pozwala zabrać przedmiotu zajętego przez inną osobę.

## Mobile i lobby

Na Androidzie, również w Device Simulator, prawa strona restauracji ma ikony podnoszenia, pracy i dasha (bez napisów PICK UP i WORK pod przyciskami), a lewa joystick. Osobne identyfikatory palców pozwalają poruszać joystickiem i trzymać przycisk pracy; sam ruch nie przerywa pracy, dopóki ten sam obiekt pozostaje zaznaczony. Wyjście palcem poza przycisk pracy lub wyłączenie panelu zwalnia pracę. Układ jest wewnątrz HudSafeArea, w orientacji poziomej. Na desktopie dotykowe elementy są ukryte.

W lobby z przycisków akcji widoczny jest tylko DASH; joystick i przycisk otwarcia menu pozostają dostępne. Nie ma podnoszenia ani pracy. Kod dołączenia jest biały z ciemnym obrysem, ustawianym na dedykowanym materiale LobbyCode, bez zmieniania wspólnego materiału fontu.

## Konfiguracja

**Tools > Kucharze > Restaurant > Configure Platform Controls** aktualizuje tylko sterowanie/HUD istniejących scen, bez przebudowy kuchni. Przed użyciem zapisz sceny i wyjdź z Play Mode. Generatory przykładów wykorzystują tę samą konfigurację. Runtime pozostaje oddzielony od kodu Editor; żądania przenoszenia i pracy korzystają z istniejących adapterów i walidacji serwera.

`RestaurantInteractionInput` zachowuje zapisane `keyboardBinding` jako przycisk podnoszenia i dodaje `workKeyboardBinding`. `RestaurantInteractionController.Interact` oznacza przeniesienie, a `SetInteractionHeld` wyłącznie pracę. Zmienione znaczenie starego przytrzymania jest świadomą zmianą kontraktu zgodną z decyzją użytkownika. Format wiadomości sieciowych pozostaje ten sam, ale wszyscy uczestnicy powinni używać bieżącego buildu z tym samym mapowaniem.

Wyniki wykonanych sprawdzeń i ograniczenia są w [Validation.md](../Movement/Validation.md).

Przycisk dasha wyszarza się od początku aktywnego zrywu aż do końca odnowienia. Po odzyskaniu gotowości natychmiast wraca do normalnego wyglądu. Nie ma licznika ani animowanego wypełnienia.


