# Dostarczone modele restauracji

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

## Edycja

1. Otwórz Burger, BurgerRestaurant, Pizza lub Kebab z `Project/Placeholders/Scenes/Restaurant` i uruchom Play. Dotychczasowe sterowanie i przepisy pozostają aktualne.
2. Na kafelku wybieraj ten sam Equipment co wcześniej. Podgląd i zapis sceny używają już nowych prefabów.
3. Prefab stanowiska można otworzyć dwuklikiem i obejrzeć **Delivered Model**. Komponent RestaurantStation nadal przechowuje konfigurację źródła lub powierzchni; materiały są na rendererach wewnątrz modelu.
4. `RestaurantChocolateSupplySetup.ApplyBatch` konfiguruje aktualne receptury, aktualizuje tutoriale i uruchamia powtarzalną integrację modeli. `RestaurantDeliveredModelsSetup.ValidateBatch` sprawdza ponowne otwarcie czterech scen, kafelki, katalogi i materiały. Nie uruchamiaj migracji w trakcie własnej niezapisanej edycji.
