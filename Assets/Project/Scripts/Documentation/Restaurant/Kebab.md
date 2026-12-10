# Kebab — oba przepisy

Scena `Assets/Project/Placeholders/Scenes/Restaurant/Kebab.unity` pozostaje osobnym przykładem ostrych i magicznych kebabów z lokalną postacią. Grywalna restauracja online jest w `Assets/Project/Scenes/Levels/kebablevels.unity`: sala, kuchnia, wydawka, kolejka, zlew, 10 talerzy i cztery spawny. Pola 7–9 lobby wybierają warianty 3/5/7 minut tej samej sceny. Parametry i instrukcja edycji: [Levels.md](Levels.md). Nagród nie dodano.

## Jak grać

PC: WASD, E podnoszenie, F praca, Spacja dash. Na padzie: A/Cross podnoszenie, przytrzymaj X/Square do pracy, B/Circle dash. Praca zaczyna się od razu i nie odkłada przedmiotów. Szczegóły: [Controls.md](Controls.md). Wynik pracy zostaje na stanowisku i wymaga odebrania, z wyjątkiem rusztu — mięso trafia automatycznie do rąk lub trzymanej tortilli. Przerwanie pracy resetuje jej licznik.

1. Pobierz płaską tortillę z tylnego stanowiska TortillaSupply. Możesz ją trzymać lub odłożyć na blat.
2. Przy sąsiednim MeatSpit przytrzymaj interakcję przez 1 s pracy. Mięso jest już upieczone; czynność zbiera porcję z rusztu. Po zakończeniu trafia od razu do pustych rąk albo łączy się z trzymaną tortillą, także z sałatką. Nie trzeba klikać drugi raz. Tortilla zachowuje tożsamość; niepasujący przedmiot i tortilla mająca już mięso nie pozwalają zacząć zbierania. Ruszt odnawia następną porcję. Jedna osoba zbiera naraz.
3. Dodaj mięso i sałatkę ze źródła SaladSupply do tortilli. Mięso i sałatka mogą być dodane w obu kolejnościach i przy dowolnym ustawieniu ręce/blat. Wynik zostaje na blacie; nie można dodać składnika drugi raz ani zastąpić zajętego miejsca innym jedzeniem.
4. Dla ostrego kebaba odłóż pełną tortillę na HotSauceStation i pracuj przez 1 s jak wcześniej. Dla magicznego pobierz czekoladę z samodzielnej toalety przyciskiem podnoszenia, przygotuj porcję na blacie przez 0,5 s, połącz z tortillą zawierającą mięso i sałatkę, a następnie polewaj przez 0,5 s. Nie można doprawić niepełnej tortilli, użyć surowej czekolady ani dodać drugiego sosu. Toaleta nie przechowuje potraw.
5. Zwiń doprawioną tortillę przez 1 s na dowolnym interaktywnym blacie, także wydawce lub stanowisku przygotowania. Nie ma specjalnej deski ani innego modelu blatu kebabowego. Po polaniu czekoladą na blacie dalsze trzymanie przycisku może płynnie rozpocząć zwijanie. Niepełnej tortilli nie można zawinąć. Źródła składników, toaleta, kuchenki/ogrzewacze, zlew i stoły gości zachowują swoje role.
6. Ostry kebab włóż do KebabWarmer po lewej: 3 s do gotowości, kolejne 2 s do spalenia. Czekoladowy włóż do fioletowego MagicCauldron po prawej: 4 s do gotowości, kolejna 1 s do przekombinowania (OVERENCHANTED). Niewłaściwe urządzenie tylko przechowuje danie. Oba przechowują także inne przedmioty bez grzania. Zdjęcie zeruje licznik, zachowując aktualny stan.
7. Gotowy kebab połącz z czystym talerzem i podaj przy stoliku zgodnie z zamówieniem. Pusty talerz można przynieść do dania albo dodać ze stojaka. Przypalone/przekombinowane można położyć na talerzu, ale gość ich nie zje. Surowe, niezwinięte i niepełne dania nie pasują do zamówienia.
8. Gość je przez 4 s i zostawia ten sam brudny talerz. Zabierz, umyj przez 3 s w KebabSink, odbierz i zwróć do KebabPlateRack. Wspólna pula wynosi 10 sztuk. Śmietnik usuwa jedzenie; wyrzucenie dania na prawdziwym talerzu pozostawia brudny talerz do umycia.

Przykład obsługuje łącznie 4 gości, naprzemiennie oba kebaby. To liczba całkowita, nie liczba jednocześnie siedzących klientów. Zegar zmiany nie jest jeszcze podłączony. Stół i zlew przyjmują dowolny przedmiot; tylko właściwe danie jest zjadane i tylko brudny talerz jest myty.

## Dane i architektura

