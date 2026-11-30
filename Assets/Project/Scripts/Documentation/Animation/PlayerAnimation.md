# PlayerAnimation — prezentacja online

Dotychczasowy adapter animacji pozostaje lokalnym widokiem i nie używa Netcode.
Replika wybiera animację z PlayerStates i odczytuje ReplicaDashProgress zamiast nieaktywnej symulacji PlayerDash. Serwer i standalone nadal używają lokalnego PlayerDash.DashProgress.
Przy aktywnym celu lokomocji animacja Run i jej tempo wynikają z żądanej prędkości poziomej, niezależnie od redukcji prędkości przez kolizję. Dzięki temu przy ścianie, blacie i innym graczu klip nie zwalnia, nie przełącza się na Idle i nie zmienia obrotu po skosie. Bez aktywnego celu animacja przechodzi w Idle, również podczas przepychania, korekcji pozycji lub końcowego hamowania. Rzeczywista prędkość nie uruchamia Run ani nie ustawia tempa klipu. Jeśli gracz sam próbuje iść podczas popchnięcia, jego żądanie nadal uruchamia Run. Ta sama reguła obowiązuje lokalnie i na zdalnych replikach. Fizyczna lokomocja, IsMoving i kroki nadal wynikają wyłącznie z PlayerMotor po kolizjach. Wszyscy uczestnicy muszą używać tej samej konfiguracji prefabu i kontrolera animacji.
Nie należy dodawać drugiego NetworkAnimator sterującego tymi samymi parametrami.

Domyślny kontroler znajduje się w `Assets/Project/Shared/Characters/Animations/Controllers/Player.controller`. Automatyczne przypisanie w edytorze korzysta z tej lokalizacji względem folderu projektu; jawnie przypisane kontrolery pozostają zachowane.

## Wizualny wariant gracza lobby

LobbyPlayer ma rodzica PlayerVisualScale nad PlayerModel. Zmiana proporcji odbywa się poza Animatorem, więc klipy nie nadpisują tej skali. Przy rozdzieleniu materiałów zachowano wierzchołki, wagi i bind poses oryginalnego mesha; zmieniają się wyłącznie grupy trójkątów. Kontroler, root motion i ścieżki do kości pozostają zgodne z oryginałem. Kolor stroju jest prezentacją sieciową w PlayerNetworkAppearance; PlayerAnimation nadal odpowiada tylko za wybór animacji.


Remote presentation uses PlayerPresentationTimeline: complete timestamped animation samples follow the same render clock as NetworkTransform. Dash progress advances between samples; dash effects start when the delayed animation reaches that dash. PlayerNetworkState applies readings before PlayerAnimation.Update. Owner prediction and local animation keep their existing path.

PlayerPresentationFrame przesyła RequestedVelocity wraz z prędkością rzeczywistą, stanem, kierunkiem modelu i danymi dasha. Oś czasu zachowuje cel do jego znacznika czasu, zamiast wygaszać jego długość przed nadejściem przyszłego zatrzymania lub obrotu. ApplyReplica zapisuje go w RequestedHorizontalVelocity. Zdalna postać może dzięki temu pokazywać normalną animację przy IsMoving = false i zablokowanym przesunięciu. Zmiana formatu wymaga aktualnego buildu po obu stronach połączenia.
