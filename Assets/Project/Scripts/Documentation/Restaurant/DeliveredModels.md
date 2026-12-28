# Dostarczone modele restauracji

## Dostawa Szymona — 2026-12-28

| Asset | Zastosowanie |
|---|---|
| F_Bin_01 / M_Bin_01 | 3 kosze w Burgerze, po 1 w Pizzy i Kebabie |
| F_Chair_02 / M_Chair_01 | 4 krzesła przy stolikach w Burgerze, po 3 w Pizzy i Kebabie |
| F_MatchaPump_03 / M_MatchaPump_01 | 2 pompy na blatach MatchaStation w Burgerze, z wylotami nad istniejącymi punktami odkładania |
| F_Plate_01 / M_Plate_01 | Czyste talerze na stojakach i pod daniami we wszystkich trzech restauracjach |
| F_DirtyPlate_01 / M_DirtyPlate_01 | Brudny talerz po jedzeniu lub wyrzuceniu posiłku, także podczas noszenia i mycia |
| M_WallsKitchen_01 / M_WallsDining_01 | Lica ścian kuchni oraz sali, werandy i przegrody we wszystkich trzech restauracjach |

Modele, materiały i tekstury przeniesiono z dostawy do `Project/Models/Environment/Szymon` z zachowaniem GUID-ów. Prefaby talerzy, stojaków, kosza i matchy są w odpowiednich folderach `Project/Gameplay/Restaurant`. Talerze korzystają z odrębnych materiałów grafika, a mapy metaliczności i gładkości importują się liniowo. Scena Szymon pozostaje podglądem dostawy.

Prefab stołu zachowuje punkt siedzenia i dotychczasowe collidery, a pompa korzysta z istniejącego strumienia. Wymiary kolizji ścian i ich górne listwy są zachowane. Kafelki sali i werandy wskazują warianty DiningHighWall, DiningSideWall i DiningLowWall w Inspectorze. Rozmiary i ustawienia prefabów opisuje [budowanie restauracji](../LevelBuilding/README.md).

## Jedzenie w burgerowni — 2026-12-14

Definicje jedzenia w `burgerlevels` korzystają z nowych FBX w wariantach z talerzem i bez talerza.

| Model źródłowy | Zastosowanie |
|---|---|
| F_Bun_01 | Bułka |
| F_RawMeat_01, F_GoodMeat_01, F_burntMeat_01 | Surowe, usmażone i spalone mięso |
| F_RegularBurger_01 | Gotowy burger |
| F_MatchaBurger_01 | Gotowy burger matcha ze zintegrowaną siatką polewy |
| F_MatchaTopping_01 | Osobny model tej samej polewy, dostępny jako asset |

W prefabach jedzenia obiekt **Delivered Model** skaluje i centruje FBX względem dotychczasowego punktu odkładania. Trzy zestawy z samym mięsem na talerzu używają tych samych prefabów mięsa co wersje bez talerza. Polewa korzysta z istniejącego zielonego materiału Matcha. Tekstury normalnych dla trzech rodzajów mięsa importują się jako Normal Map. Usunięto zastąpione bryły jedzenia. Talerze i dzbanek matchy zachowują dotychczasowe modele, a definicje i przepisy dotychczasowe odwołania. Sześć prefabów bez talerzy znajduje się w `Project/Gameplay/Restaurant/Shared/Prefabs`. Prefaby z talerzami są w `Project/Placeholders/Restaurant/Shared/Prefabs`. FBX, materiały i tekstury z dostawy są w `Project/Models/Food/Burger`.

Po sprawdzeniu odwołań usunięto cztery materiały zastępcze z `Placeholders/Restaurant/Materials`: Bread, RawMeat, CookedMeat i BurntMeat.

Luźna bułka, mięso i burgery mają dolną krawędź 0,025 m pod punktem odkładania, tak jak spody talerzy. Jedzenie na talerzu styka się z jego środkiem na wysokości +0,04 m względem tego punktu. W burgerowni `Item Offset Y` wynosi 1,15 m dla blatu i matchy, 1,2354 m dla palników oraz 1,1438 m dla stolika gości. Punkt noszenia na wspólnym prefabie kucharza jest dopasowany do pozy dłoni. [Konfiguracja punktu noszenia](Carrying.md).

