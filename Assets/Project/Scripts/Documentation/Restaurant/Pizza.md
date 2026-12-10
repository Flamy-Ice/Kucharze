# Pizza — kompletna pętla dań

`Assets/Project/Placeholders/Scenes/Restaurant/Pizza.unity` pozostaje przykładem autorskim obu dań. Grywalna restauracja online jest w `Assets/Project/Scenes/Levels/pizzalevels.unity`: sala, kuchnia, wydawka, kolejka i obieg 10 talerzy. Pola 4–6 lobby wybierają warianty 3/5/7 minut tej samej sceny. Parametry i instrukcja edycji: [Levels.md](Levels.md). Punktacji nie dodano.

## Jak grać

Otwórz Pizza i uruchom Play. E podnosi/odkłada, przytrzymanie F pracuje od razu; Spacja wykonuje dash. Na padzie: A/Cross, X/Square i B/Circle. Najpierw odłóż składnik, potem użyj pracy. Wynik zostaje na blacie i wymaga odebrania przyciskiem podnoszenia. Puszczenie pracy lub utrata zaznaczenia stanowiska resetuje niedokończoną pracę; chodzenie i przepychanie przy zachowanym celu jej nie przerywa. Pełny opis: [Controls.md](Controls.md).

1. Pobierz kulkę ciasta z samodzielnego worka mąki na podłodze i wałkuj przez 1 s na sąsiednim blacie.
2. Pobierz pomidor i ugniataj przez 1 s na jednym blacie z deską i nożem (PreparationCounter). Na tym samym blacie pokrój ser przez 1,5 s. Krojenie i ugniatanie nadal wymagają deski. Rozsmarowywanie sosu działa na wszystkich powierzchniach odkładania: zwykłym blacie, desce, blacie z wałkiem, stacji czekolady, piecu, zlewie i stole.
3. Połącz rozwałkowane ciasto z ugniecionym pomidorem. Na dowolnej powierzchni rozsmaruj sos przez 0,5 s i dodaj pokrojony ser. Ser można dodać dopiero po zakończeniu rozsmarowywania sosu. Próba dodania go do samego ciasta albo nierozsmarowanego pomidora jest odrzucana bez zużywania składników. Składanie działa w obie strony ręce/blat; wynik zostaje na blacie.
4. Włóż kompletną surową pizzę do PizzaOven przy lewej ścianie. Po 4 s jest gotowa, kolejne 1,5 s ją przypala. Zabierz i dodaj talerz ze stojaka albo przynieś talerz do pizzy na blacie/piecu. Talerz zatrzymuje grzanie. Piec przechowuje dowolny przedmiot, ale grzeje tylko surową/gotową pizzę bez talerza. Zdjęcie resetuje licznik, zachowując stan.
5. Dla czekoladowego zamówienia podejdź pustymi rękami do toalety i pobierz czekoladę przyciskiem podnoszenia. Postaw ją na dowolnej dostępnej powierzchni roboczej i przygotuj przez 0,5 s. Połącz przygotowaną porcję z upieczoną pizzą (z talerzem lub bez), następnie polewaj na powierzchni przez 0,5 s. Surowa czekolada, surowa pizza i spalona pizza nie tworzą tego połączenia. Toaleta jest źródłem składnika, nie blatem do odkładania dań.
6. Sprawdź zamówienie nad stolikiem. Gość je wyłącznie pasującą gotową pizzę na prawdziwym talerzu. Na stole i w zlewie można przechować inne jedzenie; gość go nie zje.
7. Po jedzeniu zabierz brudny talerz, umyj w PizzaSink przez 3 s, odbierz i zwróć na PizzaPlateRack. Pula to 10 sztuk wspólnych dla graczy. Brudnych nie można oddać jako czyste. Wyrzucenie dania na talerzu pozostawia brudny talerz w rękach.

Przykład zamawia naprzemiennie obie pizze, łącznie 5 gości, z przerwą 2 s i jedzeniem 4 s. To demonstracja mechanik, jeszcze bez zegara zmiany i nagród.

## Dane i budowanie

W Inspectorze kafelka wybierz Equipment z `Project/Gameplay/Restaurant/Pizza/Definitions/`: DoughSupply, RollingCounter, TomatoSupply, CheeseSupply, PreparationCounter, ChocolateCounter, PizzaOven, PizzaCounter, PizzaPlateRack, PizzaSink lub PizzaDiningTable. Wspólny TrashBin usuwa także pizzę. Zachowane są podgląd, kopiowanie na dowolne pole, obrót i współdzielone ściany.

| Definicje | Zastosowanie |
|---|---|
| DoughRolling, TomatoCrushing, CheeseCutting | Przygotowanie pojedynczych składników |
| TomatoSpreading | Rozsmarowanie pomidora, z serem lub bez |
| ChocolateShaking, ChocolateSpreading | Przygotowanie pobranej czekolady 0,5 s i polanie po połączeniu 0,5 s, także na talerzu |
| PizzaAssembly | Natychmiastowe połączenia w obie strony |
| PizzaBaking | Surowa/gotowa/spalona, 4 + 1,5 s |
| PizzaDining | Dwa gotowe dania i łączny limit 5 gości |

