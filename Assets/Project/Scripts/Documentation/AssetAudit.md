# Audyt użycia i porządki — 2026-12-13

Porządki wykonano na wyraźne polecenie usunięcia nieużywanych scen, testów i pozostałości. Używane placeholdery, dokumentacja, osobiste pliki w Assets, katalog dostaw i narzędzia bieżącej edycji zostały zachowane.

| Zakres usunięcia | Liczba |
|---|---:|
| Sceny poza produkcyjną listą | 18 |
| Skrypty testów, przykładów i jednorazowych generatorów | 135 |
| Inne osierocone assety | 35 |
| Razem assety, bez odpowiadających .meta | 188 |

## Co zostało i dlaczego

Zachowano pięć scen z listy buildu, dziewięć wariantów, zasoby osiągalne przez ich zależności, ustawienia platform/rendererów, Resources i StreamingAssets, funkcjonalny kod runtime oraz potrzebne Inspectory i ich zależności. Osobno sprawdzono dynamiczną domyślną listę Netcode, include HLSL i style USS. Lista Netcode została odchudzona z dwóch graczy testowych do produkcyjnych LobbyPlayer i LobbySession. Tymczasowy lokalny gracz z burgerlevels został usunięty. Nie usuwano bibliotek Unity/ThirdParty na podstawie niepełnych założeń o ich wewnętrznych zależnościach.

Pozostawione placeholdery są używane m.in. przez dania, salę gości, kafelki, ściany, lobby i ekrany wyników. Zachowane narzędzia edycji zapewniają live preview, kopiowanie kafelków, Undo/Redo i konfigurację adapterów online po przebudowie scenerii. To nie są testy.

## Usunięte sceny

- `Assets/Project/Placeholders/Scenes/Development/GameOverScreen.unity`
- `Assets/Project/Placeholders/Scenes/Development/Kuba.unity`
- `Assets/Project/Placeholders/Scenes/Development/LoadingScreen.unity`
- `Assets/Project/Placeholders/Scenes/Development/VictoryScreen.unity`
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

## Usunięte zasoby poza kodem i scenami

- `Assets/Project/Gameplay/LevelBuilding/Definitions/Counter.asset`
- `Assets/Project/Gameplay/LevelBuilding/Definitions/Sink.asset`
- `Assets/Project/Gameplay/LevelBuilding/Definitions/Stove.asset`
- `Assets/Project/Gameplay/LevelBuilding/Prefabs/Counter.prefab`
- `Assets/Project/Gameplay/LevelBuilding/Prefabs/Sink.prefab`
- `Assets/Project/Gameplay/LevelBuilding/Prefabs/Stove.prefab`
- `Assets/Project/Gameplay/Prefabs/Cameras/Camera.prefab`
- `Assets/Project/Gameplay/Prefabs/Characters/Player.prefab`
- `Assets/Project/Gameplay/Prefabs/Networking/Development/InteractionPlayer.prefab`
- `Assets/Project/Gameplay/Prefabs/Networking/Development/OnlinePlayer.prefab`
- `Assets/Project/Gameplay/Restaurant/Definitions/DiningTable.asset`
- `Assets/Project/Gameplay/Restaurant/Kebab/Definitions/KebabDiningTable.asset`
- `Assets/Project/Gameplay/Restaurant/Pizza/Definitions/ChocolateFinishing.asset`
- `Assets/Project/Gameplay/Restaurant/Pizza/Definitions/PizzaDiningTable.asset`
- `Assets/Project/Gameplay/UI/HUD/Panels/Player2_Background.png`
- `Assets/Project/Gameplay/UI/HUD/Panels/Player3_Background.png`
- `Assets/Project/Gameplay/UI/PauseMenu/Buttons/end-session-button.png`
- `Assets/Project/Gameplay/UI/PauseMenu/Buttons/options-button.png`
- `Assets/Project/Gameplay/UI/PauseMenu/Buttons/recipes-button.png`
- `Assets/Project/Placeholders/Lobby/Materials/Furnishings/Clay.mat`
- `Assets/Project/Placeholders/Lobby/Materials/Furnishings/Leaves.mat`
- `Assets/Project/Placeholders/Networking/Legacy/OnlineNetworkPrefabs.asset`
- `Assets/Project/Placeholders/Networking/Restaurant/InteractionNetworkPrefabs.asset`
- `Assets/Project/Placeholders/ReferenceCaptures/NicknameSetup.result`
- `Assets/Project/Placeholders/ReferenceCaptures/NicknameSetup.result.png`
- `Assets/Project/Placeholders/Restaurant/Kebab/Prefabs/KebabDiningTable.prefab`
- `Assets/Project/Placeholders/Restaurant/Pizza/Prefabs/PizzaDiningTable.prefab`
- `Assets/Project/Placeholders/Restaurant/Shared/Prefabs/DiningTable.prefab`
- `Assets/Project/Scripts/Player/Tests/EditMode/PlayerMovementSystem3D.Tests.EditMode.asmdef`
- `Assets/Project/Shared/Characters/Animations/Clips/rig_idle.anim`
- `Assets/Project/Shared/Characters/Animations/Clips/rig_interact.anim`
- `Assets/Project/Shared/Characters/Animations/Clips/rig_run .anim`
- `Assets/Project/Shared/Characters/Animations/Clips/rig_t pose.anim`
- `Assets/Project/Shared/Characters/Animations/Clips/rig_throw.anim`
- `Assets/Project/Shared/Characters/Models/Player.fbx`

