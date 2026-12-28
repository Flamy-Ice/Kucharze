# Składanie burgera — dowolna kolejność

Zakres obejmuje czyste talerze, bułki i składanie jednej potrawy. Klienci, zamówienia, podawanie, nagrody, brudne naczynia i zmywanie nie należą do tego etapu.

## Jak zagrać w Burger — jedna z możliwych kolejności

1. Otwórz **Assets > Project > Placeholders > Scenes > Restaurant > Burger** i włącz **Play**.
2. Podejdź do **stosu białych talerzy** w lewym tylnym rogu i naciśnij **E** (pad: dolny przycisk **A / Cross**). Odłóż talerz na pusty interaktywny blat.
3. Pobierz bułkę ze **stanowiska z dwiema bułkami** po prawej stronie tylnego rzędu. Wróć do talerza i naciśnij przycisk interakcji. Podpowiedź **Assemble Bun on Plate** informuje o poprawnym dodaniu składnika.
4. Pobierz surowe mięso z lodówki i usmaż je na kuchence przez 2 sekundy. Podnieś gotowe mięso i dodaj je do talerza z bułką. Powstanie burger na talerzu.
5. Z pustymi rękami podnieś całe danie. Możesz je przenieść, odłożyć na inny blat albo wyrzucić do śmietnika. Bułki i mięso są niewyczerpane. Stojak w grze online ma wspólną pulę sześciu sztuk. Po jedzeniu talerze trzeba umyć przed ponownym użyciem. Źródło przyjmuje z powrotem tylko swój własny niepołączony przedmiot. [Obieg naczyń](Dining.md).

Kolejność jest dowolna. Bułkę można połączyć z gotowym mięsem bez talerza, gotowe mięso z pustym talerzem, a talerz z bułką. Dodanie brakującego trzeciego elementu daje burgera na talerzu. Każde połączenie działa również odwrotnie: dowolny z dwóch elementów może być trzymany, a drugi leżeć na blacie. Można podnieść i przenieść dowolny częściowy zestaw. Surowe i spalone mięso łączą się tylko z pustym czystym talerzem. Powstają zamknięte zestawy RawMeatOnPlate/BurntMeatOnPlate, do których nic więcej nie można dodać. Duplikaty bułki/mięsa/talerza i dodatki do pełnego burgera są odrzucane bez zużywania wejść. Nadal używamy jednego slotu w rękach i jednego na blacie; nie ma bezpośredniego łączenia między graczami bez blatu.

## Dane i architektura

RestaurantAssemblyDefinition jest ScriptableObjectem z tablicą kroków **Base Item / Ingredient / Result**. BurgerAssembly ma dziewięć par i włączone **Allow Reversed Inputs**: CleanPlate + Bun → BunOnPlate; CleanPlate + CookedMeat → MeatOnPlate; Bun + CookedMeat → BurgerWithoutPlate; BunOnPlate + CookedMeat → Burger; MeatOnPlate + Bun → Burger; CleanPlate + BurgerWithoutPlate → Burger; CleanPlate + RawMeat → RawMeatOnPlate; CleanPlate + BurntMeat → BurntMeatOnPlate. Dodawanie jest natychmiastowe i nie ma osobnego timera.

RestaurantAssemblyRules wylicza wynik bez zmiany sceny. RestaurantAssemblyCounter udostępnia listę **Recipes** i wybiera pierwszy pasujący krok. Obecny InteractionCounter ma przypisany BurgerAssembly. Zwykłe blaty bez tego komponentu lub z wyłączonym komponentem zachowują poprzednią zasadę odrzucania drugiego przedmiotu. Brak katalogu albo wynik przepisu nieobecny w katalogu również odrzuca złożenie bez zużywania przedmiotów, aby klienci zawsze potrafili odtworzyć wynik.

