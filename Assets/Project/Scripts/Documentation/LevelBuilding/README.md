# Budowanie restauracji

System służy do budowania zapisanych poziomów produkcyjnych w edytorze. Aktualne sceny to burgerlevels, pizzalevels i kebablevels; dawne osobne przykłady, testy i generatory zostały usunięte. Inspectory, kopiowanie, live preview i Undo/Redo pozostają dostępne. Szczegóły bieżących ścieżek: [mapa projektu](../ProjectStructure.md).

## Architektura i pliki

- `LevelBuilding/RestaurantGrid.cs`: rozmiar pola, przeliczanie współrzędnych i granice restauracji.
- `LevelBuilding/RestaurantTile.cs`: zapis konfiguracji jednego pola, adres `Cell`, podłoga, wyposażenie, ćwierćobroty, offset i cztery ściany.
- `LevelBuilding/RestaurantEdge.cs`: wspólny adres krawędzi dla obu sąsiadujących kafelków.
- `LevelBuilding/Definitions/`: definicje ScriptableObject prefabów podłóg, wyposażenia i ścian.
- `Project/Gameplay/LevelBuilding/Materials/`: shader `TilesShader` i materiał `tiles` od Szymona. Prefaby podłóg FloorA i FloorB używają tego materiału w Burgerze, Pizzy i Kebabie.
- `LevelBuilding/Editor/`: aktualizacja zapisanej scenerii, Inspectory, kopiowanie i bieżąca walidacja konfiguracji kafelków.
- `LevelBuilding/Editor/RestaurantTileCopy.cs`: kopiowanie konfiguracji do wybranego pola, z zastępowaniem konfiguracji zajętego kafelka.
- `Camera/RestaurantCameraTarget.cs`: znacznik gracza, którego uwzględnia kamera.
- `Camera/RestaurantCameraFraming.cs`: obliczanie bezpiecznej odległości kamery.
- `Camera/RestaurantCameraRig.cs`: spokojny ruch kamery Cinemachine i konfiguracja obiektywu.

Kod zachowuje namespace `ModularMovement`. Korzysta z istniejącego `PlayerMovementSystem3D`, Input System, Cinemachine i URP. Nie zmienia wykonywania ruchu: lokomocję nadal realizuje wyłącznie istniejący PlayerMotor. Kod poziomów i kamery nie używa Netcode. Kod edytora pozostaje w `Editor/`, poza buildem gracza.

W materiale `tiles` parametr **TileCount** steruje gęstością wzoru w przestrzeni świata. Przy wartości `1` jeden kwadrat szachownicy ma bok około 0,5 m. Fuga biegnie wzdłuż wszystkich krawędzi kwadratów i zachowuje ciągłość między prefabami podłogi. Stonowane kolory, płytka fuga i matowe wykończenie ograniczają migotanie z perspektywy kamery gry.

## Otwieranie przykładu

1. Zapisz własną pracę przez **File > Save** i wyjdź z Play Mode.
2. W oknie **Project** otwórz **Assets > Project > Placeholders > Scenes > Restaurant**. Kliknij dwukrotnie **Burger**.
3. W **Hierarchy** rozwiń **Restaurant Grid**. Przykład ma 48 pól w siatce 8 × 6, każde o szerokości 2 m. Podłogi stykają się dokładnie krawędziami; nie mają pomniejszenia ani szczelin. Scena zawiera blaty, kuchenkę, zlew i 26 zewnętrznych ścian z wejściem szerokim na dwa pola.
4. Włącz **Play**. Jedna postać `Player` obsługuje WASD/E/F/Spację, standardowy pad oraz sterowanie dotykowe. Kolejni gracze dołączają online.
5. Postać używa istniejącego prefabu Player. To przykład autorski, a nie nowy tryb jednoosobowy; kolejni gracze dołączają online.

Podnoszenie i praca mają osobne przyciski: E/F lub A/Cross oraz X/Square. Dash: Spacja lub B/Circle. Pełne mapowanie: [Controls.md](../Restaurant/Controls.md).