`Project/Gameplay/Restaurant/Kebab/Definitions/` zawiera przedmioty, przepisy i definicje wyposażenia kafelków; modele zastępcze są w `Project/Placeholders/Restaurant/Kebab/Prefabs/`. Czasy można zmieniać na ScriptableObjects:

`RestaurantCounterWrappingSetup` dopisuje istniejący KebabWrapping do profili siedmiu typów zwykłych blatów. Nie zastępuje głównych przepisów: wałkowanie, krojenie, ugniatanie, rozsmarowywanie, matcha i sos nadal korzystają z własnych profili. Nowe blaty tworzone przez istniejące generatory zachowują tę konfigurację; własny prefab wymaga RestaurantStation i RestaurantPreparationStation z KebabWrapping w Additional Preparations. Runtime nadal korzysta z istniejącego wspólnego systemu pracy i jego adapterów sieciowych.

| Definicja | Przekształcenie |
|---|---|
| MeatCollecting | porcja na ruszcie → gotowe mięso, 1 s |
| HotSauce | pełna tortilla → ostra, 1 s |
| ChocolateShaking / ChocolateSauce | porcja czekolady → przygotowana, 0,5 s; tortilla z dodaną porcją (ID 55) → polana, 0,5 s |
| KebabWrapping | doprawiona tortilla → zwinięta, 1 s; oba sosy |
| KebabHeating | ostry zwinięty → gotowy → spalony, 3 + 2 s |
| KebabEnchanting | magiczny zwinięty → gotowy → przekombinowany, 4 + 1 s |
| KebabDining | dwa gotowe dania na talerzach, 4 gości |

Wspólny IngredientCatalog zachowuje wcześniejsze ID. Nowe: 36 porcja do zebrania, 37 mięso, 38 tortilla, 39 sałatka, 40–42 nadzienia, 43–44 doprawione otwarte, 45–50 zwinięte/gotowe/nieudane, 51–54 dania na talerzach. Talerze 5/14 i ich pula pozostają wspólne.

RestaurantPreparationSupply jest małym dodatkiem odnawiającym wejście profilu po automatycznym wydaniu wyniku, wyłącznie po stronie autorytatywnej. Nie mierzy pracy ani nie czyta wejścia; używa istniejącego RestaurantPreparationStation i jego blokady jednego pracownika. Reguły interakcji odrzucają zabranie niegotowej porcji i odkładanie na ruszt. Po zakończeniu PreparationSupply rozwiązuje przepis dla wyniku oraz rąk pracownika i przenosi wynik atomowo do rąk. Zmiana tożsamości/definicji niesionego przedmiotu podczas pracy resetuje postęp. Istniejące systemy Preparation, Assembly, Cooking, Plates, Dining oraz adaptery NGO obsługują pozostałą pętlę. Overheated Label w profilu grzania pozwala kotłowi wyświetlić OVERENCHANTED; domyślnie pozostałe urządzenia nadal pokazują BURNT.

## Przygotowanie i testy

**Tools > Kucharze > Restaurant > Prepare Kebab Kitchen** tworzy brakujące assety i sceny, zachowuje istniejące rozmieszczenie przy ponownym uruchomieniu i otwiera Kebab. Przed uruchomieniem zapisz sceny i wyjdź z Play Mode. Kopiowany jest tylko szablon pokoju, a wyposażenie i menu otrzymują własne definicje. **Validate Kebab Kitchen** sprawdza przepisy, czasy i zapisane sceny. Nie dodaje scen do normalnego buildu ani wyboru lobby.

`Placeholders/Scenes/Networking/KebabInteractionOnline.unity` zawiera serwerowe adaptery stanowisk, talerzy i gości. Wszyscy gracze potrzebują aktualnego buildu i katalogu. RestaurantKebabValidation.BuildBatch tworzy tymczasowy Windows build. Jawne flagi testowe:

- `-kucharze-kebab-local` z PlayBatch: oba pełne przepisy, dwa porządki nadzienia, przerwanie i wyłączność rusztu, odnawianie, sosy/zwijanie, urządzenia, nieudane stany i obieg talerzy.
- `-kucharze-kebab-host/client`: owner RPC przez lokalny transport (port 7802), automatyczne wydanie mięsa do rąk, sos, zwijanie i ogrzewacz. Fixture serwera zamienia luźne mięso w pełną tortillę. Dodatkowy argument `-kucharze-kebab-tortilla` na obu procesach zaczyna z trzymaną tortillą z sałatką i sprawdza rzeczywiste dołączenie mięsa oraz zachowanie jej tożsamości. Kompletne składanie ze źródeł sprawdza Play Mode.
- `-kucharze-dining-host/client` w prototypie Kebab: rzeczywisty obieg talerza i zamówień, lokalny transport (7799). Serwer przygotowuje potrawy po pobraniu prawdziwego talerza.

Faktyczne wyniki: [Validation.md](../Movement/Validation.md). Testy lokalnego transportu nie zastępują pełnego meczu Relay ani testów Androida.