RestaurantInteractionRules nadal jest jedynym miejscem zatwierdzającym transfer. Na blacie i kuchence połączenie najpierw opróżnia ręce i ustawia wynik na obiekcie, a dopiero potem powiadamia oba widoki. Przy źródle wynik trafia do rąk, a źródło pozostaje puste i niewyczerpane. Zachowana zostaje tożsamość elementu wskazanego jako Base Item w konfiguracji pary, niezależnie od strony ręce/blat. W parach z talerzem jest to talerz lub zestaw już go zawierający; dlatego dodanie talerza trzymanego w rękach na końcu również zachowuje jego tożsamość. Połączenie bułki z mięsem bez talerza zachowuje tożsamość bułki, zastępowaną tożsamością talerza po jego dodaniu. Druga tożsamość zostaje zużyta. Podniesienie lub odłożenie całego dania nie zmienia jego tożsamości. HeatingSeconds nowego etapu wynosi 0. Pusta kuchenka przyjmuje każdy niesiony przedmiot, ale grzeje wyłącznie luźne mięso. Dodanie talerza lub bułki do pasującego mięsa na kuchence tworzy zestaw na kuchence i zatrzymuje dalsze grzanie; wynik podnosi się osobną akcją z pustymi rękami. Zestawy nie należą do profilu smażenia. Śmietnik usuwa jedzenie z prawdziwego talerza, zostawiając w rękach brudne naczynie do umycia; pustych talerzy z puli nie niszczy.

| ID definicji | Asset | Znaczenie |
|---|---|---|
| 4 | Bun | luźna bułka |
| 5 | CleanPlate | pusty czysty talerz |
| 6 | BunOnPlate | talerz z bułką |
| 7 | Burger | gotowy burger na talerzu |
| 8 | MeatOnPlate | gotowe mięso na talerzu |
| 9 | BurgerWithoutPlate | bułka z gotowym mięsem, bez talerza |
| 10 | RawMeatOnPlate | surowe mięso na pustym talerzu, bez dalszych dodatków |
| 11 | BurntMeatOnPlate | spalone mięso na pustym talerzu, bez dalszych dodatków |