Scenę wygenerowano z istniejących materiałów lobby i prefabu Player. Definicje są w **Assets > Project > Gameplay > LevelBuilding > Definitions**, a proste modele wyposażenia, podłóg i ścian w **Assets > Project > Placeholders > LevelBuilding > Prefabs**. Oryginalne prefaby i materiały pozostają współdzielonymi zasobami.

## Edycja kafelków

1. Zaznacz dowolny `Tile_x_z` w **Hierarchy > Restaurant Grid**.
2. W komponencie **Restaurant Tile** wybierz **Floor**. Dostępne przykładowe definicje to `FloorA` i `FloorB` w **Gameplay > LevelBuilding > Definitions**.
3. Ustaw **Equipment** na `Counter`, `Stove` lub `Sink`. Wartość **None** oznacza **Empty**: pozostaje sama podłoga.
4. Kliknij **Rotate Left** albo **Rotate Right**. Obrót dotyczy wyposażenia, co 90°. Podłoga i kierunki ścian nie obracają się. **Quarter Turns** przyjmuje 0–3.
5. **Equipment Offset** przesuwa wyposażenie w metrach względem środka kafelka, w osiach siatki. Offset nie obraca się razem z modelem.
6. Pola **North**, **East**, **South**, **West** wybierają definicję ściany albo **None**. Kierunki to odpowiednio +Z, +X, −Z, −X. W przykładzie `HighWall` ma wysokość 2,4 m, `SideWall` 1,2 m, a `LowWall` 0,6 m. Niskie ściany od strony kamery ułatwiają widoczność.
7. Przesuwaj kafelek narzędziem **Move (W)** albo zmień **Cell**. Po ruchu obiekt przyciąga się do środka pola; Y, obrót i skala kafelka wracają do wartości siatki. Pozostaw kafelki bezpośrednio pod Restaurant Grid.
8. W sekcji **Copy Tile** wybierz **Left (-X)**, **Right (+X)**, **Up (+Z)** albo **Down (-Z)**. Kopia trafia dokładnie do wskazanego sąsiada, także gdy pole jest zajęte. Możesz też wpisać dowolne współrzędne w **Target Cell (X, Z)** i kliknąć **Copy to Target Cell**. Pierwsza współrzędna to X, druga to Z. Nowy lub zmieniony kafelek zostaje zaznaczony, więc kolejne kliknięcie pozwala budować dalej w tym samym kierunku.
9. **Ctrl+Z** cofa zmianę razem z podglądem, **Ctrl+Y** przywraca ją. **Ctrl+S** zapisuje konfigurację oraz wygenerowane obiekty. Aktualizacja podglądu odbywa się również przed zapisem sceny.

Nie dodawaj własnych elementów do **Generated Tile Scenery** ani **Generated Shared Walls**: system zastępuje te grupy. Własne dekoracje trzymaj poza nimi. Dodatki dziecka kafelka poza generowaną grupą pozostają zachowane.

Na pustym polu powstaje kopia kafelka. Na zajętym polu zastępowane są jego podłoga, wyposażenie, obrót, offset i cztery ustawienia ścian; adres, własne komponenty i ręcznie dodane dekoracje docelowego kafelka pozostają zachowane. **Ctrl+Z** przywraca poprzednią konfigurację, **Ctrl+Y** ponawia kopiowanie. Kopiowanie na pole źródłowe nic nie zmienia. Nie powstają nakładające się podłogi ani collidery. Ręczne **Ctrl+D** nadal można wykorzystać do duplikowania i przesuwania; istniejące błędne duplikaty tego samego adresu trzeba najpierw rozsunąć lub usunąć.

## Wejście i zadaszenie dla gości