## Aktualne foldery prefabów — 2026-12-11

Prefaby, których wszystkie widoczne siatki pochodzą z dostarczonych modeli, są poza Placeholders. Niewidoczne bryły kolizji oraz funkcjonalne wskaźniki UI nie są brakującymi modelami.

| Folder pod Assets/Project | Przeniesione prefaby |
|---|---|
| Gameplay/LevelBuilding/Prefabs | Counter, Sink, Stove |
| Gameplay/Restaurant/Shared/Prefabs | BunSupply, CookingStove, InteractionCounter, MeatFridge, WashingSink |
| Gameplay/Restaurant/Pizza/Prefabs | ChocolateCounter, DoughSupply, PizzaCounter, PizzaOven, PizzaSink |
| Gameplay/Restaurant/Kebab/Prefabs | KebabChocolateStation, KebabCounter, KebabSink, KebabWarmer, MagicCauldron |
| Gameplay/Prefabs/Networking/Development | InteractionPlayer, OnlinePlayer — testowe prefaby z modelem postaci zespołu |

W Placeholders pozostają prefaby mieszane: m.in. stoły z tymczasowymi krzesłami, stojaki z zastępczymi talerzami, matcha i stanowiska ze składnikami/rekwizytami bez dostarczonej grafiki. Modele źródłowe, ich materiały i tekstury zachowują dotychczasowe lokalizacje. Sceny testowe pozostają w Placeholders/Scenes.

`ProjectDeliveredPrefabOrganization.ApplyBatch` wykonuje kontrolowaną migrację przez AssetDatabase, zachowując GUID-y i zawartość prefabów. Generatory korzystają z `ProjectAssetPaths.PrefabPath` i przeszukują oba zbiory przez `PrefabFolders`, więc ponowne przygotowanie wyposażenia nie tworzy starych kopii w Placeholders. Starsze opisy dostaw poniżej dokumentują historyczny układ folderów.

Podmiana 2026-12-09 używa źródłowych FBX z `Assets/Project/Models/Environment` i tekstur z `Assets/Project/textures`. Zachowano ich GUID-y oraz lokalizacje; nie zmieniano sceny zespołu Szymon ani geometrii modeli.

| Model | Aktualne zastosowanie | Sceny |
|---|---|---|
| F_BunCasket_01 | Kosz z bułkami, obrócony o 90° na dotychczasowym stanowisku | Burger, BurgerRestaurant |
| F_Fridge_01 | Lodówka wydająca surowe mięso | Burger, BurgerRestaurant |
| F_Flour_01 | Samodzielny worek mąki na podłodze, źródło ciasta DoughSupply | Pizza |
| F_Table_01 | Drewniane stoły gości; stare krzesła i goście pozostają | Burger, BurgerRestaurant, Pizza, Kebab |
| F_toilet_01 | Samodzielne źródło przenośnej czekolady, bez blatu | Pizza — ChocolateCounter; Kebab — KebabChocolateStation |

Toaleta jest teraz IngredientSupply: pustymi rękami pobieramy czekoladę przyciskiem podnoszenia, a kolejne użycie z tą samą surową porcją oddaje ją do źródła. Nie odkładamy na niej dań. Na zwykłym blacie przygotowujemy czekoladę przez 0,5 s, łączymy ją z upieczoną pizzą (z talerzem lub bez) albo pełną tortillą, potem polewamy przez 0,5 s. Zachowana jest kolejność składników w obu kierunkach i tożsamość dania/talerza. ID 30 i 31 zostały ponownie użyte; nowy stan tortilli czekającej na polanie ma ID 55. Przy kebabie dalej następuje zwijanie i magiczny kocioł. Pikantny sos pozostaje dotychczasową stacją. Modele do lobby nie były tutaj podmieniane.

Usunięto stare blaty i dekoracje przy worku/toalecie oraz puste części starej lodówki. Audyt zależności scen, prefabów, ScriptableObjects, materiałów i animacji pozwolił usunąć pięć nieużywanych materiałów z Placeholders/Restaurant/Materials: Fridge, FridgeDoor, Handle, FlourSack, DiningTop. Nowe materiały o podobnych nazwach w Models/Environment/Materials pozostają używane. Nie usuwano modeli, krzeseł, sprzętu ani definicji, które mają nadal referencje.

