# Goście, zamówienia i obieg talerzy

We wszystkich produkcyjnych poziomach kuchnia zaczyna z sześcioma wspólnymi talerzami. Poniższe informacje o dawnych przykładach opisują poprzednią konfigurację. [Aktualne poziomy i balans](Levels.md).

Burger oraz osobny prototyp RestaurantInteractionOnline mają stół z dwoma krzesłami, siedzącego gościa-placeholder, skończony zapas talerzy i działający zlew. Aktualny przykład przyjmuje łącznie 6 gości, naprzemiennie zamawiających zwykły burger i Heisenburger. Jedna osoba zajmuje stolik naraz; kolejne stoliki można dodać jako wyposażenie kafelków, a wspólna liczba gości nadal wynosi 6. Nie ma jeszcze chodzenia gości, limitu cierpliwości, nagród ani połączenia tego prototypu z wyborem poziomów lobby i zegarem meczu.

BurgerRestaurant korzysta z opcjonalnej [trzyminutowej obsługi z kolejką i cierpliwością](ServiceLoop.md). Opis starszych przykładów poniżej pozostaje aktualny dla stolików bez profilu RestaurantServiceDefinition.

## Jak grać

1. Zapisz sceny, otwórz Burger i włącz Play. Stolik z krzesłami znajduje się w przedniej lewej części restauracji. Gość pojawia się na siedzeniu po około 2 sekundach. Nad stolikiem widać zamówienie.
2. Podejdź do stojaka po lewej stronie tylnego rzędu i naciśnij E (pad: A/Cross). Otrzymasz jeden z 10 fizycznych talerzy. Stojak wyświetla liczbę dostępnych czystych naczyń. Po wyczerpaniu zapasu trzeba umyć użyte.
3. Przygotuj zamówionego burgera na talerzu według dotychczasowych reguł. Ze źródła można także pobrać talerz do pasującego niesionego zestawu — zużywa to jeden prawdziwy talerz z puli.
4. Podejdź do stolika i naciśnij interakcję. Na pustym stole można położyć dowolny przedmiot i zabrać go z powrotem. Gość zaczyna jeść wyłącznie dokładnie zamówionego, kompletnego burgera na prawdziwym talerzu. Inne rzeczy pozostają na stole bez zmian, a gość nadal czeka. Jedzenie trwa 4 sekundy; w tym czasie nie można zabrać posiłku.
5. Po jedzeniu gość znika, a na stole zostaje brudny talerz z tą samą tożsamością. Z pustymi rękami zabierz go interakcją. Dopiero wtedy stolik może przyjąć kolejną osobę.
6. Odłóż brudny talerz do zlewu w tylnym rzędzie. Przytrzymaj F / X / Square albo WORK przez 3 sekundy pracy. Puszczenie, odejście albo blokada wejścia przerywa mycie i resetuje postęp. Przycisk podnoszenia pozwala odzyskać nieumyty talerz. Podczas pracy używana jest dotychczasowa animacja rig_interact.
7. Po zakończeniu odbierz czysty talerz i odnieś go na stojak. Nie wraca automatycznie. Brudnych talerzy stojak nie przyjmuje.

Najpierw odłóż naczynie przyciskiem podnoszenia, następnie przytrzymaj osobny przycisk pracy. Mycie zaczyna się bez dodatkowych 0,18 s. Przycisk dotykowy WORK korzysta z tej samej ścieżki pracy. [Sterowanie](Controls.md).

## Zasady chroniące pulę naczyń

W runtime `RestaurantPlatePool.FindForScene` korzysta z rejestru aktywnych pul, filtrowanego po scenie. Wyłączenie puli usuwa ją z rejestru, ponowne włączenie ją przywraca; testy Edit Mode zachowują wyszukiwanie przez API edytora. Nie zmienia to autorytetu serwera ani tożsamości talerzy.

Każdy z sześciu talerzy otrzymuje jedną tożsamość przy starcie poziomu. Identyfikator przechodzi przez pusty talerz, zestaw, danie, brudny talerz i ponownie czysty talerz. Żaden etap nie tworzy nowego naczynia. Zwrot tej samej tożsamości dwa razy jest odrzucany.

Serwer inicjalizuje zapas od razu przy nadaniu autorytetu puli. Inicjalizacja jest jednorazowa dla danej instancji poziomu: kolejne wywołania, włączenie komponentu lub dołączenie gracza nie uzupełniają zużytych naczyń. Klient czeka na potwierdzony stan zapasu; domyślna niezainicjalizowana migawka sieciowa nie jest traktowana jak zero talerzy. Stojak pokazuje dostępne czyste talerze jako modele naczyń. W burger1 stoi przy spawnach, na polu (2, 1). Zmiana sieciowej migawki wymaga aktualnego, zgodnego buildu u wszystkich uczestników.

Zmienia to wcześniejszą zasadę śmietnika: wyrzucenie jedzenia z talerza zostawia brudny talerz w rękach. Pustego czystego ani brudnego talerza nie można zniszczyć śmietnikiem. Jedzenie bez talerza nadal znika w całości. Dzięki temu drużyna nie traci całej puli.