1. Na polu tuż za otwartą krawędzią drzwi, po stronie wnętrza, wybierz **Restaurant Tile > Equipment > Guest Entrance**. W trzech restauracjach użyj **Tile_-1_-3** z **Quarter Turns = 0**. Lokalny kierunek +Z standardowo wskazuje wnętrze. Przy obrocie znacznika o 180° klienci rozpoznają stronę zewnętrzną po położeniu daszku. Krawędź między tym polem a werandą zostaw bez ściany.
2. Na lewym końcu werandy ustaw **Guest Canopy** jako **Equipment** na **Tile_-5_-4**, z **Quarter Turns = 1** i **Equipment Offset = (0, 0, 0)**. Daszek zajmuje to pole oraz sąsiednie pole po prawej stronie względem kierunku wyjścia. W tej orientacji sąsiadem jest **Tile_-5_-5**. Przypisz mu podłogę i zostaw **Equipment = None**.
3. Weranda to dwa rzędy zwykłych kafelków o adresach X od −5 do −1, Z od −5 do −4. Mają podłogę **FloorA**, a na lewym, prawym i przednim brzegu ściany **LowWall**. Wybierz poszczególne kafelki, żeby zmienić podłogę lub obrys werandy.
4. W Play Mode klienci ustawiają się po jednym na środku kolejnych kafelków werandy, zaczynając od pola przed drzwiami. Po zwolnieniu czystego stolika pokonują oznaczone drzwi, a następnie szukają przejścia po podłogach z uwzględnieniem ścian i colliderów wyposażenia. Inspector zgłasza brak wolnego pola pod drugą częścią zadaszenia.

## Ściany wspólne

W produkcyjnych restauracjach wybierz **HighWall**, **SideWall** lub **LowWall** dla ścian kuchni. Odpowiedniki **DiningHighWall**, **DiningSideWall** i **DiningLowWall** mają te same wymiary, z materiałem sali gości. Używamy go również na werandzie oraz w prefabie **PartitionWall**. Zmiana definicji działa w podglądzie kafelków i zapisuje się przy zapisie sceny.

Wschodnia krawędź pola (0,0) i zachodnia krawędź pola (1,0) mają jeden wspólny adres. Wystarczy skonfigurować ścianę z jednej strony. Wybranie tej samej definicji po obu stronach nadal tworzy tylko jeden prefab. Dwie różne definicje na tej samej krawędzi dają ostrzeżenie; rozstrzygnięcie jest stałe: pierwszeństwo ma pierwszy kafelek w Hierarchy. Usuń sprzeczne ustawienie albo ustaw ten sam typ po obu stronach.

Odcinki są umieszczane na wspólnych końcach krawędzi, również przy narożnikach. Długość dopasowuje się do pola; wysokość i grubość grafiki pozostają cechą modelu. Kolizja ma wspólne wymiary opisane poniżej. System nie dodaje automatycznie drzwi ani rozbudowanych wariantów narożników.

Grafika ścian może mieć różną wysokość, ale kolizja jest wspólna dla każdego typu: pojedynczy BoxCollider od podłogi do **2,48 m**, o grubości **0,22 m** (obrys najwyższej bieżącej ściany razem z nakładką). Długość bariery wypełnia dokładnie krawędź pola. Dotychczasowe collidery modelu są wyłączane; podgląd i zapis automatycznie odtwarzają pełną barierę także dla nowych definicji, obrotów i zmiany Cell Size. Nie usuwaj ściany z pola, jeśli ma ono pozostać zablokowane; niska grafika nie tworzy przejścia. Otwarte krawędzie bez definicji nadal pozostają przejściami. `RestaurantWallCollisionAuthoring` wykonuje to wyłącznie w edytorze; build używa zapisanych colliderów.

**LowWall** i **DiningLowWall** mają komponent `RestaurantLowWall`. Pozwala podnieść z zajętego blatu przedmiot pustymi rękami, gdy jest w zasięgu i po drodze nie ma innej przeszkody. Dotyczy blatów typu Counter i Preparation. Odkładanie i praca nadal wymagają dojścia do blatu bez ściany po drodze. Collider nadal blokuje ruch na całej wysokości bariery.

## Tworzenie kolejnego poziomu

