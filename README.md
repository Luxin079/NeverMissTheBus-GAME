# Never Miss the Bus

Never Miss the Bus is een first-person horrorgame over drie vrienden die na school de laatste bus nemen. Na een crash verdwijnt de chauffeur. Zijn bril is de eerste aanwijzing op een tocht door een besneeuwd bos.

**Inlevering sprint 1–3** · Unity 6 · C# · Universal Render Pipeline · TextMesh Pro

De speelbare route loopt van de school tot het openen van de voordeur en het betreden van de hal in Chapter 3. De latere gebeurtenissen in het huis staan in het verhaalbestand als vervolg.

## Sprintoverzicht

| Sprint | Opgeleverd |
| --- | --- |
| 1 · The Last Bus | Schoolintro, winterdorp en halte, instappen, busdeuren en draaiende wielen, first-person busgesprekken en Engelse ondertitels. |
| 2 · Van crash naar bos | Dramatische crash, opstaan met Shift, onderzoek van de chauffeursstoel, bril oppakken en uitrusten, driedelige hotbar en doelen rechtsboven. Een aparte crashlocatie sluit aan op het sneeuwpad naar de Ranger Station. |
| 3 · The Forest en The House | Cabin met deurinteractie, boswachter en speurhond, geurspoor via de bril, zaklamp op tafel, omheinde tuin, bospad, hek en het oude huis. De drie vrienden hebben elk een eigen stemtoon. Per dialoogregel is een ander audiofragment getimed aan de ondertitels. |

### Besturing

| Invoer | Actie |
| --- | --- |
| WASD en muis | Lopen en rondkijken |
| Shift / C / spatie | Rennen / bukken / springen |
| E | Interactie of volgende dialoogregel |
| 1–3 | Hotbarslot kiezen |
| F | De uitgeruste zaklamp bedienen |
| Esc | Pauzemenu |
| 4–9 | Tijdelijke checkpoints in de Editor en development builds |

De Editor-checkpoints lopen van het begin naar de buscrash, cabin en het hek tot de start van Chapter 3. Gebruik de gewone verhaalroute om het oppakken en meenemen van de zaklamp te testen.

## Portfolio

### Visual sheets

| Personage | Uiterlijk | Rol |
| --- | --- | --- |
| Mass | Rode winterjas en krullen | Speelbaar hoofdpersonage |
| Aremi | Blauwe winterjas | Vriend |
| Dimash | Paarse winterjas en bril | Vriend |

![Ontwerp van Mass, Aremi en Dimash](output/character-art/winter-boys-purple.png)

De 2D-personages staan in een 3D-omgeving. Ze hebben voor-, achter- en bukposes. Het vooraanzicht blijft zichtbaar in gesprekken. De tinten van de poses worden op elkaar afgestemd. De winterstijl combineert blauwgrijze mist en sneeuw met warme lampen en donkere interieurs.

### Ontwikkellog

**Sprint 1 · De bus vanuit de speler**

De eerste versie wisselde bij het zitten naar een camera die in een stoel kon eindigen. De speler blijft in de bus bij zijn eigen camera. Tijdens gesprekken volgt de blik de andere spreker. Als Mass antwoordt, blijft hij naar zijn vorige gesprekspartner kijken. Het instappen en zitten hebben vaste posities die aansluiten op het looppad. [First-person verhaalbesturing](Assets/scripts/StoryCutsceneDirector.FirstPerson.cs) · [Busbesturing](Assets/scripts/StoryCutsceneDirector.Bus.cs)

**Sprint 2 · Aanwijzingen en bewegingscontrole**

Bij de chauffeursstoel wacht het oppakken op het einde van het gesprek. Het pickup-venster en de afstandscontrole gebruiken de zichtbare bril. De bril verschijnt vervolgens in de hotbar. Tijdens een oppakanimatie maakt het item in de hand tijdelijk plaats. De invoer stopt bij dialoog, terwijl Mass een sprong die al bezig is afmaakt en landt. [Pickup](Assets/scripts/PickUp.cs) · [Hotbar](Assets/scripts/InventoryHotbar.cs) · [Spelerbesturing](Assets/scripts/PlayerMovement.cs)

**Sprint 3 · De hond volgen tot het huis**

De cabin heeft een eigen voordeur, een werkende achteruitgang en een tuinhek. Mass rust de bril uit en laat de hond eraan ruiken. Vanaf de tuin wijst de hond de route. De speler kan bij de cabin de zaklamp meenemen naar het oude huis. Bij het landgoed loopt het pad door naar de voordeur, met treden en botsingen voor de ingang. [Ranger Station](Assets/scripts/StoryCutsceneDirector.RangerStation.cs) · [Speurroute](Assets/scripts/StoryCutsceneDirector.Tracking.cs) · [Landhuis](Assets/scripts/StoryCutsceneDirector.EstateHouse.cs)

### Screenshots

| Chapter 1 · School | Chapter 2 · Ranger Station | Chapter 3 · Landhuis |
| --- | --- | --- |
| ![De school en het plein in het besneeuwde dorp](output/screenshots/chapter-1-school.png) | ![De verlichte ingang van de Ranger Station](output/screenshots/chapter-2-ranger-station.png) | ![De vrienden op het pad naar het landhuis](output/screenshots/chapter-3-landhuis.png) |