Czasy zmieniaj na odpowiednim ScriptableObject. Modele zastępcze znajdują się w `Project/Placeholders/Restaurant/Pizza/Prefabs`. Wspólny IngredientCatalog: 15–16 ciasto, 17–20 pomidor/ser, 21–25 etapy składania, 26–29 gotowa/spalona pizza i talerze, 30–35 czekolada oraz doprawione dania. Czysty i brudny talerz pozostają wspólne (5/14). Stany po połączeniu wymagające pracy są jawne: nie można włożyć ich do pieca jako gotowego przepisu ani podać gościowi.

Wszystkie etapy używają istniejących Assembly, Preparation, Stove, Dining i PlatePool. PreparationCounter ma dodatkowe profile CheeseCutting i TomatoSpreading obok TomatoCrushing; dobiera czas i opis akcji do zawartości. Wszystkie powierzchnie do odkładania w Pizza mają profil TomatoSpreading, niezależnie od Kind. Najpierw rozsmaruj pomidora, potem dodaj pokrojony ser. Rozsmarowywanie nadal działa na dowolnej powierzchni. Źródła i śmietnik nie przechowują dania, więc nie służą do pracy. Oddzielny SauceCounter i stacje butelki czekolady są zastępowane zwykłymi blatami w obu przykładach. Dawne definicje i identyfikatory pozostają dla zgodności ze starszymi assetami, ale nie są wymagane w bieżącym poziomie. Osobne prefaby mają przepisy pizzy; burgerowe wyposażenie zachowuje swoje referencje. Tożsamość talerza zostaje zachowana przez składanie, polewanie, jedzenie i mycie.

**Tools > Kucharze > Restaurant > Prepare Pizza Kitchen** przygotowuje brakujące dane i wyposażenie w obu scenach Pizza. Kolejne uruchomienia zachowują rozmieszczenie stanowisk i ustawione czasy, bez duplikatów. Zapisz sceny i wyjdź z Play Mode przed uruchomieniem. Generator burgerów nadal obsługuje tylko swój przykład.

## Weryfikacja

`Placeholders/Scenes/Networking/PizzaInteractionOnline.unity` ma te same przepisy i serwerowe adaptery NGO, włącznie z usługą talerzy/gości. Wszyscy potrzebują aktualnego buildu i katalogu. RestaurantPizzaValidation.BuildBatch tworzy tymczasowy Windows build prototypu; nie zmienia zwykłej listy buildów ani lobby.

Jawne testy deweloperskie:

- RestaurantPizzaValidation.CheckRules: pełna macierz dozwolonych/zabronionych par, czasy, warianty, talerze, separacja scen i ponowne otwarcie.
- PlayBatch z `-kucharze-pizza-kitchen`: obie pizze od źródeł przez wszystkie prace, piec, jedzenie, mycie i zwrot; odrzucanie sera przed sosem w obu ustawieniach ręce/blat oraz spalenie.
- PlayBatch z `-kucharze-pizza-local`: regresja obu graczy, przerwanie wałkowania, wyłączność i tożsamość porcji.
- `-kucharze-pizza-host/client`: owner RPC i wałkowanie przez lokalny transport, port 7800. Dodatkowy argument `-kucharze-pizza-cheese` na obu procesach sprawdza pobranie sera, wybranie dodatkowego profilu na wspólnej desce, przerwanie/reset i pełne 1,5 s krojenia.
- `-kucharze-pizza-kitchen-host/client`: piec oraz wykończenie czekoladą przez owner RPC, port 7801. Serwer przygotowuje surową pizzę jako fixture; pełne przygotowanie składników sprawdza test lokalny.
- `-kucharze-dining-host/client` w prototypie Pizza: obieg talerza, błędne/prawidłowe zamówienie i przerwanie mycia, port 7799. Serwer przygotowuje potrawy jako fixture.

Faktyczne wyniki: [Validation.md](../Movement/Validation.md). Lokalny transport nie zastępuje końcowej weryfikacji Relay ani Androida.

## Porównanie z dostarczonym przepisem

Dokument wymaga czekolady po pieczeniu: do pieca → wyjmujesz → sos czekoladowy → na gotową pizzę. Ta kolejność pozostaje. Wszystkie podstawowe czynności obu pizz oraz czasy 1/1/1,5/0,5/4/+1,5 s są obecne. Uzgodnione uproszczenie: stały zapas czekolady na stanowisku i wspólna czynność przygotowania/polewania 1 s zamiast osobno noszonej butelki. Docelowe modele i osobne stany wizualne urządzeń pozostają do wykonania; podstawowe reguły obu przepisów są obecne. Warianty czasowe, punktacja i pełna integracja lobby pozostają odłożone zgodnie z ustaleniem.

Test -kucharze-pizza-spread dodany do obu procesów -kucharze-pizza-host/client sprawdza umieszczenie, ukończenie rozsmarowania i odbiór na zwykłym blacie przez RPC. Serwer przygotowuje porcję z pomidorem jako fixture; pełne pobranie składników i składanie sprawdza Play Mode.