## Materiały i dopasowanie

- Pięć nowych materiałów URP/Lit znajduje się w `Models/Environment/Materials`: BunBasket, Flour, Fridge, DiningTable i ChocolateToilet. BaseMap jest kolorem, Normal mapą normalnych, MaskMap dostarcza metallic R, occlusion G i smoothness A. Pięć tekstur Normal ma poprawiony typ importu na Normal Map; nie przebudowywano obrazów.
- Prefaby zachowują GUID-y, katalogi, harmonogramy i pulę talerzy. Toalety zmieniły typ z Preparation na IngredientSupply i nie mają już komponentu przygotowania ani własnej powierzchni odkładania. Warstwa **Delivered Model** zachowuje zagnieżdżony FBX i materiał.
- Skala i pivoty są dopasowane w prefabach, bez zmieniania importu FBX. Stół obrócono długą osią między krzesłami i dopasowano do dotychczasowej wysokości talerza. Lodówka ma front zgodny ze starym lokalnym kierunkiem −Z; w tylnych rzędach dwóch scen burgerowych ustawiono front do kuchni.
- Stare bryły stołów i korpus lodówki zachowano jako potrzebne niewidoczne collidery. Worek i toaleta mają własne proste BoxCollidery dopasowane do modelu, bez dawnych blatów. Nie dodano colliderów siatkowych.
- Wspólne prefaby mają historyczne ścieżki pod Placeholders; zawierają nadal m.in. tymczasowe krzesła i korpusy blatów. Dostarczona grafika pozostaje w Models i textures, a nowe materiały przy modelach. Nie przenoszono niezwiązanych assetów.

## Dostawa z 2026-12-10 — wspólny atlas

Nową dostawę znaleziono w `Assets/Tutaj Wstawic Prosze`, obok dotychczasowego pustego `Assets/Project/Tutaj wstawic prosze`. Pliki przeniesiono przez AssetDatabase do Models/Environment z zachowaniem i sprawdzeniem GUID-ów. Oba foldery dostaw pozostają na miejscu.

| Plik dostawy → obecny plik | Zastępuje | Poziomy |
|---|---|---|
| blat.fbx → Counter.fbx | Korpusy i powierzchnie robocze, także pod bułkami, talerzami, matchą i deskami | Burger, BurgerRestaurant, Pizza, Kebab |
| zlew.fbx → Sink.fbx | Zlewy do mycia naczyń | Wszystkie restauracje |
| kuchenka.fbx → GasStove.fbx | Kuchenki smażące mięso | Burger, BurgerRestaurant |
| oven.fbx → PizzaOven.fbx | Piec pizzy oraz ogrzewacz kebaba | Pizza, Kebab |
| cauldron.fbx → Cauldron.fbx | Magiczny kocioł, bez starego blatu i fioletowego walca | Kebab |
| crate.fbx → ProduceCrate.fbx | Podstawy źródeł pomidorów i sałatki; składniki nadal widać na skrzynce | Pizza, Kebab |

Atlas.png jest teraz RestaurantAtlas.png. Materiał Models/Environment/Materials/RestaurantAtlas.mat używa URP/Lit i jest przypisany także w importerach sześciu FBX. Drobny atlas ma Point filtering, Clamp i wyłączone mipmapy, aby zachować kolory palety bez przenikania sąsiednich pól. Nie zmieniano pikseli obrazu ani geometrii FBX.

Zachowano identyfikatory prefabów/definicji, receptury, źródła, procesy gotowania i pulę talerzy. Fronty nowych szafek i urządzeń przy zewnętrznych ścianach skierowano do wnętrza kuchni. Blaty mają wysokość zgodną z dotychczasowymi punktami odkładania. Zlew uwzględnia wysokość kranu, piec/ogrzewacz komin. Kocioł stoi samodzielnie, a punkt jedzenia jest w jego misie (Y = 1,45 m). Przepisy pieca i ogrzewacza pozostają różne mimo wspólnego modelu. Dekoracje robocze, podłączone części stojaka i strumień matchy zachowano.