## Kod testowy i generatory

- `Assets/Project/Scripts/Editor/ProjectStructure`: 8 skryptów.
- `Assets/Project/Scripts/LevelBuilding/Development`: 3 skryptów.
- `Assets/Project/Scripts/LevelBuilding/Editor`: 2 skryptów.
- `Assets/Project/Scripts/Networking/Editor/Lobby`: 8 skryptów.
- `Assets/Project/Scripts/Networking/Editor/Online`: 5 skryptów.
- `Assets/Project/Scripts/Networking/Tests`: 4 skryptów.
- `Assets/Project/Scripts/Player/Tests/EditMode`: 5 skryptów.
- `Assets/Project/Scripts/Restaurant/Development`: 1 skryptów.
- `Assets/Project/Scripts/Restaurant/Editor`: 38 skryptów.
- `Assets/Project/Scripts/Restaurant/Tests`: 34 skryptów.
- `Assets/Project/Scripts/UI/HUD/Editor`: 12 skryptów.
- `Assets/Project/Scripts/UI/HUD/Tests`: 2 skryptów.
- `Assets/Project/Scripts/UI/MainMenu/Editor`: 10 skryptów.
- `Assets/Project/Scripts/UI/MainMenu/Tests`: 3 skryptów.

## Odzyskiwanie

Archiwum poza Assets: `F:/Unity/Kucharze-removed-development-2026-12-13.verified.zip`. Zawiera 188 usuniętych assetów i 188 odpowiadających plików .meta oraz manifest. Zgodność wszystkich kopii sprawdzono przez SHA-256 przed usuwaniem. Odtworzenie par plik/.meta przywraca ich tożsamość Unity. Archiwum jest materiałem odzyskiwania, nie zależnością projektu ani częścią buildu.

Pierwotne zbiorcze usuwanie zostało odrzucone przez automatyczną kontrolę ze względu na szeroki zakres i narzędzia edytora. Operację wykonano dopiero po utworzeniu i zweryfikowaniu pełnego archiwum oraz rozdzieleniu potrzebnych Inspectorów od dawnych generatorów. Rzeczywiste sprawdzenia opisuje [Validation.md](Movement/Validation.md).

## Sprawdzenie przed buildem — 2026-12-14

- Scena podglądowa `Project/Scenes/Debug/Szymon/Szymon.unity` wróciła po poprzednich porządkach. Usunięto ją ponownie po sprawdzeniu listy buildu i odwołań do jej nowego GUID. W projekcie pozostało pięć scen produkcyjnych.
- Usunięto tekstury `LowPollyBunCasket_DefaultMaterial_MaskMap.png` i `LowPollyBunCasket_DefaultMaterial_Normal.png` z folderu tekstur burgera. Materiały i importery FBX nie odwoływały się do tych plików. Zachowano mapę koloru koszyka, materiały przypisywane przez importery, osobny model polewy matcha i cały katalog `Placeholders`.
- Usunięto wpis globalnych akcji Input System wskazujący nieistniejący asset. Sceny i prefab gracza korzystają z odrębnych przypisań. Profile Windows i Android nadal współdzielą kolejność pięciu scen.
- Dwa RPC ekranu wyników przeszły na aktualny zapis `RpcInvokePermission.Everyone`. Serwer nadal sprawdza nadawcę i stan rundy przed przyjęciem żądania.

## Placeholdery lobby — 2026-12-31

Usunięto `Project/Placeholders/Lobby/Prefabs/Architecture.prefab` i 19 materiałów dawnej geometrii, umeblowania oraz kolorów pokojów. Usunięto odpowiadające pliki `.meta` i dwa opróżnione katalogi. Materiał `WallCap.mat` obsługuje prefaby ścian restauracji, `LobbyCode.mat` ma odwołania w HUD-ach scen, a zasoby postaci są używane przez `LobbyPlayer` i `GuestModel`.
