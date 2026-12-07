# Audyt wykorzystania assetów

Raport z AssetDatabase, wszystkich scen Project i aktywnej listy buildu. Brak referencji nie oznacza zgody na usunięcie: narzędzia mogą tworzyć ścieżki z nazw, a biblioteka kafelków służy przyszłym poziomom. Kod, testy, dokumentacja i sceny autorskie są zachowane. Prywatne pliki są wykluczone.

| Zakres | Liczba |
|---|---:|
| Wszystkie zasoby Project objęte audytem | 708 |
| Zależności aktywnych scen, ustawień renderowania i Resources w Project | 153 |
| Zasoby używane przez którąkolwiek scenę Project | 462 |
| Kandydaci bez wykrytego konsumenta | 19 |

## Zasoby oficjalne i zewnętrzne

Kontrola obejmuje też konsumentów w Unity i ThirdParty. Poniższe liczby dotyczą plików, bez folderów. Brak użycia przez sceny nie oznacza zbędności: Resources i biblioteki pakietów mają własne sposoby ładowania. Zasobów dostawców nie przenoszono ani nie usuwano.

| Folder | Pliki | Zależności bieżących scen Project | Zależności aktywnego buildu/renderowania |
|---|---:|---:|---:|
| `Assets/Unity/` | 44 | 5 | 7 |
| `Assets/ThirdParty/` | 0 | 0 | 0 |

## Aktywne sceny buildu

- `Assets/Project/Scenes/Debug/Kuba/Main Menu.unity`
- `Assets/Project/Scenes/Debug/Kuba/Lobby.unity`
- `Assets/Project/Placeholders/Scenes/Development/Kuba.unity`

## Kandydaci do ręcznego przeglądu

Poniższych plików nie usunięto. Ustawienia platformy, importowane źródła, fonty, materiały i wzorce generatorów mogą być potrzebne mimo braku bezpośredniego konsumenta.

- `Assets/Project/Gameplay/LevelBuilding/Definitions/Counter.asset`
- `Assets/Project/Gameplay/LevelBuilding/Definitions/Sink.asset`
- `Assets/Project/Gameplay/LevelBuilding/Definitions/Stove.asset`
- `Assets/Project/Gameplay/Restaurant/Pizza/Definitions/CheeseCounter.asset`
- `Assets/Project/Gameplay/Restaurant/Pizza/Definitions/ChocolateShakingCounter.asset`
- `Assets/Project/Gameplay/Restaurant/Pizza/Definitions/ChocolateSpreading.asset`
- `Assets/Project/Gameplay/Restaurant/Pizza/Definitions/ChocolateSupply.asset`
- `Assets/Project/Gameplay/Restaurant/Pizza/Definitions/SauceCounter.asset`
- `Assets/Project/Gameplay/Restaurant/Pizza/Definitions/TomatoCounter.asset`
- `Assets/Project/Placeholders/Lobby/Materials/Architecture/PlankA.mat`
- `Assets/Project/Placeholders/Lobby/Materials/Architecture/PlankB.mat`
- `Assets/Project/Placeholders/Lobby/Materials/Architecture/PlankC.mat`
- `Assets/Project/Placeholders/Lobby/Materials/Furnishings/Clay.mat`
- `Assets/Project/Placeholders/Lobby/Materials/Furnishings/Leaves.mat`
- `Assets/Project/Settings/BuildProfiles/Android.asset`
- `Assets/Project/Settings/BuildProfiles/Windows.asset`
- `Assets/Project/Shared/Characters/Animations/Clips/rig_idle.anim`
- `Assets/Project/Shared/Characters/Animations/Clips/rig_run .anim`
- `Assets/Project/Shared/Characters/Animations/Clips/rig_t pose.anim`

## Sceny autorskie i testowe