Nie dodano logiki runtime. RestaurantAtlasModelsSetup korzysta z istniejącego dopasowania pivotów/modeli w RestaurantDeliveredModelsSetup; starsza integracja modeli ponownie nakłada atlasową warstwę, aby jej uruchomienie nie usuwało nowych blatów. ApplyBatch odbudowuje i zapisuje cztery sceny; bazowe Counter/Stove/Sink w LevelBuilding także mają dostarczoną grafikę. Dotychczasowy samodzielny worek mąki, toaleta jako źródło czekolady, kosz obrócony o 90° i stoły gości pozostają zachowane.

Po audycie referencji usunięto siedem nieużywanych materiałów placeholderów: DarkWood, SignBoard, KebabChocolateStationSauce, KebabMagicLiquid, PizzaChocolatejug, PizzaChocolatelid i PizzaOvenSteel. Nie usuwano potrzebnych wrapperów z komponentami, kolizji, krzeseł ani modeli składników, dla których nie dostarczono zamienników.

## Łączenie modułów kuchennych

Blaty, kuchenki gazowe i zlewy mają powierzchnię roboczą dokładnie 2 × 2 m, wycentrowaną na polu siatki. Dopasowanie mierzy osobno siatkę powierzchni (`top_blank`, `top_sink`, `top_stove`), ponieważ wystające uchwyty zawyżają obrys całego modelu. Dzięki temu sąsiednie krawędzie stykają się także po obrocie o 90°. Wspólne korpusy mają wyrównaną wysokość; kran i palniki zachowują własną wysokość ponad blatem. Collidery powierzchni obejmują pełną szerokość pola. Nie zmieniono geometrii źródłowych FBX, odstępów siatki ani punktów odkładania.

Przy budowaniu ciągu pozostaw **Cell Size = 2**, **Equipment Offset = (0,0,0)** i skalę siatki **(1,1,1)**. Dopuszczalne są wszystkie cztery orientacje. Worek, toaleta, kocioł, kosz i stół zachowują swój kształt; nie są kwadratowymi modułami kuchennymi. Zmiana Cell Size nie skaluje wyposażenia automatycznie. `RestaurantEquipmentFitValidation.ApplyAndValidateBatch` aktualizuje prefaby i cztery przykłady, a następnie sprawdza wymiary, wysokości i wszystkie obroty zapisanych modułów.

## Edycja po podmianie

KebabCounter używa teraz zwykłego dostarczonego modelu Counter bez wygenerowanej deski Wrapping board. Stare, nieużywane stanowiska Pizza CheeseCounter, TomatoCounter, SauceCounter, ChocolateSupply i ChocolateShakingCounter oraz ich definicje zostały usunięte; zastępują je PreparationCounter, zwykłe powierzchnie robocze i docelowa toaleta ChocolateCounter. Używane modele jedzenia, krzesła i inne potrzebne placeholdery pozostają do czasu dostarczenia zamienników.

1. Przykłady Burger, Pizza i Kebab otwieraj z `Project/Placeholders/Scenes/Restaurant`. Sceny online to `Project/Scenes/Levels/burgerlevels.unity`, `pizzalevels.unity` i `kebablevels.unity`, uruchamiane przez lobby z co najmniej dwoma graczami. Warianty 3/4/5 minut korzystają z tych samych modeli. Dotychczasowe przepisy pozostają aktualne.
2. Na kafelku wybieraj ten sam Equipment co wcześniej. Podgląd i zapis sceny używają już nowych prefabów.
3. Prefab stanowiska można otworzyć dwuklikiem i obejrzeć **Delivered Model**. Komponent RestaurantStation nadal przechowuje konfigurację źródła lub powierzchni; materiały są na rendererach wewnątrz modelu.
4. `RestaurantChocolateSupplySetup.ApplyBatch` konfiguruje aktualne receptury, aktualizuje tutoriale i uruchamia powtarzalną integrację modeli. `RestaurantDeliveredModelsSetup.ValidateBatch` sprawdza ponowne otwarcie czterech scen, kafelki, katalogi i materiały. Nie uruchamiaj migracji w trakcie własnej niezapisanej edycji.
