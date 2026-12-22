# PlayerAnimation — prezentacja online

## Animacja polewania matchą

Postać demonstracyjna została usunięta z Gameplay. RestaurantPreparationAnimation włącza pełny rig_interact wyłącznie podczas potwierdzonej pracy przy stanowisku matchy. Korzysta z osobnej warstwy Restaurant Preparation z domyślną wagą 0 i kopii PrepareInteract.anim zapętlonej z prędkością 1. Warstwa obejmuje całe ciało i płynnie wyłącza się po przerwaniu lub zakończeniu pracy. Nie steruje ruchem ani przepisem; PlayerAnimation nadal wybiera lokomocję na warstwie podstawowej. Szczegóły: [Preparation.md](../Restaurant/Preparation.md).

Dotychczasowy adapter animacji pozostaje lokalnym widokiem i nie używa Netcode.
Replika wybiera animację z PlayerStates i odczytuje ReplicaDashProgress zamiast nieaktywnej symulacji PlayerDash. Serwer i standalone nadal używają lokalnego PlayerDash.DashProgress.

PlayerAudio odtwarza dźwięk bezpośrednio na każdym markerze stopy w animacji. Wymaga kontaktu z podłożem i żądania Walk lub Run. Kroki pozostają słyszalne przy chodzeniu w ścianę, a bierne odepchnięcie bez żądania ruchu ich nie uruchamia. Źródła gracza mają wyłączony efekt Dopplera.
Przy aktywnym celu lokomocji animacja Run i jej tempo wynikają z żądanej prędkości poziomej, niezależnie od redukcji prędkości przez kolizję. Dzięki temu przy ścianie, blacie i innym graczu klip nie zwalnia, nie przełącza się na Idle i nie zmienia obrotu po skosie. Bez aktywnego celu animacja przechodzi w Idle, również podczas przepychania, korekcji pozycji lub końcowego hamowania. Rzeczywista prędkość nie uruchamia Run ani nie ustawia tempa klipu. Jeśli gracz sam próbuje iść podczas popchnięcia, jego żądanie nadal uruchamia Run. Ta sama reguła obowiązuje lokalnie i na zdalnych replikach. Fizyczna lokomocja, IsMoving i kroki nadal wynikają wyłącznie z PlayerMotor po kolizjach. Wszyscy uczestnicy muszą używać tej samej konfiguracji prefabu i kontrolera animacji.
Nie należy dodawać drugiego NetworkAnimator sterującego tymi samymi parametrami.

Domyślny kontroler znajduje się w `Assets/Project/Shared/Characters/Animations/Controllers/Player.controller`. Automatyczne przypisanie w edytorze korzysta z tej lokalizacji względem folderu projektu; jawnie przypisane kontrolery pozostają zachowane.

## Wizualny wariant gracza lobby

LobbyPlayer ma rodzica PlayerVisualScale nad PlayerModel. Zmiana proporcji odbywa się poza Animatorem, więc klipy nie nadpisują tej skali. Przy rozdzieleniu materiałów zachowano wierzchołki, wagi i bind poses oryginalnego mesha; zmieniają się wyłącznie grupy trójkątów. Kontroler, root motion i ścieżki do kości pozostają zgodne z oryginałem. Kolor stroju jest prezentacją sieciową w PlayerNetworkAppearance; PlayerAnimation nadal odpowiada tylko za wybór animacji.


Remote presentation uses PlayerPresentationTimeline: complete timestamped animation samples follow the same render clock as NetworkTransform. Dash progress advances between samples; dash effects start when the delayed animation reaches that dash. PlayerNetworkState applies readings before PlayerAnimation.Update. Owner prediction and local animation keep their existing path.

PlayerPresentationFrame przesyła RequestedVelocity wraz z prędkością rzeczywistą, stanem, kierunkiem modelu i danymi dasha. Oś czasu zachowuje cel do jego znacznika czasu, zamiast wygaszać jego długość przed nadejściem przyszłego zatrzymania lub obrotu. ApplyReplica zapisuje go w RequestedHorizontalVelocity. Zdalna postać może dzięki temu pokazywać normalną animację przy IsMoving = false i zablokowanym przesunięciu. Zmiana formatu wymaga aktualnego buildu po obu stronach połączenia.

## Poza trzymania jedzenia

Restaurant/Presentation/RestaurantCarryAnimation czyta wyłącznie potwierdzony slot RestaurantCarrier, także na replikach. Steruje wagą osobnej warstwy **Restaurant Carry** w istniejącym Player.controller. Warstwa domyślnie ma wagę 0; opcjonalny komponent płynnie włącza ją przy zajętych rękach i wyłącza po odłożeniu, wyrzuceniu lub wyłączeniu komponentu. Nie wybiera ruchu ani nie zmienia PlayerAnimation, wejścia i pozycji gracza.

Assets/Project/Gameplay/Restaurant/Animations/CarryPose.anim to stała, symetryczna poza obu rąk wyprowadzona z początkowej klatki istniejącego rig_throw.anim (0 s). Obie dłonie są nisko przed tułowiem; dawna poza z połowy rig_interact unosiła jedną rękę i nie jest już używana do noszenia. Nie odtwarzamy rzutu: próbkujemy wyłącznie Transformy rąk do stałych krzywych. Oryginalne klipy pozostają zachowane; pełny rig_interact nadal służy wyłącznie pracy przy matchy. Generator aktualizuje istniejący CarryPose z zachowaniem GUID. Warstwa ma maskę CarryArms i nie nadpisuje nóg, tułowia ani korzenia: podstawowe Idle/Run/Dash pozostają odpowiedzialnością dotychczasowego adaptera. Poza działa również podczas biernego przepychania, a sama obecność jedzenia nie uruchamia animacji chodzenia. Brak zgodnej warstwy w własnym kontrolerze jest bezpiecznie pomijany.

RestaurantCarrier ma opcjonalny Transform Carry Point zapisany jako CarryPoint pod wizualnym modelem gracza. Przedmiot przyjmuje jego pozycję i obrót. Domyślne ustawienie jest niżej i centralnie przed tułowiem: (0, -0.22, 0.85) m względem środka postaci i jej kierunku. Bez przypisanego punktu ten sam Carry Offset jest bezpiecznym ustawieniem zastępczym. Generator migruje wcześniejsze trzy domyślne offsety i tworzy punkt tylko wtedy, gdy brakuje własnego. Zachowuje ręcznie ustawione punkty i inne offsety. Nie przyjmuje punktu innego gracza. Pozycja pozostaje ustawieniem noszenia, a dotychczasowa maskowana poza rąk należy do osobnego widoku. Szczegóły konfiguracji: [Carrying.md](../Restaurant/Carrying.md).
