# Mapa projektu

Stan po organizacji 2026-12-05. Zasoby przeniesiono przez Unity AssetDatabase, zachowując GUID-y i ustawienia importerów. Pliki zespołu oraz zewnętrzne pakiety zachowują własność i dotychczasowe przeznaczenie.

```text
Assets/
  Project/
    MainMenu/                  # Dostarczona grafika UI i dźwięki menu
    Lobby/Prefabs/             # Działające postacie, kamera, połączenie i sesja
    Gameplay/
      LevelBuilding/Definitions/
      Restaurant/              # Definicje przedmiotów, przepisów, stacji i animacje
        BurgerRestaurant/      # Podłogi, ściana i konfiguracja trzyminutowej obsługi
        Pizza/Definitions/
        Kebab/Definitions/
      Prefabs/                 # Wspólny Player i kamera rozgrywki
      UI/                      # Dostarczone grafiki HUD i menu pauzy
    Models/Environment/        # Dostarczone modele restauracji; Materials/ — materiały URP
    textures/                  # Tekstury dostarczonych modeli, zachowane ścieżki zespołu
    Shared/
      Characters/              # Model Player zespołu, klipy rig_*, kontroler
      UI/                      # Fonty, Shaders i Materials
      Networking/              # Wspólna lista prefabów Netcode
    Placeholders/
      LevelBuilding/Prefabs/   # Zastępcze podłogi, ściany, modele wyposażenia
      Restaurant/
        BurgerRestaurant/      # Podłogi, ściana, stolik obsługi i gość kolejki
        Shared/Prefabs/        # Wspólne modele jedzenia, blatów, zlewu i gości
        Pizza/Prefabs/
        Kebab/Prefabs/
        Materials/
      Lobby/                   # Materiały i siatki zastępcze, Prefabs/Architecture
      Networking/
        Restaurant/            # InteractionPlayer i lista prefabów testowych
        Legacy/                # Starszy OnlinePlayer i jego lista
      Scenes/
        Restaurant/            # Burger.unity, BurgerRestaurant.unity, Pizza.unity, Kebab.unity
        Networking/            # Przykłady online i wcześniejsze testy
        Development/           # Kuba.unity, obecny szablon poziomu w buildzie
      ReferenceCaptures/       # Zachowane wcześniejsze zrzuty/referencje
    Scenes/Debug/
      Kuba/                    # Main Menu.unity i Lobby.unity
      Ada/, Mati/, Szymon/      # Niezmienione sceny współpracowników
    Settings/BuildProfiles/    # Windows i Android
    Tutaj wstawic prosze/      # Zachowane miejsce dostaw zespołu
    Scripts/                   # Kod runtime, Editor, testy i Documentation
  ThirdParty/                  # Zewnętrzni autorzy
  Unity/                       # Oficjalne zasoby, TMP i ustawienia renderowania
```

Placeholder oznacza tymczasowy model, materiał albo scenę testową, nie niedokończony system. Definicje przepisów, kod, kontrolery i dostarczone modele zespołu pozostają przy swoich systemach. Nie przenosimy całego funkcjonalnego lobby tylko dlatego, że zawiera tymczasowe ściany: jego prosta zabudowa jest osobnym prefabem `Placeholders/Lobby/Prefabs/Architecture.prefab`.

## Otwieranie i budowanie poziomów

1. W oknie **Project** otwórz **Assets > Project > Placeholders > Scenes > Restaurant**. Wybierz **Burger**, **Pizza** albo **Kebab**, następnie **Play**. Są to oddzielne przykłady autorskie; samo przeniesienie nie integruje ich z lobby.
2. Kolejny szkic poziomu utwórz przez **File > Save As…** pod nową nazwą w tym samym folderze. Konfiguracje kafelków wybierasz z `Gameplay/LevelBuilding/Definitions` i `Gameplay/Restaurant/.../Definitions`; ich prefaby wizualne znajdują się w Placeholders.
3. W **File > Build Profiles > Open Scene List** normalna wspólna lista nadal ma kolejność **Main Menu**, **Lobby**, **Kuba**. Kuba znajduje się teraz w `Placeholders/Scenes/Development`; dziewięć istniejących pól wyboru lobby zachowuje odwołanie do tego szablonu. Warianty restauracji i ich integracja pozostają późniejszym etapem.
4. Zapisuj scenę przez **File > Save**. Nie edytuj wnętrza generowanych grup kafelków; używaj ich Inspectora.

## Narzędzia utrzymania

- **Tools > Kucharze > Project > Validate Folder Layout** sprawdza aktualny układ, wejścia scen i podstawowe referencje.
- **Tools > Kucharze > Project > Audit Asset Usage** odtwarza [AssetAudit.md](AssetAudit.md): zależności scen, aktywnego buildu, Resources, ustawień renderowania oraz wykrytych konsumentów w assetach i ścieżkach kodu.
- **Tools > Kucharze > Project > Organize Placeholders** jest migracją istniejących starszych lokalizacji. Przed uruchomieniem zapisz sceny i prefaby, wyjdź z Play Mode. Zakończona migracja jest pomijana przy ponownym uruchomieniu; kolidujące cele nie są nadpisywane. Nie trzeba uruchamiać jej przy każdym otwarciu projektu.
- Generatory korzystają ze wspólnych stałych w `Scripts/Editor/ProjectStructure/ProjectAssetPaths.cs`. Przy zmianie ścieżek aktualizuj też tekstowe odwołania, listę scen i dokumentację. Przenoś assety razem z `.meta` przez Unity.
- Żądania i raporty technicznych testów trafiają do systemowego `%TEMP%`, zamiast zaśmiecać folder skryptów.

Audyt jest wykazem zależności, nie automatycznym dowodem zbędności. Profile buildu, źródłowe animacje, paleta materiałów oraz definicje dawnych generatorów mogą nie mieć konsumenta w scenie. Nie usunięto ich. Zachowane starsze definicje pizzy służą zgodności zapisanych konfiguracji. Szczegóły w raporcie; wykonane testy w [Movement/Validation.md](Movement/Validation.md).

## Android

Celem pozostają zwykłe telefony Android w orientacji Landscape Left/Right, bez AR/VR. Wcześniej usunięto pakiety i pozostałe ustawienia Android XR; nie przywracamy ich dla samego układu folderów. Build profile `Project/Settings/BuildProfiles/Android.asset`, Android Build Support i Device Simulator zachowują swoje przeznaczenie. Nie edytujemy PackageCache. Walidacja Windows ani testy lokalne nie oznaczają sprawdzenia urządzenia Android lub Relay.