### Showreel

[Bekijk de showreel van sprint 1–3](output/showreel-sprint-1-3.mp4). Drie korte Unity-opnamen tonen de school, de Ranger Station en het landhuis.

### Gameplayprogressie

De twee Medal-opnames laten zien hoe de speelbare route is uitgebreid van Chapter 2 naar het begin van Chapter 3.

| Versie | Speelbare route in de opname | Video |
| --- | --- | --- |
| Eerdere build | Van Chapter 1 tot Chapter 2 | [Oude gameplay op Medal](https://medal.tv/games/requested/clips/o2G0tP6jeJKLtI6oQ?invite=cr-MSx6UWgsNzE5NzYwNTc) |
| Nieuwste build | Van Chapter 1 en 2 tot het begin van Chapter 3 | [Nieuwe gameplay op Medal](https://medal.tv/games/requested/clips/o2F5llaXeSJTU1e_R?invite=cr-MSxXem8sNzE5NzYwNTc) |

### Technisch ontwerp

- **Verhaal en camera.** StoryCutsceneDirector leest de [verhaaldata](Assets/Resources/NeverMissTheBusStory.txt) en stuurt camera, dialogen, objective-HUD en overgangen aan. De verschillende director-bestanden vormen één partial class.
- **Personages.** Billboard-sprites volgen de kijkrichting. Volgers zoeken een route om obstakels heen, blijven op de grond en nemen het tempo en de bukhouding van de speler over.
- **Interactie.** PickUp controleert nabijheid, zichtlijn en een leesbaar prompt. InventorySystem bewaart de uitrustbare items. PlayerAnimations verbergt het vastgehouden beeld tijdens de pickup.
- **Audio en voortgang.** De [128 stemcues](Assets/Resources/BoysDialogueCues.json) koppelen een scène, spreker en tekstregel aan een fragment. GameSaveStore bewaart checkpoints, verzamelde aanwijzingen en de voordeurstatus.

~~~mermaid
classDiagram
    class StoryCutsceneDirector
    class PlayerMovement
    class MouseLook
    class PlayerCrosshair
    class PickUp
    class InventorySystem
    class InventoryHotbar
    class PlayerAnimations
    class GameSaveStore
    StoryCutsceneDirector --> PlayerMovement : vergrendelt invoer
    StoryCutsceneDirector --> MouseLook : regelt cameracontrole
    StoryCutsceneDirector --> PlayerCrosshair : volgt gameplay en doel
    StoryCutsceneDirector --> PickUp : luistert naar verhaalitems
    PickUp --> InventorySystem : registreert item
    PickUp --> PlayerAnimations : speelt pickup af
    InventoryHotbar --> InventorySystem : leest slots
    PlayerAnimations --> InventorySystem : verbergt tijdelijk handbeeld
    StoryCutsceneDirector --> GameSaveStore : bewaart voortgang
~~~

Meer over de Inspector en de testvolgorde staat bij de [technische overdracht van het bosgedeelte](FOREST_HANDOFF.md).

### Git-geschiedenis

| Commit | Onderwerp |
| --- | --- |
| [416685b](https://github.com/Luxin079/NeverMissTheBus-GAME/commit/416685b) | Businstap en speelbare overgang |
| [ee1f38a](https://github.com/Luxin079/NeverMissTheBus-GAME/commit/ee1f38a) | Crash, pickup en crosshair |
| [999115a](https://github.com/Luxin079/NeverMissTheBus-GAME/commit/999115a) | Zichtbaarheid van de pickup en personagebeweging |
| [ff8d336](https://github.com/Luxin079/NeverMissTheBus-GAME/commit/ff8d336) | Polijstwerk aan crash en pickup |

De huidige inleverversie staat in de [commitgeschiedenis van main](https://github.com/Luxin079/NeverMissTheBus-GAME/commits/main/).

## Openen en testen

1. Open de repository in Unity **6000.0.51f1** via Unity Hub.
2. Laat Unity de packages en assets importeren.
3. Open [MainMenu.unity](Assets/Scenes/MainMenu.unity) voor een nieuwe run of [SampleScene.unity](Assets/Scenes/SampleScene.unity) voor scèneontwikkeling.
4. Gebruik Play Mode en loop de [QA-checklist](FOREST_HANDOFF.md#qa-checklist) door.

Gerichte Unity-controles dekten de objective-HUD en crosshair, de cabine-ingang, de pickup en hotbar, het landen tijdens dialoog, het laden van de zaklamp in Chapter 3, de toegang tot de hal en de timing van de stemmen bij pauzeren. De volledige verhaaldoorloop blijft een afzonderlijke handmatige test. [Objective-HUD-test](Assets/Editor/ObjectiveHudValidation.cs) · [Forest-smoketest](Assets/Editor/ForestSmokeTest.cs)

## Credits

Het project gebruikt geïmporteerde Unity-omgevingsassets, waaronder Realistic Tree, Cozy Mountain Cabin, meubels en vegetatie van ZNS3D en het landhuis van ALP Assets. De personages zijn ontwikkeld met AI-ondersteuning op basis van aangeleverde referenties. De prototype-stemmen zijn bewerkingen van de aangeleverde Glep-opname uit Smiling Friends.