- `Assets/Project/Placeholders/Scenes/Networking/KebabInteractionOnline.unity`
- `Assets/Project/Placeholders/Scenes/Networking/Kuba.unity`
- `Assets/Project/Placeholders/Scenes/Networking/OnlineTest.unity`
- `Assets/Project/Placeholders/Scenes/Networking/PizzaInteractionOnline.unity`
- `Assets/Project/Placeholders/Scenes/Networking/RestaurantInteractionOnline.unity`
- `Assets/Project/Placeholders/Scenes/Restaurant/Burger.unity`
- `Assets/Project/Placeholders/Scenes/Restaurant/Kebab.unity`
- `Assets/Project/Placeholders/Scenes/Restaurant/Pizza.unity`
- `Assets/Project/Scenes/Debug/Ada/Ada.unity`
- `Assets/Project/Scenes/Debug/Ada/Ada2.unity`
- `Assets/Project/Scenes/Debug/Mati/Gameplay 1.unity`
- `Assets/Project/Scenes/Debug/Mati/Kuba 1.unity`
- `Assets/Project/Scenes/Debug/Mati/Mati.unity`
- `Assets/Project/Scenes/Debug/Szymon/Szymon.unity`

## Biblioteka poza bieżącymi scenami

Zasoby mające konsumenta w assetach lub jawną ścieżkę narzędzia, lecz niewykorzystane przez bieżące sceny; zachowane do edycji, testów i zgodności.

- `Assets/Project/Gameplay/Restaurant/Pizza/Definitions/ChocolateShaking.asset` — konsument: `Assets/Project/Placeholders/Restaurant/Pizza/Prefabs/ChocolateShakingCounter.prefab`
- `Assets/Project/Placeholders/LevelBuilding/Prefabs/Counter.prefab` — konsument: `Assets/Project/Gameplay/LevelBuilding/Definitions/Counter.asset`
- `Assets/Project/Placeholders/LevelBuilding/Prefabs/Sink.prefab` — konsument: `Assets/Project/Gameplay/LevelBuilding/Definitions/Sink.asset`
- `Assets/Project/Placeholders/LevelBuilding/Prefabs/Stove.prefab` — konsument: `Assets/Project/Gameplay/LevelBuilding/Definitions/Stove.asset`
- `Assets/Project/Placeholders/ReferenceCaptures/NicknameSetup.result` — jawna ścieżka w narzędziu
- `Assets/Project/Placeholders/ReferenceCaptures/NicknameSetup.result.png` — jawna ścieżka w narzędziu
- `Assets/Project/Placeholders/Restaurant/Pizza/Prefabs/CheeseCounter.prefab` — konsument: `Assets/Project/Gameplay/Restaurant/Pizza/Definitions/CheeseCounter.asset`
- `Assets/Project/Placeholders/Restaurant/Pizza/Prefabs/ChocolateShakingCounter.prefab` — konsument: `Assets/Project/Gameplay/Restaurant/Pizza/Definitions/ChocolateShakingCounter.asset`
- `Assets/Project/Placeholders/Restaurant/Pizza/Prefabs/ChocolateSupply.prefab` — konsument: `Assets/Project/Gameplay/Restaurant/Pizza/Definitions/ChocolateSupply.asset`
- `Assets/Project/Placeholders/Restaurant/Pizza/Prefabs/SauceCounter.prefab` — konsument: `Assets/Project/Gameplay/Restaurant/Pizza/Definitions/SauceCounter.asset`
- `Assets/Project/Placeholders/Restaurant/Pizza/Prefabs/TomatoCounter.prefab` — konsument: `Assets/Project/Gameplay/Restaurant/Pizza/Definitions/TomatoCounter.asset`
- `Assets/Project/Shared/Characters/Animations/Clips/rig_interact.anim` — jawna ścieżka w narzędziu
- `Assets/Project/Shared/Characters/Animations/Clips/rig_throw.anim` — jawna ścieżka w narzędziu
- `Assets/Project/Shared/Networking/DefaultNetworkPrefabs.asset` — jawna ścieżka w narzędziu
- `Assets/Project/Shared/UI/Materials/MenuGaussianBlur.mat` — konsument: `Assets/Unity/Settings/PC_Renderer.asset`
