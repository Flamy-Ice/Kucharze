# Mapa projektu

Stan po porządkach 2026-12-13. Projekt zawiera pięć scen produkcyjnych, wspólnych dla Windows i Androida:

| Kolejność | Scena | Rola |
|---|---|---|
| 1 | `Project/Scenes/Debug/Kuba/Main Menu.unity` | Wejście do gry, Host/Join, ustawienia |
| 2 | `Project/Scenes/Debug/Kuba/Lobby.unity` | Party online i wybór jednego z dziewięciu wariantów |
| 3 | `Project/Scenes/Levels/burgerlevels.unity` | Restauracja burgerowa |
| 4 | `Project/Scenes/Levels/pizzalevels.unity` | Restauracja z pizzą |
| 5 | `Project/Scenes/Levels/kebablevels.unity` | Restauracja z kebabem |

W każdej restauracji kafelki z wyposażeniem **Guest Canopy** i **Guest Entrance** wyznaczają na wykafelkowanej werandzie początek kolejki i drzwi. Zadaszenie przykrywa pole z wyposażeniem i sąsiednie pole w poprzek kierunku otwarcia. Definicje są w `Project/Gameplay/LevelBuilding/Definitions`, a model zadaszenia w `Project/Placeholders/Restaurant`. Wspólny model gościa znajduje się w `Project/Gameplay/Restaurant/GuestModel.prefab`.

Każda restauracja obsługuje profile 3/4/5 minut z `Project/Gameplay/Restaurant/Levels`. Nie ma scen testowych ani lokalnych graczy zapisanych w poziomach. Graczy tworzy online prefab `Project/Lobby/Prefabs/Characters/LobbyPlayer.prefab`; domyślna lista Netcode ma tylko LobbyPlayer i LobbySession. Host może czekać sam w lobby; poziom wymaga 2–4 graczy.

## Zasoby

- `Project/Lobby/Prefabs`: produkcyjne postacie, kamera i konfiguracja sesji/połączenia.
- `Project/Lobby/Art`: model `F_Lobby_01.fbx`, materiały i tekstury używane w produkcyjnym Lobby oraz podglądzie zespołu w `Project/Scenes/Debug/Szymon.unity`. `LevelPadSelected.mat` nadaje jasnozielony kolor wnętrzu wybranego pola i zajętym obręczom `ReadySpotRing.asset`.
- `Project/Gameplay/LevelBuilding`: używane definicje kafelków, podłóg, ścian i wyposażenia.
- `Project/Gameplay/Restaurant`: przepisy, składniki, stacje, animacje interakcji i profile obsługi; dostarczone modele mają tu funkcjonalne prefaby.
- `Project/Gameplay/UI`, `Project/MainMenu`: dostarczone grafiki HUD/menu oraz dźwięki.
- `Project/MainMenu/Audio`: muzyka i klipy przycisków menu głównego. `Project/Gameplay/UI/Audio`: otwieranie menu gry. `Project/Lobby/Audio`: sygnały połączenia i startu poziomu.
- `Project/Scripts/Player/Audio/Clips`: kroki, dash i uderzenie dasha w prefabie LobbyPlayer. `Project/Gameplay/Restaurant/Audio`: dźwięki stanowisk pracy.
- `Project/Models/Environment`, `Project/Models/Food/Burger`, `Project/textures`, `Project/Shared/Characters`: używane modele, tekstury, materiały i animacje zespołu. Dostawa kosza, krzesła, pompy, talerzy i materiałów ścian znajduje się w `Project/Models/Environment/Szymon`.
- `Project/Shared/UI`: fonty, materiały i shadery, w tym źródło rozmycia menu.
- `Project/Shared/Networking/DefaultNetworkPrefabs.asset`: produkcyjna lista prefabów wykrywana również przez ustawienia Netcode.
- `Project/Placeholders`: nadal używane tymczasowe jedzenie, podłogi, geometrię ścian, elementy lobby i oprawa UI. `UI/Results/Prefabs` zawiera GameOverScreen i VictoryScreen; usunięto ich osobne sceny podglądu, ale nie prefaby używane przez grę.
- `Project/Settings/BuildProfiles`: Windows i Android ze wspólną listą pięciu scen.
- `Project/Tutaj wstawic prosze`: zachowane miejsce dostaw zespołu.
- `Unity`, `ThirdParty`: zasoby silnika, TMP, renderowanie i biblioteki dostawców; nie usuwano ich na podstawie samego braku użycia w scenie.

Osobiste pliki w głównym Assets i dokumentacja pozostają na miejscu. Zestawienie usuniętych rzeczy i sposób kwalifikacji są w [AssetAudit.md](AssetAudit.md).

## Kod i edycja

Kod runtime pozostaje w `Project/Scripts`, w folderach Player, Restaurant, LevelBuilding, Camera, UI, Networking i Economy. Namespace ModularMovement oraz tożsamości asmdef/asmref zostały zachowane. Usunięto dawne testy, jawne probe uruchamiane argumentami, lokalne kontrolery przykładów, podglądy i jednorazowe generatory scen/assetów. Zachowano potrzebne Inspectory i ich pomocniczy kod, w tym walidację konfiguracji animacji i style edytora audio.

Kafelki nadal mają live preview, przyciąganie, kopiowanie w wybrane miejsce, obrót i Undo/Redo. `RestaurantLevelAuthoring` zapisuje scenerię, a `RestaurantOnlineAuthoring` przywraca adaptery sieciowe na przebudowanym wyposażeniu gotowych poziomów. Te pliki są narzędziami produkcyjnej edycji, a nie testami.

1. Otwórz wybraną scenę z `Scenes/Levels` i edytuj istniejący RestaurantGrid oraz kafelki w Inspectorze.
2. Zmieniaj długość i tempo przez odpowiedni profil w `Gameplay/Restaurant/Levels`.
3. UI edytuj w zapisanych scenach i używanych prefabach. Dawne polecenia Tools do odtwarzania przykładów/podglądów nie istnieją.
4. Zapisz scenę. W **File > Build Profiles > Open Scene List** sprawdź pięć pozycji z tabeli, z Main Menu jako pierwszą.
5. Naciśnij **Play** w otwartej scenie restauracji, aby sprawdzić kuchnię jednym testowym kucharzem. Rozgrywkę online uruchamiaj przez Main Menu i lobby na dwóch instancjach.

Dokumentacja komponentów opisuje ich kontrakty. Dawne polecenia generatorów/testów we wcześniejszych opisach są historyczne; bieżący sposób pracy określa ta mapa. Wyniki wykonanych sprawdzeń i ograniczenia są w [Movement/Validation.md](Movement/Validation.md).