Najłatwiej otworzyć `Burger` i wybrać **File > Save As…**. Zapisz własną scenę pod nową nazwą w **Assets/Project/Placeholders/Scenes/Restaurant/**. Dostosuj kafelki, wyposażenie, ściany i początkowe pozycje postaci. Nie nadpisuj przykładów ani scen współpracowników.

Możesz zacząć od pustego poziomu:

1. Wybierz **GameObject > Create Empty**, nazwij obiekt `Restaurant Grid`.
2. W **Inspector > Add Component** wyszukaj **Restaurant Grid**. Pozostaw **Transform > Rotation** (0,0,0), **Scale** (1,1,1). Pozycję siatki można przesunąć.
3. W **Restaurant Grid** ustaw **Cell Size** na `2` m i **Framing Height** na `3` m. Zmiana Cell Size zachowuje adresy pól i skaluje podłogi oraz długości ścian. Wyposażenie zachowuje własne rozmiary.
4. Kliknij **Add Tile at Free Cell**. Nowe pole zostanie zaznaczone. Wybierz definicję **Floor**, następnie wyposażenie i ściany.
5. Powielaj pola, korzystając z ich Inspectora. Zaznaczenie siatki rysuje obrysy pól w Scene View.
6. Skopiuj z przykładu obiekty **Main Camera**, **Restaurant Cinemachine Camera** i **Restaurant Light**. W komponencie **Restaurant Camera Rig** przypisz nowy **Room** i właściwą **Output Camera**. Upewnij się, że scena ma tylko jeden aktywny AudioListener i jedną główną kamerę.
7. Dodaj **Restaurant Camera Target** na główny obiekt każdej postaci, którą ma uwzględniać kamera. W przyszłej integracji online znacznik może znajdować się w prefabie gracza; kamera nie wymaga NetworkManagera.
8. Zapisz scenę. Sama scena autorska nie zmienia listy buildów ani wyboru scen w lobby; podłączenie pełnego poziomu online wymaga istniejącego przepływu lobby i sieciowych prefabów.

Polecenie **Tools > Kucharze > Level Building > Create Burger Example** jest przeznaczone wyłącznie do pierwszego utworzenia przykładu. Odmawia nadpisania istniejącej sceny i zachowuje istniejące definicje/prefaby. Przed użyciem zapisz bieżącą scenę, również pustą Untitled.

## Dodawanie nowych prefabów

1. Utwórz model podłogi na osobnym głównym obiekcie z pozycją i obrotem zero oraz skalą jeden. Górna powierzchnia powinna być na Y = 0. Podłoga ma być wycentrowana na X/Z i wypełniać dokładnie kwadrat 2 × 2 m, bez pomniejszania. Dodaj collider podłogi.
2. Przeciągnij obiekt z Hierarchy do folderu prefabów w Project. W folderze definicji kliknij prawym przyciskiem **Create > Kucharze > Level Building > Floor**. Ustaw **Prefab** i **Authored Cell Size** na `2`. Ten rozmiar opisuje model przed dopasowaniem do siatki.
3. Wyposażenie twórz z punktem zaczepienia na środku pola, u podstawy na Y = 0. Dla przeszkód dodaj collidery. Utwórz definicję przez **Create > Kucharze > Level Building > Equipment** i przypisz prefab.
4. Ścianę modeluj wzdłuż lokalnej osi X, wycentrowaną na krawędzi, u podstawy na Y = 0. Utwórz **Create > Kucharze > Level Building > Wall**, przypisz prefab i jego **Authored Length**, np. `2` m.
5. Wybierz nową definicję na kafelku. Dodanie kolejnego modelu nie wymaga modyfikacji skryptu RestaurantTile. Zmiana definicji lub zależnego prefabu aktualizuje podgląd.

## Kamera

Wygląd bazuje na `LobbyCamera.prefab`: perspektywa, FOV 25°, nachylenie 45°, ten sam kolor tła, ustawienia URP i komponent LobbyCameraRendering. Kopia w Burger ma CinemachineBrain zamiast LobbyCameraFraming, aby tylko jeden system sterował pozycją.

W lobby i trzech restauracjach kamera wyjściowa ma włączone **Rendering > Post Processing**. Obiekt **Restaurant Post Processing** w każdej z tych scen używa wspólnego profilu `Assets/Project/Settings/RestaurantLook.asset`. Wybierz profil w oknie **Project**, aby dostroić ekspozycję, kontrast, nasycenie, balans bieli, winietę lub Bloom dla wszystkich czterech scen. Bloom działa w ćwierćrozdzielczości z maksymalnie trzema iteracjami. W oknie **Game** oczekuj cieplejszych kolorów, łagodnej poświaty jasnych powierzchni i subtelnie ciemniejszych brzegów kadru.

Zaznacz **Restaurant Cinemachine Camera > Restaurant Camera Rig**:

- **Room**: siatka wyznaczająca pełną przestrzeń restauracji, łącznie z wysokością i wystającymi rendererami scenerii.
- **Output Camera**: Main Camera z CinemachineBrain.
- **Field Of View**: domyślnie `25` stopni, jak w lobby.
- **Pitch**: domyślnie `45` stopni; screen-up wskazuje +Z, screen-right +X.
- **Follow Strength**: `0.15`, udział przesunięcia średniej pozycji wszystkich aktywnych znaczników graczy w tej scenie.
- **Maximum Offset**: X `0.6`, Y `0.4` m; drugie pole oznacza światową oś Z. Ogranicza ruch od środka restauracji.
- **Smooth Time**: `0.8` s, czas łagodzenia reakcji.
- **Framing Padding**: `0.25` m dodatkowej przestrzeni dookoła restauracji.
- **Extra Distance**: `0` m. Dodatnia wartość oddala kamerę; nie pozwala przybliżyć jej poniżej bezpiecznej odległości.
- **Minimum Distance**: `20` m, najmniejsza odległość od punktu kadrowania. Mała mapa nie przybliży kamery bardziej niż ten limit. Większa mapa automatycznie odsuwa kamerę dalej; nie ma limitu blokującego kadrowanie rozrastającej się restauracji.
- **Bounds Refresh Interval**: `0.25` s, odstęp pomiędzy automatycznymi kontrolami rozmiaru planszy podczas Play Mode. W edytorze aktualizacja następuje od razu po zmianie scenerii.

Kamera dopasowuje kadr do granic poszczególnych kafelków, ścian i wyposażenia. Dzięki temu wcięcia w kształcie planszy nie powiększają wymaganego kadru. Środek obrazu dopasowuje się w pionie, z zapasem przy dolnej krawędzi na zegar. Zmiana proporcji ekranu ponownie oblicza kadr. Odległość uwzględnia cały dopuszczony zakres podążania za graczami, więc ich ruch nie powoduje zmian przybliżenia.

Dodawanie i przesuwanie kafelków odświeża granice planszy. Po zmniejszeniu kuchni kamera wraca bliżej z zachowaniem **Minimum Distance**. `RefreshRoomBounds()` wymusza odczyt granic z kodu. Podczas gry kamera ponownie zbiera granice sceny w odstępach wyznaczonych przez **Bounds Refresh Interval**.

## Sprawdzenia

**Tools > Kucharze > Level Building > Validate Saved Burger Example** sprawdza zapisaną scenę przykładu, liczbę pól, wymiary podłóg, stykanie się krawędzi, ściany, brakujące skrypty i referencje kamery. Nie zastępuje sprawdzenia Play Mode ani wyglądu.

`RestaurantLevelValidation.RunBatch` uruchamia dodatkowe testy edycji w osobnym procesie Unity, na tymczasowej kopii sceny. `RestaurantLevelSmokeProbe` uruchamia się wyłącznie po przekazaniu `-kucharze-level-probe`; nie jest zwykłym elementem sceny ani aktywną funkcją gry. Wyniki faktycznie wykonanych kontroli oraz ograniczenia są w [historii walidacji](../Movement/Validation.md).