Jeśli gracz rozłączy się z niesionym talerzem lub daniem, serwer odkłada ten talerz jako brudny zwrot na stojaku. Przed kolejnymi czystymi naczyniami można odebrać ten zwrot do umycia. Nie jest automatycznie czyszczony ani duplikowany. Naczynia na blatach i w zlewie pozostają na miejscu.

## Konfiguracja i architektura

- `BurgerDining.asset`: zamawiane definicje dań, łączna liczba gości (6), odstęp przybywania (2 s) i czas jedzenia (4 s). Zamówienia dobierane są kolejno z tablicy, więc oba warianty da się powtarzalnie testować. Liczba gości to suma przez całe uruchomienie przykładu.
- `PlateWashing.asset`: DirtyPlate (ID 14) → CleanPlate (ID 5), domyślnie 3 s. Sink używa istniejącego RestaurantPreparationStation, blokady jednego pracownika, przytrzymania i animacji. Zlew przechowuje dowolny przedmiot, ale mycie uruchamia wyłącznie dla brudnego talerza. Pozostałe przedmioty można normalnie odebrać — przytrzymywanie nie zmienia ich ani nie uruchamia pracy. Matcha nadal przechowuje wszystko i umożliwia mieszanie.
- `RestaurantPlatePool` na Restaurant Dining Services: pojemność 10, definicje czystego i brudnego talerza oraz tożsamości dostępnych/pożyczonych naczyń. Pojemność czytana jest przy inicjalizacji poziomu. Kilka stojaków współdzieli tę samą pulę w swojej scenie.
- `RestaurantPlateRack`: transfery z rzeczywistej puli; pozostałe źródła składników są nadal niewyczerpane. Stojak zachowuje Kind IngredientSupply i dotychczasowy SuppliedIngredient, więc istniejące receptury źródeł nadal działają.
- `RestaurantDiningTable`: jedna osoba, zamówienie, jedzenie, dirty plate i blokada brudnego stołu. Nie czyta wejścia, nie kieruje graczami i nie odpowiada za wygląd.
- `RestaurantGuestSchedule`: wspólny limit i rozdzielanie gości do wolnych stolików w tej samej scenie.
- `RestaurantDiningView`, `RestaurantPlateRackView` i wspólny RestaurantWorldLabel: klient-placeholder, etykiety, ilość wizualnych naczyń; nie rozstrzygają reguł.
- `RestaurantItemDefinition.PlateState`: None/Clean/Dirty. Czyste talerze i dania z talerzem mają Clean, a DirtyPlate ma Dirty. Stan opisuje naczynie, nie gotowość mięsa. Stare definicje domyślnie pozostają None.
- Dotychczasowy RestaurantStationNetwork publikuje również zamówienie i postęp jedzenia. Nowy RestaurantDiningServiceNetwork publikuje liczbę czystych/brudnych zwrotów i gości. Tylko serwer wydaje talerze, przyjmuje dania, liczy jedzenie i mycie. Klient wysyła istniejące żądania interakcji. Rewizja stolika zabezpiecza przed żądaniami dotyczącymi wcześniejszego gościa.

Wyposażenie do wyboru na kafelkach: `DiningTable.asset`, `WashingSink.asset`, `PlateStack.asset` w Project/Gameplay/Restaurant/Definitions. Generator Prepare Ingredient Interaction przygotowuje oba przykłady, zamienia dekoracyjny zlew lub jeden tylny blat na zlew do mycia i dodaje stolik na wolnym polu. Nie przestawia istniejących nowych stanowisk przy kolejnym uruchomieniu. Host i klienci muszą używać aktualnego wspólnego buildu — doszła replikacja obsługi gości.

Testy: Validate Dining and Plates sprawdza reguły w izolowanej scenie. RestaurantDiningValidation.PlayBatch z -kucharze-dining-local uruchamia pełne zamówienia normalnego i magicznego burgera w Play Mode. Wyniki i ograniczenia są zapisywane w [Validation.md](../Movement/Validation.md).

RestaurantDiningValidation.BuildBatch tworzy tymczasowy build Windows. Argumenty -kucharze-dining-host i -kucharze-dining-client uruchamiają dwuprocesowy test na lokalnym Unity Transport (port 7799). Przechodzi on prawdziwe RPC pobrania talerza, odłożenia i odzyskania niewłaściwego dania bez jedzenia, podania poprawnego, zabrania brudnego talerza, mycia/przerwania i zwrotu na stojak. Dania do samego testu sieciowego są przygotowywane przez serwer po prawdziwym pobraniu talerza; pełne gotowanie obu przepisów sprawdza test Play Mode.

Stół ma jeden slot, również zanim pojawi się gość. Nowa osoba może zająć stół z odłożoną rzeczą: jeśli jest to dokładnie jej zamówienie na talerzu z puli, zaczyna jeść; inaczej czeka. Zabranie niewłaściwego przedmiotu nie usuwa gościa ani nie zmienia zamówienia. Stan Dirty po zakończonym posiłku nadal blokuje kolejnego gościa do zebrania pozostawionego talerza. Pełny slot, jedzenie i aktywne mycie zachowują dotychczasowe blokady; nie ma zamiany dwóch zajętych slotów ani składania na stole gości.