ID 1/2/3 pozostają surowym/gotowym/spalonym mięsem. IngredientCatalog zawiera te jedenaście definicji oraz MagicBurger (ID 12) i MagicBurgerWithoutPlate (ID 13) z etapu polewania matchą. Bułka, mięso i burgery korzystają z [dostarczonych modeli](DeliveredModels.md#jedzenie-w-burgerowni--2026-12-14). Czyste i brudne talerze korzystają z modeli Szymona opisanych w [dostawie](DeliveredModels.md). Prefaby wizualne nie mają colliderów ani NetworkObject. Wyświetlają je RestaurantItemView i RestaurantCarryAnimation.

## Budowanie własnych blatów i poziomów

W **Restaurant Tile > Equipment** wybierz **BunSupply**, **PlateStack** lub **InteractionCounter** z **Assets/Project/Gameplay/Restaurant/Definitions/**. Źródła mają RestaurantStation z **Kind: Ingredient Supply**, wspólnym IngredientCatalog i **Supplied Ingredient** wskazującym Bun lub CleanPlate. Modele na ich blatach są stałą dekoracją oznaczającą rodzaj źródła, a nie możliwymi do osobnego podniesienia kopiami.

Na własnym blacie ustaw RestaurantStation **Kind: Counter**, dodaj **Restaurant Assembly Counter** i w liście **Recipes** przypisz BurgerAssembly. Nowy przepis utworzysz przez **Assets > Create > Kucharze > Restaurant > Assembly Recipe**; ustaw jego pary i dodaj go do wybranych blatów. Allow Reversed Inputs pozwala każdą parę zastosować w obie strony; nowe definicje domyślnie pozostają kierunkowe, aby nie zmieniać innych przepisów. Nowe definicje przedmiotów muszą mieć unikalne ID, modele oraz wpisy w IngredientCatalog. Nie trzeba zmieniać głównego kodu kafelków, transferu ani komponentu blatu.

Przygotowanie przykładu przez **Tools > Kucharze > Restaurant > Prepare Ingredient Interaction** aktualizuje katalog i dodaje dwa źródła na nieużywanych polach Burger oraz osobnego RestaurantInteractionOnline. Zachowuje inne istniejące wyposażenie, uzupełnia brakujące pary BurgerAssembly i nie nadpisuje konfliktującego własnego wyniku pary. **Validate Burger Assembly** sprawdza reguły domyślnego przykładu. Zapisz sceny i wyjdź z Play Mode przed użyciem generatorów.

## Multiplayer i weryfikacja

Serwer sprawdza właściciela, zasięg, kierunek, przeszkody, oczekiwaną tożsamość w rękach i rewizję blatu przed zastosowaniem przepisu. Każde dodanie zmienia rewizję, dlatego równoległa druga próba nie zużywa kolejnego składnika i nie tworzy drugiego burgera. Klient pokazuje podpowiedź na podstawie potwierdzonych danych, ale nie przewiduje zmian jedzenia.

Nowe etapy korzystają z istniejącej replikacji definicji i tożsamości przedmiotu; format pakietu nie zmienił się. Host i klienci potrzebują jednak tego samego aktualnego katalogu, sceny i prefabów. Nie zmieniono normalnego wyboru poziomów w lobby ani listy scen buildu. Do testu online służy dotychczasowy osobny prototyp i jego build deweloperski.

Editorowe reguły, test Play Mode z rzeczywistym składaniem i osobny RestaurantBurgerNetworkProbe mają wyniki opisane w [Validation.md](../Movement/Validation.md). Probe uruchamia się wyłącznie z argumentami `-kucharze-burger-host` / `-kucharze-burger-client` i korzysta z lokalnego transportu do prawdziwych żądań właściciela gracza.

Dodatkowy wariant sieciowego probe używa argumentów `-kucharze-anyorder-host` / `-kucharze-anyorder-client`: klient najpierw łączy bułkę z usmażonym mięsem, a talerz trzyma i dodaje na końcu. Test Play Mode przechodzi wszystkie 6 kolejności × 4 ustawienia stron na dwóch etapach, czyli 24 ścieżki, i sprawdza widoczne stany pośrednie.

## Miejsce wyniku: źródło a powierzchnia

Zgodnie z doprecyzowaniem użytkownika, tylko pobieranie ze źródła (lodówka, bułki, talerze) dołącza pasujący składnik do przedmiotu w rękach. Przykład: talerz w rękach + stacja bułek -> talerz z bułką w rękach. Na zwykłym blacie i kuchence wynik zawsze zostaje na obiekcie, niezależnie od tego, gdzie był talerz. Ręce stają się puste. Kolejna akcja z pustymi rękami podnosi cały zestaw.

Historycznie nazwany RestaurantAssemblyCounter obsługuje teraz Counter, Stove, Ingredient Supply i Preparation. W prefabach InteractionCounter, CookingStove, MeatFridge, BunSupply, PlateStack i MatchaStation ma przypisany BurgerAssembly. Własne stanowisko potrzebuje tego komponentu i profilu, jeśli ma umożliwiać łączenie. Źródło zużywa nową wirtualną porcję dopiero przy udanym transferze; podpowiedź nie przydziela prawdziwych tożsamości. Zwrot tego samego luźnego składnika do jego źródła zachowuje wcześniejszy priorytet. Niedopasowane i powtórzone dodatki nie zmieniają rąk ani źródła.

Kuchenka przelicza czas wyłącznie dla luźnego surowego/gotowego/spalonego mięsa. Zestaw na talerzu lub w bułce ma HeatingSeconds=0, ukryty wskaźnik grzania i nie postępuje dalej. Zdjęcie zestawu zwalnia kuchenkę do kolejnej porcji; komponent nie jest trwale wyłączany. Nowy test sieciowy RestaurantSurfaceNetworkProbe używa argumentów `-kucharze-surface-host` / `-kucharze-surface-client`.

## Magiczny burger

MagicBurger (ID 12, Heisenburger) powstaje z kompletnego Burger (ID 7) przez osobny proces pracy, bez dopisywania natychmiastowej pary do BurgerAssembly. Matcha jest zapasem stanowiska, a nie noszonym składnikiem. Katalog ma trzynaście definicji. MagicBurgerWithoutPlate (ID 13) powstaje z BurgerWithoutPlate (ID 9) przy matchy i łączy się z CleanPlate (ID 5) w MagicBurger (ID 12) w obu kierunkach. Ta dziewiąta para zachowuje tożsamość dodanego talerza. Szczegóły przytrzymania, animacji i źródła: [Preparation.md](Preparation.md).

